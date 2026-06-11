using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Financial.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AdvancedAccounting.Modules.Financial.Services;

public sealed class OperationalExpenseService(
    IDbContextFactory<AppDbContext> dbContextFactory,
    IFiscalYearService fiscalYearService)
    : IOperationalExpenseService
{
    public async Task<OperationalExpense> CreateAsync(
        OperationalExpense expense,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(expense);

        if (string.IsNullOrWhiteSpace(expense.Description) ||
            expense.Amount <= 0m)
        {
            throw new ArgumentException(
                "Expense description and positive amount are required.",
                nameof(expense));
        }

        var expenseDate = ToUtc(
            expense.ExpenseDate == default
                ? DateTime.UtcNow
                : expense.ExpenseDate);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var fiscalYear =
                await fiscalYearService.EnsureTransactionAllowedAsync(
                    dbContext,
                    expenseDate,
                    cancellationToken);
            expense.Description = expense.Description.Trim();
            expense.AccountCode = string.IsNullOrWhiteSpace(
                expense.AccountCode)
                ? "510100"
                : expense.AccountCode.Trim();
            expense.Amount = decimal.Round(
                expense.Amount,
                2,
                MidpointRounding.AwayFromZero);
            expense.ExpenseDate = expenseDate;
            expense.FiscalYearId = fiscalYear.Id;
            expense.FiscalYear = fiscalYear;
            dbContext.OperationalExpenses.Add(expense);

            var journalPrefix =
                $"EXP-{expenseDate:yyyyMMddHHmmssfff}-" +
                expense.Id.ToString("N")[..6].ToUpperInvariant();
            dbContext.GeneralLedgerEntries.AddRange(
                new GeneralLedgerEntry
                {
                    FiscalYearId = fiscalYear.Id,
                    FiscalYear = fiscalYear,
                    JournalNumber = $"{journalPrefix}-001",
                    SequenceNumber = 1,
                    AccountCode = expense.AccountCode,
                    AccountName = "Operational Expense",
                    Category = LedgerAccountCategory.Expense,
                    DebitAmount = expense.Amount,
                    CreditAmount = 0m,
                    TransactionDate = expenseDate,
                    Description = expense.Description
                },
                new GeneralLedgerEntry
                {
                    FiscalYearId = fiscalYear.Id,
                    FiscalYear = fiscalYear,
                    JournalNumber = $"{journalPrefix}-002",
                    SequenceNumber = 2,
                    AccountCode = "110100",
                    AccountName = "Cash",
                    Category = LedgerAccountCategory.Asset,
                    DebitAmount = 0m,
                    CreditAmount = expense.Amount,
                    TransactionDate = expenseDate,
                    Description = expense.Description
                });

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return expense;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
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
}
