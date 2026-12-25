namespace InternDashBoard.Api.Features.AccountSecurity;

public interface IAccountSecurityService
{
    System.Threading.Tasks.Task
        RequestPasswordResetAsync(
            string email,
            CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task<
        SecurityOperationResult>
        ResetPasswordAsync(
            string token,
            string newPassword,
            string confirmPassword,
            CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task<
        SecurityOperationResult>
        ChangePasswordAsync(
            int userId,
            string currentPassword,
            string newPassword,
            string confirmPassword,
            CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task<
        SecurityOperationResult>
        RequestEmailChangeAsync(
            int userId,
            string currentPassword,
            string newEmail,
            CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task<
        SecurityOperationResult>
        ConfirmEmailChangeAsync(
            string token,
            CancellationToken cancellationToken = default);

            System.Threading.Tasks.Task<
    EmailRecoveryResult>
    RecoverEmailAsync(
        string fileNo,
        string phone,
        CancellationToken cancellationToken = default);
}