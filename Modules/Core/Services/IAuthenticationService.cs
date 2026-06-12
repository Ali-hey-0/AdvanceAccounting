using AdvancedAccounting.Modules.Core.Models;

namespace AdvancedAccounting.Modules.Core.Services;

public interface IAuthenticationService
{
    event Action? AuthenticationStateChanged;

    AppUser? CurrentUser { get; }

    bool IsAuthenticated { get; }

    bool IsManager { get; }

    bool IsAdministrator { get; }

    Task<bool> LoginAsync(
        string username,
        string plainPassword,
        CancellationToken cancellationToken = default);

    Task LogoutAsync(
        CancellationToken cancellationToken = default);

    AppUser RequireAuthenticatedUser();

    AppUser RequireManager();

    AppUser RequireAdministrator();
}
