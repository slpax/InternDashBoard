using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using InternDashBoard.Api.Data;
using InternDashBoard.Api.Features.Email;
using InternDashBoard.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using UserModel = InternDashBoard.Api.Models.User;

namespace InternDashBoard.Api.Features.AccountSecurity;

public sealed class AccountSecurityService
    : IAccountSecurityService
{
    private const string PasswordResetPurpose =
        "PasswordReset";

    private const string EmailChangePurpose =
        "EmailChange";

    private readonly InternDashBoardContext _context;

    private readonly IPasswordHasher<UserModel>
        _passwordHasher;

    private readonly EmailOptions _emailOptions;

    private readonly ILogger<AccountSecurityService>
        _logger;

    private static readonly EmailAddressAttribute
        EmailValidator = new();

    public AccountSecurityService(
        InternDashBoardContext context,
        IPasswordHasher<UserModel> passwordHasher,
        IOptions<EmailOptions> emailOptions,
        ILogger<AccountSecurityService> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _emailOptions = emailOptions.Value;
        _logger = logger;
    }

    // -------------------------------------------------
    // FORGOT PASSWORD
    // -------------------------------------------------

    public async System.Threading.Tasks.Task
        RequestPasswordResetAsync(
            string email,
            CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            return;

        var normalizedEmail =
            email.Trim().ToLowerInvariant();

        var user = await _context.Users
            .FirstOrDefaultAsync(
                item =>
                    item.IsActive &&
                    item.Email.ToLower() ==
                    normalizedEmail,
                cancellationToken);

        // Do not reveal whether the email exists.
        if (user == null)
            return;

        try
        {
            var tokenResult =
                await CreateTokenAsync(
                    user.UserId,
                    PasswordResetPurpose,
                    null,
                    cancellationToken);

            var resetUrl =
                $"{_emailOptions.DashboardBaseUrl.TrimEnd('/')}" +
                "/?resetToken=" +
                Uri.EscapeDataString(
                    tokenResult.PlainToken);

            var emailContent =
                BuildPasswordResetEmail(
                    user.FullName,
                    resetUrl);

            await QueueEmailAsync(
                user.UserId,
                user.Email,
                emailContent.Subject,
                emailContent.HtmlBody,
                "PasswordReset",
                null,
                $"PasswordReset:{tokenResult.Token.TokenId}",
                cancellationToken);
        }
        catch (Exception exception)
        {
            // The endpoint must still return a generic result.
            _logger.LogError(
                exception,
                "Password reset email could not be queued.");
        }
    }

    // -------------------------------------------------
    // RESET PASSWORD USING EMAIL TOKEN
    // -------------------------------------------------

    public async System.Threading.Tasks.Task<
        SecurityOperationResult>
        ResetPasswordAsync(
            string token,
            string newPassword,
            string confirmPassword,
            CancellationToken cancellationToken = default)
    {
        var passwordError =
            ValidateNewPassword(
                newPassword,
                confirmPassword);

        if (passwordError != null)
            return Failure(passwordError);

        var securityToken =
            await FindValidTokenAsync(
                token,
                PasswordResetPurpose,
                cancellationToken);

        if (securityToken == null)
        {
            return Failure(
                "The reset link is invalid or has expired.");
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(
                item =>
                    item.UserId ==
                    securityToken.UserId &&
                    item.IsActive,
                cancellationToken);

        if (user == null)
        {
            return Failure(
                "The reset link is invalid or has expired.");
        }

        user.PasswordHash =
            _passwordHasher.HashPassword(
                user,
                newPassword);

        user.UpdatedAt = DateTime.UtcNow;

        // The token can no longer be used.
        securityToken.UsedAt = DateTime.UtcNow;

        await InvalidateOtherTokensAsync(
            user.UserId,
            PasswordResetPurpose,
            securityToken.TokenId,
            cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Success(
            "Password changed successfully.");
    }

    // -------------------------------------------------
    // CHANGE PASSWORD WHILE LOGGED IN
    // -------------------------------------------------

    public async System.Threading.Tasks.Task<
        SecurityOperationResult>
        ChangePasswordAsync(
            int userId,
            string currentPassword,
            string newPassword,
            string confirmPassword,
            CancellationToken cancellationToken = default)
    {
        var passwordError =
            ValidateNewPassword(
                newPassword,
                confirmPassword);

        if (passwordError != null)
            return Failure(passwordError);

        var user = await _context.Users
            .FirstOrDefaultAsync(
                item =>
                    item.UserId == userId &&
                    item.IsActive,
                cancellationToken);

        if (user == null ||
            string.IsNullOrWhiteSpace(
                user.PasswordHash))
        {
            return Failure("Account not found.");
        }

        var passwordVerification =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                currentPassword);

        if (passwordVerification ==
            PasswordVerificationResult.Failed)
        {
            return Failure(
                "Current password is incorrect.");
        }

        user.PasswordHash =
            _passwordHasher.HashPassword(
                user,
                newPassword);

        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(
            cancellationToken);

        return Success(
            "Password changed successfully. Sign in again.");
    }

    // -------------------------------------------------
    // REQUEST EMAIL CHANGE
    // -------------------------------------------------

    public async System.Threading.Tasks.Task<
        SecurityOperationResult>
        RequestEmailChangeAsync(
            int userId,
            string currentPassword,
            string newEmail,
            CancellationToken cancellationToken = default)
    {
        if (!EmailValidator.IsValid(newEmail))
        {
            return Failure(
                "Enter a valid email address.");
        }

        var normalizedEmail =
            newEmail.Trim().ToLowerInvariant();

        var user = await _context.Users
            .FirstOrDefaultAsync(
                item =>
                    item.UserId == userId &&
                    item.IsActive,
                cancellationToken);

        if (user == null ||
            string.IsNullOrWhiteSpace(
                user.PasswordHash))
        {
            return Failure("Account not found.");
        }

        var passwordVerification =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                currentPassword);

        if (passwordVerification ==
            PasswordVerificationResult.Failed)
        {
            return Failure(
                "Current password is incorrect.");
        }

        if (string.Equals(
                user.Email,
                normalizedEmail,
                StringComparison.OrdinalIgnoreCase))
        {
            return Failure(
                "The new email is the same as the current email.");
        }

        var emailAlreadyUsed =
            await _context.Users
                .AsNoTracking()
                .AnyAsync(
                    item =>
                        item.UserId != userId &&
                        item.Email.ToLower() ==
                        normalizedEmail,
                    cancellationToken);

        if (emailAlreadyUsed)
        {
            return Failure(
                "This email address is already registered.");
        }

        try
        {
            var tokenResult =
                await CreateTokenAsync(
                    user.UserId,
                    EmailChangePurpose,
                    normalizedEmail,
                    cancellationToken);

            var verificationUrl =
                $"{_emailOptions.ApiBaseUrl.TrimEnd('/')}" +
                "/api/Account/change-email/confirm" +
                "?token=" +
                Uri.EscapeDataString(
                    tokenResult.PlainToken);

            var emailContent =
                BuildEmailVerificationEmail(
                    user.FullName,
                    verificationUrl);

            // Send the message to the new email address.
            await QueueEmailAsync(
                user.UserId,
                normalizedEmail,
                emailContent.Subject,
                emailContent.HtmlBody,
                "EmailChangeVerification",
                null,
                $"EmailChange:{tokenResult.Token.TokenId}",
                cancellationToken);

            return Success(
                "Verification link sent to the new email.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Email-change verification could not be queued.");

            return Failure(
                "The verification email could not be sent.");
        }
    }

    // -------------------------------------------------
    // CONFIRM EMAIL CHANGE
    // -------------------------------------------------

    public async System.Threading.Tasks.Task<
        SecurityOperationResult>
        ConfirmEmailChangeAsync(
            string token,
            CancellationToken cancellationToken = default)
    {
        var securityToken =
            await FindValidTokenAsync(
                token,
                EmailChangePurpose,
                cancellationToken);

        if (securityToken == null ||
            string.IsNullOrWhiteSpace(
                securityToken.PendingEmail))
        {
            return Failure(
                "The email verification link is invalid or expired.");
        }

        var normalizedEmail =
            securityToken.PendingEmail
                .Trim()
                .ToLowerInvariant();

        var emailAlreadyUsed =
            await _context.Users
                .AsNoTracking()
                .AnyAsync(
                    item =>
                        item.UserId !=
                        securityToken.UserId &&
                        item.Email.ToLower() ==
                        normalizedEmail,
                    cancellationToken);

        if (emailAlreadyUsed)
        {
            return Failure(
                "This email address is already registered.");
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(
                item =>
                    item.UserId ==
                    securityToken.UserId &&
                    item.IsActive,
                cancellationToken);

        if (user == null)
            return Failure("Account not found.");

        user.Email = normalizedEmail;
        user.UpdatedAt = DateTime.UtcNow;

        securityToken.UsedAt =
            DateTime.UtcNow;

        await InvalidateOtherTokensAsync(
            user.UserId,
            EmailChangePurpose,
            securityToken.TokenId,
            cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Success(
            "Email changed successfully.");
    }

    // -------------------------------------------------
    // RECOVER FORGOTTEN EMAIL
    // -------------------------------------------------

    public async System.Threading.Tasks.Task<
        EmailRecoveryResult>
        RecoverEmailAsync(
            string fileNo,
            string phone,
            CancellationToken cancellationToken = default)
    {
        const string genericMessage =
            "If the information matches an active account, " +
            "the registered email will be shown in masked form.";

        if (string.IsNullOrWhiteSpace(fileNo) ||
            string.IsNullOrWhiteSpace(phone))
        {
            return new EmailRecoveryResult(
                false,
                genericMessage,
                null);
        }

        var normalizedFileNo =
            fileNo.Trim();

        var normalizedPhone =
            NormalizePhone(phone);

        if (normalizedPhone.Length < 8)
        {
            return new EmailRecoveryResult(
                false,
                genericMessage,
                null);
        }

        var user = await _context.Users
            .AsNoTracking()
            .Where(item =>
                item.IsActive &&
                item.FileNo == normalizedFileNo)
            .Select(item => new
            {
                item.Email,
                item.Phone
            })
            .FirstOrDefaultAsync(
                cancellationToken);

        if (user == null ||
            string.IsNullOrWhiteSpace(user.Phone) ||
            !PhoneNumbersMatch(
                user.Phone,
                normalizedPhone))
        {
            // Same response for invalid information.
            return new EmailRecoveryResult(
                false,
                genericMessage,
                null);
        }

        return new EmailRecoveryResult(
            true,
            "The account was found.",
            MaskEmail(user.Email));
    }

    // -------------------------------------------------
    // TOKEN CREATION
    // -------------------------------------------------

    private async System.Threading.Tasks.Task<
        CreatedToken>
        CreateTokenAsync(
            int userId,
            string purpose,
            string? pendingEmail,
            CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        // Invalidate previous tokens of the same type.
        var previousTokens =
            await _context.AccountSecurityTokens
                .Where(item =>
                    item.UserId == userId &&
                    item.Purpose == purpose &&
                    item.UsedAt == null)
                .ToListAsync(cancellationToken);

        foreach (var previousToken in
                 previousTokens)
        {
            previousToken.UsedAt = now;
        }

        // 256-bit random token.
        var plainToken =
            WebEncoders.Base64UrlEncode(
                RandomNumberGenerator.GetBytes(32));

        var token = new AccountSecurityToken
        {
            UserId = userId,
            Purpose = purpose,
            TokenHash = HashToken(plainToken),
            PendingEmail = pendingEmail,
            ExpiresAt = now.AddMinutes(20),
            UsedAt = null,
            CreatedAt = now
        };

        _context.AccountSecurityTokens.Add(token);

        await _context.SaveChangesAsync(
            cancellationToken);

        return new CreatedToken(
            token,
            plainToken);
    }

    // -------------------------------------------------
    // TOKEN VALIDATION
    // -------------------------------------------------

    private async System.Threading.Tasks.Task<
        AccountSecurityToken?>
        FindValidTokenAsync(
            string token,
            string purpose,
            CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var tokenHash = HashToken(token);
        var now = DateTime.UtcNow;

        return await _context
            .AccountSecurityTokens
            .FirstOrDefaultAsync(
                item =>
                    item.TokenHash == tokenHash &&
                    item.Purpose == purpose &&
                    item.UsedAt == null &&
                    item.ExpiresAt > now,
                cancellationToken);
    }

    private async System.Threading.Tasks.Task
        InvalidateOtherTokensAsync(
            int userId,
            string purpose,
            long exceptTokenId,
            CancellationToken cancellationToken)
    {
        var tokens =
            await _context.AccountSecurityTokens
                .Where(item =>
                    item.UserId == userId &&
                    item.Purpose == purpose &&
                    item.TokenId !=
                    exceptTokenId &&
                    item.UsedAt == null)
                .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.UsedAt = DateTime.UtcNow;
        }
    }

    // -------------------------------------------------
    // EMAIL OUTBOX
    // -------------------------------------------------

    private async System.Threading.Tasks.Task
        QueueEmailAsync(
            int userId,
            string email,
            string subject,
            string htmlBody,
            string eventType,
            int? entityId,
            string deduplicationKey,
            CancellationToken cancellationToken)
    {
        if (!_emailOptions.Enabled)
        {
            throw new InvalidOperationException(
                "Email sending is disabled.");
        }

        var alreadyExists =
            await _context.EmailOutboxes
                .AsNoTracking()
                .AnyAsync(
                    item =>
                        item.DeduplicationKey ==
                        deduplicationKey,
                    cancellationToken);

        if (alreadyExists)
            return;

        _context.EmailOutboxes.Add(
            new EmailOutbox
            {
                RecipientUserId = userId,
                ToEmail = email,
                Subject = subject,
                HtmlBody = htmlBody,
                EventType = eventType,
                EntityId = entityId,
                DeduplicationKey =
                    deduplicationKey,
                Status = "Pending",
                Attempts = 0,
                NextAttemptAt =
                    DateTime.UtcNow,
                CreatedAt =
                    DateTime.UtcNow
            });

        await _context.SaveChangesAsync(
            cancellationToken);
    }

    // -------------------------------------------------
    // PASSWORD VALIDATION
    // -------------------------------------------------

    private static string? ValidateNewPassword(
        string password,
        string confirmation)
    {
        if (password != confirmation)
        {
            return
                "Password confirmation does not match.";
        }

        if (string.IsNullOrWhiteSpace(password) ||
            password.Length < 10)
        {
            return
                "Password must contain at least 10 characters.";
        }

        if (!password.Any(char.IsUpper) ||
            !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit))
        {
            return
                "Password must contain uppercase, " +
                "lowercase, and a number.";
        }

        return null;
    }

    // -------------------------------------------------
    // TOKEN HASHING
    // -------------------------------------------------

    private static string HashToken(string token)
    {
        var tokenBytes =
            Encoding.UTF8.GetBytes(token);

        return Convert.ToHexString(
            SHA256.HashData(tokenBytes));
    }

    // -------------------------------------------------
    // PHONE MATCHING
    // -------------------------------------------------

    private static string NormalizePhone(
        string value)
    {
        return new string(
            value
                .Where(char.IsDigit)
                .ToArray());
    }

    private static bool PhoneNumbersMatch(
        string storedPhone,
        string suppliedPhone)
    {
        var first =
            NormalizePhone(storedPhone);

        var second =
            NormalizePhone(suppliedPhone);

        if (first == second)
            return true;

        // Supports 05XXXXXXXX and 9665XXXXXXXX.
        if (first.Length >= 9 &&
            second.Length >= 9)
        {
            return first[^9..] ==
                   second[^9..];
        }

        return false;
    }

    // -------------------------------------------------
    // EMAIL MASKING
    // -------------------------------------------------

    private static string MaskEmail(
        string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return "***";

        var parts = email.Split(
            '@',
            StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length != 2)
            return "***";

        var localPart = parts[0];

        var domainParts =
            parts[1].Split(
                '.',
                StringSplitOptions.RemoveEmptyEntries);

        var maskedLocal =
            localPart.Length == 1
                ? $"{localPart[0]}***"
                : $"{localPart[0]}***" +
                  $"{localPart[^1]}";

        var domainName =
            domainParts.Length > 0
                ? domainParts[0]
                : "";

        var maskedDomain =
            string.IsNullOrWhiteSpace(domainName)
                ? "***"
                : $"{domainName[0]}***";

        var extension =
            domainParts.Length > 1
                ? $".{domainParts[^1]}"
                : "";

        return
            $"{maskedLocal}@" +
            $"{maskedDomain}" +
            $"{extension}";
    }

    // -------------------------------------------------
    // PASSWORD RESET EMAIL
    // -------------------------------------------------

    private static EmailContent
        BuildPasswordResetEmail(
            string fullName,
            string resetUrl)
    {
        var safeName =
            WebUtility.HtmlEncode(fullName);

        var safeUrl =
            WebUtility.HtmlEncode(resetUrl);

        return new EmailContent(
            "Reset your KFMC Intern Dashboard password",
            $"""
            <!doctype html>
            <html lang="ar" dir="rtl">
            <body style="margin:0;background:#f4f0e8;font-family:Arial,sans-serif;color:#173d32;padding:30px">
              <div style="max-width:600px;margin:auto;background:#fffdf8;padding:28px;border:1px solid #e5dac6;border-radius:16px">
                <h2>إعادة تعيين كلمة المرور</h2>

                <p>مرحبًا {safeName}،</p>

                <p>
                  تلقينا طلبًا لإعادة تعيين
                  كلمة مرور حسابك.
                </p>

                <a href="{safeUrl}"
                   style="display:inline-block;padding:12px 20px;background:#24624f;color:#fff;text-decoration:none;border-radius:10px">
                  تعيين كلمة مرور جديدة
                </a>

                <p style="margin-top:24px;color:#777">
                  ينتهي الرابط بعد 20 دقيقة
                  ويعمل مرة واحدة فقط.
                </p>

                <p style="color:#777">
                  إذا لم تطلب ذلك، تجاهل
                  هذه الرسالة.
                </p>
              </div>
            </body>
            </html>
            """);
    }

    // -------------------------------------------------
    // EMAIL CHANGE VERIFICATION EMAIL
    // -------------------------------------------------

    private static EmailContent
        BuildEmailVerificationEmail(
            string fullName,
            string verificationUrl)
    {
        var safeName =
            WebUtility.HtmlEncode(fullName);

        var safeUrl =
            WebUtility.HtmlEncode(
                verificationUrl);

        return new EmailContent(
            "Confirm your new email address",
            $"""
            <!doctype html>
            <html lang="ar" dir="rtl">
            <body style="margin:0;background:#f4f0e8;font-family:Arial,sans-serif;color:#173d32;padding:30px">
              <div style="max-width:600px;margin:auto;background:#fffdf8;padding:28px;border:1px solid #e5dac6;border-radius:16px">
                <h2>
                  تأكيد البريد الإلكتروني الجديد
                </h2>

                <p>مرحبًا {safeName}،</p>

                <p>
                  اضغط الزر لتأكيد البريد
                  الإلكتروني الجديد.
                </p>

                <a href="{safeUrl}"
                   style="display:inline-block;padding:12px 20px;background:#24624f;color:#fff;text-decoration:none;border-radius:10px">
                  تأكيد البريد الإلكتروني
                </a>

                <p style="margin-top:24px;color:#777">
                  ينتهي الرابط بعد 20 دقيقة
                  ويعمل مرة واحدة فقط.
                </p>
              </div>
            </body>
            </html>
            """);
    }

    private static SecurityOperationResult
        Success(string message)
    {
        return new SecurityOperationResult(
            true,
            message);
    }

    private static SecurityOperationResult
        Failure(string message)
    {
        return new SecurityOperationResult(
            false,
            message);
    }

    private sealed record CreatedToken(
        AccountSecurityToken Token,
        string PlainToken);
}