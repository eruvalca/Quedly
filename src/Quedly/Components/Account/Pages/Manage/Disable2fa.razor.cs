using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using Quedly.Data;

namespace Quedly.Components.Account.Pages.Manage;

public sealed partial class Disable2fa(UserManager<ApplicationUser> userManager, IdentityRedirectManager redirectManager, ILogger<Disable2fa> logger)
{
    private UserManager<ApplicationUser> UserManager => userManager;
    private IdentityRedirectManager RedirectManager => redirectManager;
    private ILogger<Disable2fa> Logger => logger;

    private string? _message;
    private ApplicationUser? _user;

    [CascadingParameter]
    private HttpContext? SuppliedHttpContext { get; set; }

    private HttpContext HttpContext => SuppliedHttpContext ?? throw new InvalidOperationException("HttpContext is unavailable.");

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        _message = IdentityStatusMessage;
        IdentityStatusMessage = null;

        _user = await UserManager.GetUserAsync(HttpContext.User);
        if (_user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        if (HttpMethods.IsGet(HttpContext.Request.Method) && !await UserManager.GetTwoFactorEnabledAsync(_user))
        {
            throw new InvalidOperationException("Cannot disable 2FA for user as it's not currently enabled.");
        }
    }

    private async Task OnSubmitAsync()
    {
        if (_user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        var disable2faResult = await UserManager.SetTwoFactorEnabledAsync(_user, enabled: false);
        if (!disable2faResult.Succeeded)
        {
            throw new InvalidOperationException("Unexpected error occurred disabling 2FA.");
        }

        var userId = await UserManager.GetUserIdAsync(_user);
        LogTwoFactorDisabled(Logger, userId);
        IdentityStatusMessage = "2fa has been disabled. You can reenable 2fa when you setup an authenticator app";
        RedirectManager.RedirectTo("Account/Manage/TwoFactorAuthentication");
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User with ID '{UserId}' has disabled 2fa.")]
    private static partial void LogTwoFactorDisabled(ILogger logger, string userId);
}
