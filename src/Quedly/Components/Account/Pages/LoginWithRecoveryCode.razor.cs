using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Quedly.Data;

namespace Quedly.Components.Account.Pages;

public sealed partial class LoginWithRecoveryCode(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager, IdentityRedirectManager redirectManager, ILogger<LoginWithRecoveryCode> logger)
{
    private SignInManager<ApplicationUser> SignInManager => signInManager;
    private UserManager<ApplicationUser> UserManager => userManager;
    private IdentityRedirectManager RedirectManager => redirectManager;
    private ILogger<LoginWithRecoveryCode> Logger => logger;

    private string? _message;
    private ApplicationUser User
    {
        get => field ?? throw new InvalidOperationException("The user must be loaded before this operation.");
        set;
    }

    [SupplyParameterFromForm]
    private InputModel Input
    {
        get => field ??= new();
        set;
    }

    [SupplyParameterFromQuery]
    private string? ReturnUrl { get; set; }

    protected override async Task OnInitializedAsync()
    {
        // Ensure the User has gone through the username & password screen first
        User = await SignInManager.GetTwoFactorAuthenticationUserAsync() ??
            throw new InvalidOperationException("Unable to load two-factor authentication User.");
    }

    private async Task OnValidSubmitAsync()
    {
        var recoveryCode = Input.RecoveryCode.Replace(" ", string.Empty, StringComparison.Ordinal);

        var result = await SignInManager.TwoFactorRecoveryCodeSignInAsync(recoveryCode);

        var userId = await UserManager.GetUserIdAsync(User);

        if (result.Succeeded)
        {
            LogRecoveryCodeLoginSucceeded(Logger, userId);
            RedirectManager.RedirectTo(ReturnUrl);
        }
        else if (result.IsLockedOut)
        {
            LogUserLockedOut(Logger);
            RedirectManager.RedirectTo("Account/Lockout");
        }
        else
        {
            LogInvalidRecoveryCode(Logger, userId);
            _message = "Error: Invalid recovery code entered.";
        }
    }

    private sealed class InputModel
    {
        [Required]
        [DataType(DataType.Text)]
        [Display(Name = "Recovery Code")]
        public string RecoveryCode { get; set; } = "";
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User with ID '{UserId}' logged in with a recovery code.")]
    private static partial void LogRecoveryCodeLoginSucceeded(ILogger logger, string userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "User account locked out.")]
    private static partial void LogUserLockedOut(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Invalid recovery code entered for User with ID '{UserId}'.")]
    private static partial void LogInvalidRecoveryCode(ILogger logger, string userId);
}
