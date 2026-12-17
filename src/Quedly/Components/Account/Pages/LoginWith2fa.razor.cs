using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Quedly.Data;

namespace Quedly.Components.Account.Pages;

public sealed partial class LoginWith2fa(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager, IdentityRedirectManager redirectManager, ILogger<LoginWith2fa> logger)
{
    private SignInManager<ApplicationUser> SignInManager => signInManager;
    private UserManager<ApplicationUser> UserManager => userManager;
    private IdentityRedirectManager RedirectManager => redirectManager;
    private ILogger<LoginWith2fa> Logger => logger;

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

    [SupplyParameterFromQuery]
    private bool RememberMe { get; set; }

    protected override async Task OnInitializedAsync()
    {
        // Ensure the User has gone through the username & password screen first
        User = await SignInManager.GetTwoFactorAuthenticationUserAsync() ??
            throw new InvalidOperationException("Unable to load two-factor authentication User.");
    }

    private async Task OnValidSubmitAsync()
    {
        var authenticatorCode = Input.TwoFactorCode!.Replace(" ", string.Empty, StringComparison.Ordinal).Replace("-", string.Empty, StringComparison.Ordinal);
        var result = await SignInManager.TwoFactorAuthenticatorSignInAsync(authenticatorCode, RememberMe, Input.RememberMachine);
        var userId = await UserManager.GetUserIdAsync(User);

        if (result.Succeeded)
        {
            LogTwoFactorLoginSucceeded(Logger, userId);
            RedirectManager.RedirectTo(ReturnUrl);
        }
        else if (result.IsLockedOut)
        {
            LogUserLockedOut(Logger, userId);
            RedirectManager.RedirectTo("Account/Lockout");
        }
        else
        {
            LogInvalidAuthenticatorCode(Logger, userId);
            _message = "Error: Invalid authenticator code.";
        }
    }

    private sealed class InputModel
    {
        [Required]
        [StringLength(7, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
        [DataType(DataType.Text)]
        [Display(Name = "Authenticator code")]
        public string? TwoFactorCode { get; set; }

        [Display(Name = "Remember this machine")]
        public bool RememberMachine { get; set; }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User with ID '{UserId}' logged in with 2fa.")]
    private static partial void LogTwoFactorLoginSucceeded(ILogger logger, string userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "User with ID '{UserId}' account locked out.")]
    private static partial void LogUserLockedOut(ILogger logger, string userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Invalid authenticator code entered for User with ID '{UserId}'.")]
    private static partial void LogInvalidAuthenticatorCode(ILogger logger, string userId);
}
