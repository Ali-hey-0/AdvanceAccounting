using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Financial.Models;
using AdvancedAccounting.Modules.Inventory.Models;
using AdvancedAccounting.Modules.Sales.Models;
using Microsoft.EntityFrameworkCore;

namespace AdvancedAccounting.Modules.Financial.Services;

public sealed class FinancialAnalyticsService(
    IDbContextFactory<AppDbContext> dbContextFactory)
    : IFinancialAnalyticsService
{
    public async Task<ProfitLossResult> GetProfitLossAsync(
        DateTime startDate,
        DateTime endDate,
        CostingStrategy costingStrategy,
        CancellationToken cancellationToken = default)
    {
        var (startUtc, endUtc) = NormalizeRange(startDate, endDate);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var revenueValues = await dbContext.Invoices
            .AsNoTracking()
            .Where(invoice =>
                invoice.Status != InvoiceStatus.Voided &&
                invoice.CreatedAt >= startUtc &&
                invoice.CreatedAt < endUtc)
            .Select(invoice => invoice.FinalAmount)
            .ToListAsync(cancellationToken);
        var revenue = revenueValues.Sum();

        var movements = await dbContext.InventoryMovements
            .AsNoTracking()
            .Where(movement =>
                movement.OccurredAt < endUtc &&
                (movement.InvoiceId == null ||
                 movement.Invoice == null ||
                 movement.Invoice.Status != InvoiceStatus.Voided))
            .OrderBy(movement => movement.OccurredAt)
            .ThenBy(movement => movement.CreatedAt)
            .ToListAsync(cancellationToken);

        var costOfGoodsSold = costingStrategy switch
        {
            CostingStrategy.Fifo =>
                CalculateFifoCost(movements, startUtc, endUtc),
            CostingStrategy.WeightedAverage =>
                CalculateWeightedAverageCost(
                    movements,
                    startUtc,
                    endUtc),
            _ => throw new ArgumentOutOfRangeException(
                nameof(costingStrategy))
        };

        var movementInvoiceIds = movements
            .Where(movement =>
                movement.MovementType == InventoryMovementType.Sale &&
                movement.InvoiceId.HasValue)
            .Select(movement => movement.InvoiceId!.Value)
            .Distinct()
            .ToArray();
        var legacySaleItems = await dbContext.InvoiceItems
            .AsNoTracking()
            .Where(item =>
                item.Invoice.Status != InvoiceStatus.Voided &&
                item.Invoice.CreatedAt >= startUtc &&
                item.Invoice.CreatedAt < endUtc &&
                !movementInvoiceIds.Contains(item.InvoiceId))
            .Select(item => new
            {
                item.Quantity,
                item.PurchasePriceAtSale
            })
            .ToListAsync(cancellationToken);
        costOfGoodsSold += legacySaleItems.Sum(item =>
            Convert.ToDecimal(item.Quantity) *
            item.PurchasePriceAtSale);

        var expenseValues = await dbContext.OperationalExpenses
            .AsNoTracking()
            .Where(expense =>
                expense.ExpenseDate >= startUtc &&
                expense.ExpenseDate < endUtc)
            .Select(expense => expense.Amount)
            .ToListAsync(cancellationToken);
        var operationalExpenses = expenseValues.Sum();

        var grossProfit = Round(revenue - costOfGoodsSold);
        var netProfit = Round(grossProfit - operationalExpenses);
        var margin = revenue == 0m
            ? 0m
            : Round(netProfit / revenue * 100m);

        return new ProfitLossResult(
            Round(revenue),
            Round(costOfGoodsSold),
            grossProfit,
            Round(operationalExpenses),
            netProfit,
            margin);
    }

    public InflationValuationResult CalculateInflationAdjustedValue(
        decimal historicalValue,
        decimal baselineIndex,
        decimal currentIndex)
    {
        if (historicalValue < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(historicalValue));
        }

        if (baselineIndex <= 0 || currentIndex <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(baselineIndex),
                "Inflation indices must be positive.");
        }

        var adjustedValue = Round(
            historicalValue * currentIndex / baselineIndex);

        return new InflationValuationResult(
            historicalValue,
            baselineIndex,
            currentIndex,
            adjustedValue,
            Round(adjustedValue - historicalValue));
    }

    public async Task<IReadOnlyList<TrialBalanceRow>> GetTrialBalanceAsync(
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default)
    {
        var (startUtc, endUtc) = NormalizeRange(startDate, endDate);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var entries = await dbContext.GeneralLedgerEntries
            .AsNoTracking()
            .Where(entry =>
                entry.TransactionDate >= startUtc &&
                entry.TransactionDate < endUtc)
            .ToListAsync(cancellationToken);

        return entries
            .GroupBy(entry => new
            {
                entry.AccountCode,
                entry.AccountName,
                entry.Category
            })
            .Select(group => new TrialBalanceRow(
                group.Key.AccountCode,
                group.Key.AccountName,
                group.Key.Category,
                group.Sum(entry => entry.DebitAmount),
                group.Sum(entry => entry.CreditAmount),
                group.Sum(entry =>
                    entry.DebitAmount - entry.CreditAmount)))
            .OrderBy(row => row.AccountCode)
            .ToList();
    }

    private static decimal CalculateFifoCost(
        IReadOnlyCollection<InventoryMovement> movements,
        DateTime startUtc,
        DateTime endUtc)
    {
        var layersByProduct =
            new Dictionary<Guid, Queue<CostLayer>>();
        var result = 0m;

        foreach (var movement in movements)
        {
            var layers = layersByProduct.GetValueOrDefault(
                movement.ProductId);

            if (layers is null)
            {
                layers = new Queue<CostLayer>();
                layersByProduct[movement.ProductId] = layers;
            }

            if (IsInbound(movement.MovementType))
            {
                layers.Enqueue(new CostLayer(
                    movement.Quantity,
                    movement.UnitCost));
                continue;
            }

            if (!IsOutbound(movement.MovementType))
            {
                continue;
            }

            var quantityRemaining = movement.Quantity;
            var movementCost = 0m;

            while (quantityRemaining > 0d && layers.Count > 0)
            {
                var layer = layers.Peek();
                var consumed = Math.Min(
                    quantityRemaining,
                    layer.Quantity);
                movementCost += Convert.ToDecimal(consumed) *
                    layer.UnitCost;
                quantityRemaining -= consumed;
                layer.Quantity -= consumed;

                if (layer.Quantity <= 0.0000001d)
                {
                    layers.Dequeue();
                }
            }

            if (quantityRemaining > 0d)
            {
                movementCost += Convert.ToDecimal(quantityRemaining) *
                    movement.UnitCost;
            }

            if (movement.MovementType == InventoryMovementType.Sale &&
                movement.OccurredAt >= startUtc &&
                movement.OccurredAt < endUtc)
            {
                result += movementCost;
            }
        }

        return Round(result);
    }

    private static decimal CalculateWeightedAverageCost(
        IReadOnlyCollection<InventoryMovement> movements,
        DateTime startUtc,
        DateTime endUtc)
    {
        var states = new Dictionary<Guid, WeightedCostState>();
        var result = 0m;

        foreach (var movement in movements)
        {
            var state = states.GetValueOrDefault(
                movement.ProductId);

            if (state is null)
            {
                state = new WeightedCostState();
                states[movement.ProductId] = state;
            }

            if (IsInbound(movement.MovementType))
            {
                var incomingCost =
                    Convert.ToDecimal(movement.Quantity) *
                    movement.UnitCost;
                state.TotalCost += incomingCost;
                state.Quantity += movement.Quantity;
                continue;
            }

            if (!IsOutbound(movement.MovementType))
            {
                continue;
            }

            var averageCost = state.Quantity > 0d
                ? state.TotalCost /
                  Convert.ToDecimal(state.Quantity)
                : movement.UnitCost;
            var outboundCost =
                Convert.ToDecimal(movement.Quantity) *
                averageCost;

            state.Quantity = Math.Max(
                0d,
                state.Quantity - movement.Quantity);
            state.TotalCost = Math.Max(
                0m,
                state.TotalCost - outboundCost);

            if (movement.MovementType == InventoryMovementType.Sale &&
                movement.OccurredAt >= startUtc &&
                movement.OccurredAt < endUtc)
            {
                result += outboundCost;
            }
        }

        return Round(result);
    }

    private static bool IsInbound(InventoryMovementType type)
    {
        return type is InventoryMovementType.Purchase
            or InventoryMovementType.AdjustmentIn
            or InventoryMovementType.SaleVoid;
    }

    private static bool IsOutbound(InventoryMovementType type)
    {
        return type is InventoryMovementType.Sale
            or InventoryMovementType.AdjustmentOut;
    }

    private static (DateTime StartUtc, DateTime EndUtc) NormalizeRange(
        DateTime startDate,
        DateTime endDate)
    {
        var startUtc = ToUtc(startDate);
        var endUtc = ToUtc(endDate);

        if (endUtc <= startUtc)
        {
            throw new ArgumentException(
                "End date must be later than start date.");
        }

        return (startUtc, endUtc);
    }

    private static DateTime ToUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(
                value,
                DateTimeKind.Local).ToUniversalTime()
        };
    }

    private static decimal Round(decimal value)
    {
        return decimal.Round(
            value,
            2,
            MidpointRounding.AwayFromZero);
    }

    private sealed class CostLayer(double quantity, decimal unitCost)
    {
        public double Quantity { get; set; } = quantity;

        public decimal UnitCost { get; } = unitCost;
    }

    private sealed class WeightedCostState
    {
        public double Quantity { get; set; }

        public decimal TotalCost { get; set; }
    }
}
