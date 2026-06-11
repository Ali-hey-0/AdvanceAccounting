using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Models;
using AdvancedAccounting.Modules.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Text.Json;

namespace AdvancedAccounting.Modules.Core.Services;

public sealed class UserService(
    IDbContextFactory<AppDbContext> dbContextFactory,
    PasswordHasher passwordHasher,
    IAuthenticationService authenticationService,
    IAuditLogRepository auditLogRepository)
    : IUserService
{
    public async Task<bool> HasAnyUsersAsync(
        CancellationToken cancellationToken = default)
    {
        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.AppUsers
            .IgnoreQueryFilters()
            .AnyAsync(cancellationToken);
    }

    public async Task<bool> CreateInitialManagerAsync(
        AppUser user,
        string plainPassword,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        ValidateUserInput(user);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            if (await dbContext.AppUsers
                    .IgnoreQueryFilters()
                    .AnyAsync(cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                return false;
            }

            PrepareNewUser(
                user,
                plainPassword,
                UserRole.SalesManager);
            dbContext.AppUsers.Add(user);
            auditLogRepository.AddToContext(
                dbContext,
                "CREATE_INITIAL_MANAGER",
                nameof(AppUser),
                user.Id.ToString(),
                JsonSerializer.Serialize(new
                {
                    user.Username,
                    user.FullName,
                    user.Role
                }));

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (IsUniqueConstraintFailure(exception))
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<bool> CreateSalespersonAsync(
        AppUser user,
        string plainPassword,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        var manager = authenticationService.RequireManager();
        ValidateUserInput(user);

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            PrepareNewUser(
                user,
                plainPassword,
                UserRole.Salesperson);

            if (await dbContext.AppUsers
                    .IgnoreQueryFilters()
                    .AnyAsync(
                        item => item.Username == user.Username,
                        cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                return false;
            }

            dbContext.AppUsers.Add(user);
            auditLogRepository.AddToContext(
                dbContext,
                "CREATE_SALESPERSON",
                nameof(AppUser),
                user.Id.ToString(),
                JsonSerializer.Serialize(new
                {
                    ManagerUserId = manager.Id,
                    user.Username,
                    user.FullName,
                    user.Role
                }));

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (IsUniqueConstraintFailure(exception))
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<bool> TerminateSalespersonAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var manager = authenticationService.RequireManager();

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var user = await dbContext.AppUsers
                .SingleOrDefaultAsync(
                    item => item.Id == userId,
                    cancellationToken);

            if (user is null)
            {
                await transaction.CommitAsync(cancellationToken);
                return false;
            }

            if (user.Role != UserRole.Salesperson)
            {
                throw new InvalidOperationException(
                    "Only salesperson accounts can be terminated here.");
            }

            if (!user.IsActive)
            {
                await transaction.CommitAsync(cancellationToken);
                return true;
            }

            user.IsActive = false;
            var logoutTime = DateTime.UtcNow;
            var openAttendanceRows = await dbContext.AttendanceLogs
                .Where(item =>
                    item.UserId == user.Id &&
                    item.LogoutTime == null)
                .ToListAsync(cancellationToken);

            foreach (var attendanceLog in openAttendanceRows)
            {
                attendanceLog.LogoutTime = logoutTime;
                attendanceLog.TotalWorkingHours = Math.Max(
                    0d,
                    (logoutTime - attendanceLog.LoginTime).TotalHours);
            }

            auditLogRepository.AddToContext(
                dbContext,
                "TERMINATE_SALESPERSON",
                nameof(AppUser),
                user.Id.ToString(),
                JsonSerializer.Serialize(new
                {
                    ManagerUserId = manager.Id,
                    user.Username,
                    user.FullName,
                    TerminatedAtUtc = logoutTime
                }));

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<IReadOnlyList<AppUser>> GetSalespersonsAsync(
        CancellationToken cancellationToken = default)
    {
        authenticationService.RequireManager();

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.AppUsers
            .AsNoTracking()
            .Where(user => user.Role == UserRole.Salesperson)
            .OrderByDescending(user => user.IsActive)
            .ThenBy(user => user.FullName)
            .ToListAsync(cancellationToken);
    }

    private void PrepareNewUser(
        AppUser user,
        string plainPassword,
        UserRole role)
    {
        user.Id = user.Id == Guid.Empty
            ? Guid.NewGuid()
            : user.Id;
        user.Username = NormalizeUsername(user.Username);
        user.FullName = user.FullName.Trim();
        user.PasswordHash = passwordHasher.Hash(plainPassword);
        user.Role = role;
        user.IsActive = true;
        user.IsDeleted = false;
        user.IsSynced = false;
        user.CreatedAt = DateTime.UtcNow;
        user.UpdatedAt = user.CreatedAt;
    }

    private static void ValidateUserInput(AppUser user)
    {
        if (string.IsNullOrWhiteSpace(user.Username) ||
            user.Username.Trim().Length is < 3 or > 64)
        {
            throw new ArgumentException(
                "Username must contain between 3 and 64 characters.",
                nameof(user.Username));
        }

        if (string.IsNullOrWhiteSpace(user.FullName) ||
            user.FullName.Trim().Length > 200)
        {
            throw new ArgumentException(
                "Full name is required and cannot exceed 200 characters.",
                nameof(user.FullName));
        }
    }

    private static string NormalizeUsername(string username)
    {
        return username.Trim().ToLowerInvariant();
    }

    private static bool IsUniqueConstraintFailure(
        DbUpdateException exception)
    {
        return exception.InnerException is
            Microsoft.Data.Sqlite.SqliteException
            {
                SqliteErrorCode: 19
            };
    }
}
