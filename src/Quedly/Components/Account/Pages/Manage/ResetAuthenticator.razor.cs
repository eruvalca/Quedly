using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using Quedly.Data;

namespace Quedly.Components.Account.Pages.Manage;

public sealed partial class ResetAuthenticator(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IdentityRedirectManager redirectManager, ILogger<ResetAuthenticator> logger)
{
    private UserManager<ApplicationUser> UserManager => userManager;
    private SignInManager<ApplicationUser> SignInManager => signInManager;
    private IdentityRedirectManager RedirectManager => redirectManager;
    private ILogger<ResetAuthenticator> Logger => logger;

    private string? _message;

    [CascadingParameter]
    private HttpContext? SuppliedHttpContext { get; set; }

    private HttpContext HttpContext => SuppliedHttpContext ?? throw new InvalidOperationException("HttpContext is unavailable.");

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    protected override void OnInitialized()
    {
        _message = IdentityStatusMessage;
        IdentityStatusMessage = null;
    }

    private async Task OnSubmitAsync()
    {
        var user = await UserManager.GetUserAsync(HttpContext.User);
        if (user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        await UserManager.SetTwoFactorEnabledAsync(user, enabled: false);
        await UserManager.ResetAuthenticatorKeyAsync(user);
        var userId = await UserManager.GetUserIdAsync(user);
        LogAuthenticatorReset(Logger, userId);

        await SignInManager.RefreshSignInAsync(user);

        IdentityStatusMessage = "Your authenticator app key has been reset, you will need to configure your authenticator app using the new key.";
        RedirectManager.RedirectTo("Account/Manage/EnableAuthenticator");
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User with ID '{UserId}' has reset their authentication app key.")]
    private static partial void LogAuthenticatorReset(ILogger logger, string userId);
}
