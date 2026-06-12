using AdvancedAccounting.Modules.Core.Models;

namespace AdvancedAccounting.Modules.Core.Services;

public interface IUserService
{
    Task<bool> HasAnyUsersAsync(
        CancellationToken cancellationToken = default);

    Task<bool> CreateInitialManagerAsync(
        AppUser user,
        string plainPassword,
        CancellationToken cancellationToken = default);

    Task<bool> CreateSalespersonAsync(
        AppUser user,
        string plainPassword,
        CancellationToken cancellationToken = default);

    Task<bool> CreateUserAsync(
        AppUser user,
        string plainPassword,
        UserRole role,
        CancellationToken cancellationToken = default);

    Task<UserRegistrationResult> CreatePublicUserAsync(
        AppUser user,
        string plainPassword,
        CancellationToken cancellationToken = default);

    Task<bool> TerminateSalespersonAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<bool> TerminateUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AppUser>> GetSalespersonsAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AppUser>> GetManagedUsersAsync(
        CancellationToken cancellationToken = default);
}
