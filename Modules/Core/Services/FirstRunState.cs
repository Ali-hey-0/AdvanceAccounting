using AdvancedAccounting.Data;
using Microsoft.EntityFrameworkCore;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class FirstRunState(
    IDbContextFactory<AppDbContext> dbContextFactory)
{
    private readonly SemaphoreSlim _stateGate = new(1, 1);

    public event Action? StateChanged;

    public bool IsInitialized { get; private set; }

    public bool RequiresRegistration { get; private set; }

    public async Task InitializeAsync(
        CancellationToken cancellationToken = default)
    {
        await RefreshAsync(cancellationToken);
    }

    public async Task RefreshAsync(
        CancellationToken cancellationToken = default)
    {
        await _stateGate.WaitAsync(cancellationToken);

        try
        {
            await using var dbContext =
                await dbContextFactory.CreateDbContextAsync(
                    cancellationToken);
            RequiresRegistration = !await dbContext.AppUsers
                .IgnoreQueryFilters()
                .AnyAsync(cancellationToken);
            IsInitialized = true;
        }
        finally
        {
            _stateGate.Release();
        }

        StateChanged?.Invoke();
    }

    public void MarkRegistrationCompleted()
    {
        RequiresRegistration = false;
        IsInitialized = true;
        StateChanged?.Invoke();
    }
}
