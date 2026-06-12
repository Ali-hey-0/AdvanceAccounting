namespace AdvancedAccounting.Modules.Core.Models;

public sealed record UserRegistrationResult(
    bool IsSuccess,
    UserRegistrationStatus Status);

public enum UserRegistrationStatus
{
    Success = 0,
    InvalidFullName = 1,
    InvalidUsername = 2,
    InvalidEmail = 3,
    InvalidPassword = 4,
    DuplicateUsername = 5,
    DuplicateEmail = 6,
    DuplicateAccount = 7,
    RegistrationUnavailable = 8
}
