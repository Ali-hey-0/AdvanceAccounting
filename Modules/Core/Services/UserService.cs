using AdvancedAccounting.Data;
using AdvancedAccounting.Modules.Core.Models;
using AdvancedAccounting.Modules.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Net.Mail;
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
                UserRole.Administrator);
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

    public Task<bool> CreateSalespersonAsync(
        AppUser user,
        string plainPassword,
        CancellationToken cancellationToken = default)
    {
        return CreateUserAsync(
            user,
            plainPassword,
            UserRole.Salesperson,
            cancellationToken);
    }

    public async Task<bool> CreateUserAsync(
        AppUser user,
        string plainPassword,
        UserRole role,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        var manager = authenticationService.RequireManager();
        ValidateUserInput(user);
        ValidateRoleAssignment(manager, role);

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
                role);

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
                "CREATE_USER",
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

    public async Task<UserRegistrationResult> CreatePublicUserAsync(
        AppUser user,
        string plainPassword,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        var validationStatus = ValidatePublicRegistration(
            user,
            plainPassword);

        if (validationStatus != UserRegistrationStatus.Success)
        {
            return new UserRegistrationResult(
                false,
                validationStatus);
        }

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var hasActiveManager = await dbContext.AppUsers
                .AnyAsync(
                    item =>
                        (item.Role == UserRole.SalesManager ||
                         item.Role == UserRole.Administrator) &&
                        item.IsActive,
                    cancellationToken);

            if (!hasActiveManager)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new UserRegistrationResult(
                    false,
                    UserRegistrationStatus.RegistrationUnavailable);
            }

            var normalizedUsername =
                NormalizeUsername(user.Username);
            var normalizedEmail = NormalizeEmail(user.Email!);

            if (await dbContext.AppUsers
                    .IgnoreQueryFilters()
                    .AnyAsync(
                        item => item.Username == normalizedUsername,
                        cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                return new UserRegistrationResult(
                    false,
                    UserRegistrationStatus.DuplicateUsername);
            }

            if (await dbContext.AppUsers
                    .IgnoreQueryFilters()
                    .AnyAsync(
                        item => item.Email == normalizedEmail,
                        cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                return new UserRegistrationResult(
                    false,
                    UserRegistrationStatus.DuplicateEmail);
            }

            user.Username = normalizedUsername;
            user.Email = normalizedEmail;
            PrepareNewUser(
                user,
                plainPassword,
                UserRole.Salesperson);

            dbContext.AppUsers.Add(user);
            auditLogRepository.AddToContext(
                dbContext,
                "PUBLIC_USER_SIGN_UP",
                nameof(AppUser),
                user.Id.ToString(),
                JsonSerializer.Serialize(new
                {
                    user.Username,
                    user.Email,
                    user.FullName,
                    user.Role
                }));

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new UserRegistrationResult(
                true,
                UserRegistrationStatus.Success);
        }
        catch (DbUpdateException exception)
            when (IsUniqueConstraintFailure(exception))
        {
            await transaction.RollbackAsync(cancellationToken);
            return new UserRegistrationResult(
                false,
                UserRegistrationStatus.DuplicateAccount);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public Task<bool> TerminateSalespersonAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return TerminateUserAsync(
            userId,
            cancellationToken);
    }

    public async Task<bool> TerminateUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var manager = authenticationService.RequireManager();

        if (manager.Id == userId)
        {
            throw new InvalidOperationException(
                "The active account cannot deactivate itself.");
        }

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

            if (manager.Role == UserRole.SalesManager &&
                user.Role != UserRole.Salesperson)
            {
                throw new UnauthorizedAccessException(
                    "A Sales Manager can deactivate standard users only.");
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
                "TERMINATE_USER",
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

    public async Task<IReadOnlyList<AppUser>> GetManagedUsersAsync(
        CancellationToken cancellationToken = default)
    {
        var manager = authenticationService.RequireManager();

        await using var dbContext =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var query = dbContext.AppUsers
            .AsNoTracking()
            .AsQueryable();

        if (manager.Role == UserRole.SalesManager)
        {
            query = query.Where(user =>
                user.Role == UserRole.Salesperson ||
                user.Id == manager.Id);
        }

        return await query
            .OrderByDescending(user => user.IsActive)
            .ThenBy(user => user.Role)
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
        user.Email = string.IsNullOrWhiteSpace(user.Email)
            ? null
            : NormalizeEmail(user.Email);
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

        if (!string.IsNullOrWhiteSpace(user.Email) &&
            !IsValidEmail(user.Email))
        {
            throw new ArgumentException(
                "Email address is invalid.",
                nameof(user.Email));
        }
    }

    private static void ValidateRoleAssignment(
        AppUser actor,
        UserRole requestedRole)
    {
        if (!Enum.IsDefined(requestedRole))
        {
            throw new ArgumentOutOfRangeException(
                nameof(requestedRole));
        }

        if (actor.Role == UserRole.SalesManager &&
            requestedRole != UserRole.Salesperson)
        {
            throw new UnauthorizedAccessException(
                "A Sales Manager can create standard users only.");
        }
    }

    private UserRegistrationStatus ValidatePublicRegistration(
        AppUser user,
        string plainPassword)
    {
        var fullName = user.FullName?.Trim() ?? string.Empty;

        if (fullName.Length is < 2 or > 200 ||
            fullName.Any(char.IsControl))
        {
            return UserRegistrationStatus.InvalidFullName;
        }

        var username = user.Username?.Trim() ?? string.Empty;

        if (username.Length is < 3 or > 64 ||
            username.Any(character =>
                !char.IsLetterOrDigit(character) &&
                character is not '.' and not '_' and not '-'))
        {
            return UserRegistrationStatus.InvalidUsername;
        }

        if (!IsValidEmail(user.Email))
        {
            return UserRegistrationStatus.InvalidEmail;
        }

        if (!passwordHasher.MeetsPolicy(plainPassword))
        {
            return UserRegistrationStatus.InvalidPassword;
        }

        return UserRegistrationStatus.Success;
    }

    private static string NormalizeUsername(string username)
    {
        return username.Trim().ToLowerInvariant();
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    private static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            email.Trim().Length > 254 ||
            !MailAddress.TryCreate(email.Trim(), out var address))
        {
            return false;
        }

        return string.Equals(
            address.Address,
            email.Trim(),
            StringComparison.OrdinalIgnoreCase);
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
