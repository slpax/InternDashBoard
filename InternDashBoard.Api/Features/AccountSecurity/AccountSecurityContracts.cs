namespace InternDashBoard.Api.Features.AccountSecurity;

public sealed record ForgotPasswordRequest(
    string Email);

public sealed record ResetPasswordRequest(
    string Token,
    string NewPassword,
    string ConfirmPassword);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword,
    string ConfirmPassword);

public sealed record RequestEmailChangeRequest(
    string CurrentPassword,
    string NewEmail);

public sealed record SecurityOperationResult(
    bool Succeeded,
    string Message);

    public sealed record RecoverEmailRequest(
    string FileNo,
    string Phone);

public sealed record EmailRecoveryResult(
    bool Matched,
    string Message,
    string? MaskedEmail);