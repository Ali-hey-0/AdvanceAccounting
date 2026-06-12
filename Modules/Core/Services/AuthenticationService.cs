using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class AuthenticationService(
    IDbContextFactory<AppDbContext> dbContextFactory,
    PasswordHasher passwordHasher)
    : IAuthenticationService
{
    private readonly SemaphoreSlim _sessionLock = new(1, 1);
    private Guid? _activeAttendanceLogId;

    public event Action? AuthenticationStateChanged;

    public AppUser? CurrentUser { get; private set; }

    public bool IsAuthenticated =>
        CurrentUser is { IsActive: true };

    public bool IsManager =>
        CurrentUser is
        {
            IsActive: true
        } user &&
        user.Role is
            UserRole.SalesManager or
            UserRole.Administrator;

    public bool IsAdministrator =>
        CurrentUser is
        {
            IsActive: true,
            Role: UserRole.Administrator
        };

    public async Task<bool> LoginAsync(
        string username,
        string plainPassword,
        CancellationToken cancellationToken = default)
    {
        var normalizedUsername = NormalizeUsername(username);

        if (string.IsNullOrWhiteSpace(normalizedUsername) ||
            string.IsNullOrWhiteSpace(plainPassword))
        {
            return false;
        }

        await _sessionLock.WaitAsync(cancellationToken);

        try
        {
            if (IsAuthenticated)
            {
                await CloseActiveAttendanceAsync(cancellationToken);
            }

            await using var dbContext =
                await dbContextFactory.CreateDbContextAsync(
                    cancellationToken);
            await using var transaction =
                await dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

            try
            {
                var user = await dbContext.AppUsers
                    .SingleOrDefaultAsync(
                        item =>
                            item.Username == normalizedUsername,
                        cancellationToken);

                if (user is null ||
                    !user.IsActive ||
                    !passwordHasher.Verify(
                        plainPassword,
                        user.PasswordHash))
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return false;
                }

                var loginTime = DateTime.UtcNow;
                await CloseStaleAttendanceRowsAsync(
                    dbContext,
                    user.Id,
                    loginTime,
                    cancellationToken);

                var attendanceLog = new AttendanceLog
                {
                    UserId = user.Id,
                    User = user,
                    LoginTime = loginTime,
                    DateStamp = DateOnly.FromDateTime(
                        loginTime.ToLocalTime()),
                    TotalWorkingHours = 0d
                };

                dbContext.AttendanceLogs.Add(attendanceLog);
                await dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                CurrentUser = CreateSessionUser(user);
                _activeAttendanceLogId = attendanceLog.Id;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
        finally
        {
            _sessionLock.Release();
        }

        AuthenticationStateChanged?.Invoke();
        return true;
    }

    public async Task LogoutAsync(
        CancellationToken cancellationToken = default)
    {
        await _sessionLock.WaitAsync(cancellationToken);

        try
        {
            await CloseActiveAttendanceAsync(cancellationToken);
            CurrentUser = null;
            _activeAttendanceLogId = null;
        }
        finally
        {
            _sessionLock.Release();
        }

        AuthenticationStateChanged?.Invoke();
    }

    public AppUser RequireAuthenticatedUser()
    {
        return CurrentUser is { IsActive: true } user
            ? user
            : throw new UnauthorizedAccessException(
                "An authenticated active user is required.");
    }

    public AppUser RequireManager()
    {
        var user = RequireAuthenticatedUser();

        return user.Role is
            UserRole.SalesManager or
            UserRole.Administrator
            ? user
            : throw new UnauthorizedAccessException(
                "This operation requires the Sales Manager role.");
    }

    public AppUser RequireAdministrator()
    {
        var user = RequireAuthenticatedUser();

        return user.Role == UserRole.Administrator
            ? user
            : throw new UnauthorizedAccessException(
                "This operation requires the Administrator role.");
    }

    private async Task CloseActiveAttendanceAsync(
        CancellationToken cancellationToken)
    {
        if (!_activeAttendanceLogId.HasValue)
        {
            return;
        }

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var log = await dbContext.AttendanceLogs
                .SingleOrDefaultAsync(
                    item =>
                        item.Id == _activeAttendanceLogId.Value,
                    cancellationToken);

            if (log is not null &&
                !log.LogoutTime.HasValue)
            {
                CloseAttendanceRow(log, DateTime.UtcNow);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static async Task CloseStaleAttendanceRowsAsync(
        AppDbContext dbContext,
        Guid userId,
        DateTime logoutTime,
        CancellationToken cancellationToken)
    {
        var staleRows = await dbContext.AttendanceLogs
            .Where(item =>
                item.UserId == userId &&
                item.LogoutTime == null)
            .ToListAsync(cancellationToken);

        foreach (var staleRow in staleRows)
        {
            CloseAttendanceRow(staleRow, logoutTime);
        }
    }

    private static void CloseAttendanceRow(
        AttendanceLog log,
        DateTime logoutTime)
    {
        var normalizedLogout = logoutTime < log.LoginTime
            ? log.LoginTime
            : logoutTime;

        log.LogoutTime = normalizedLogout;
        log.TotalWorkingHours = Math.Max(
            0d,
            (normalizedLogout - log.LoginTime).TotalHours);
    }

    private static string NormalizeUsername(string? username)
    {
        return username?.Trim().ToLowerInvariant() ?? string.Empty;
    }

    private static AppUser CreateSessionUser(AppUser source)
    {
        return new AppUser
        {
            Id = source.Id,
            Username = source.Username,
            FullName = source.FullName,
            Email = source.Email,
            PasswordHash = string.Empty,
            Role = source.Role,
            IsActive = source.IsActive,
            IsSynced = source.IsSynced,
            IsDeleted = source.IsDeleted,
            CreatedAt = source.CreatedAt,
            UpdatedAt = source.UpdatedAt,
            ServerId = source.ServerId
        };
    }
}
