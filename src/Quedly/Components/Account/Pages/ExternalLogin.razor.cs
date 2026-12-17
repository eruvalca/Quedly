using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Quedly.Data;

namespace Quedly.Components.Account.Pages;

public sealed partial class ExternalLogin(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager, IUserStore<ApplicationUser> userStore, IEmailSender<ApplicationUser> emailSender, NavigationManager navigationManager, IdentityRedirectManager redirectManager, ILogger<ExternalLogin> logger)
{
    private SignInManager<ApplicationUser> SignInManager => signInManager;
    private UserManager<ApplicationUser> UserManager => userManager;
    private IUserStore<ApplicationUser> UserStore => userStore;
    private IEmailSender<ApplicationUser> EmailSender => emailSender;
    private NavigationManager NavigationManager => navigationManager;
    private IdentityRedirectManager RedirectManager => redirectManager;
    private ILogger<ExternalLogin> Logger => logger;

    public const string LoginCallbackAction = "LoginCallback";

    private string? _message;
    private ExternalLoginInfo? _externalLoginInfo;

    [CascadingParameter]
    private HttpContext? SuppliedHttpContext { get; set; }

    private HttpContext HttpContext => SuppliedHttpContext ?? throw new InvalidOperationException("HttpContext is unavailable.");

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }
    [SupplyParameterFromForm]
    private InputModel Input
    {
        get => field ??= new();
        set;
    }

    [SupplyParameterFromQuery]
    private string? RemoteError { get; set; }

    [SupplyParameterFromQuery]
    private string? ReturnUrl { get; set; }

    [SupplyParameterFromQuery]
    private string? Action { get; set; }

    private string? ProviderDisplayName => _externalLoginInfo?.ProviderDisplayName;

    protected override async Task OnInitializedAsync()
    {
        _message = IdentityStatusMessage;
        IdentityStatusMessage = null;

        if (RemoteError is not null)
        {
            IdentityStatusMessage = $"Error from external provider: {RemoteError}";
            RedirectManager.RedirectTo("Account/Login");
            return;
        }

        var info = await SignInManager.GetExternalLoginInfoAsync();
        if (info is null)
        {
            IdentityStatusMessage = "Error loading external login information.";
            RedirectManager.RedirectTo("Account/Login");
            return;
        }

        _externalLoginInfo = info;

        if (HttpMethods.IsGet(HttpContext.Request.Method))
        {
            if (string.Equals(Action, LoginCallbackAction, StringComparison.Ordinal))
            {
                await OnLoginCallbackAsync();
                return;
            }

            // We should only reach this page via the login callback, so redirect back to
            // the login page if we get here some other way.
            RedirectManager.RedirectTo("Account/Login");
        }
    }

    private async Task OnLoginCallbackAsync()
    {
        if (_externalLoginInfo is null)
        {
            IdentityStatusMessage = "Error loading external login information.";
            RedirectManager.RedirectTo("Account/Login");
            return;
        }

        // Sign in the user with this external login provider if the user already has a login.
        var result = await SignInManager.ExternalLoginSignInAsync(
            _externalLoginInfo.LoginProvider,
            _externalLoginInfo.ProviderKey,
            isPersistent: false,
            bypassTwoFactor: true);

        if (result.Succeeded)
        {
            LogExternalLoginSucceeded(
                Logger,
                _externalLoginInfo.Principal.Identity?.Name,
                _externalLoginInfo.LoginProvider);
            RedirectManager.RedirectTo(ReturnUrl);
            return;
        }
        if (result.IsLockedOut)
        {
            RedirectManager.RedirectTo("Account/Lockout");
            return;
        }

        // If the user does not have an account, then ask the user to create an account.
        if (_externalLoginInfo.Principal.HasClaim(static claim => string.Equals(claim.Type, ClaimTypes.Email, StringComparison.Ordinal)))
        {
            Input.Email = _externalLoginInfo.Principal.FindFirstValue(ClaimTypes.Email) ?? "";
        }
    }

    private async Task OnValidSubmitAsync()
    {
        if (_externalLoginInfo is null)
        {
            IdentityStatusMessage = "Error loading external login information during confirmation.";
            RedirectManager.RedirectTo("Account/Login");
            return;
        }

        var emailStore = GetEmailStore();
        var user = CreateUser();

        await UserStore.SetUserNameAsync(user, Input.Email, CancellationToken.None);
        await emailStore.SetEmailAsync(user, Input.Email, CancellationToken.None);

        var result = await UserManager.CreateAsync(user);
        if (result.Succeeded)
        {
            result = await UserManager.AddLoginAsync(user, _externalLoginInfo);
            if (result.Succeeded)
            {
                LogUserCreatedWithProvider(Logger, _externalLoginInfo.LoginProvider);

                var userId = await UserManager.GetUserIdAsync(user);
                var code = await UserManager.GenerateEmailConfirmationTokenAsync(user);
                code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

                var callbackUrl = NavigationManager.GetUriWithQueryParameters(
                    NavigationManager.ToAbsoluteUri("Account/ConfirmEmail").AbsoluteUri,
                    new Dictionary<string, object?>(StringComparer.Ordinal) { ["userId"] = userId, ["code"] = code });
                await EmailSender.SendConfirmationLinkAsync(user, Input.Email, HtmlEncoder.Default.Encode(callbackUrl));

                // If confirmation is required, we need to show the link if we don't have a real email sender
                if (!await SignInManager.CanSignInAsync(user))
                {
                    RedirectManager.RedirectTo(
                        "Account/RegisterConfirmation",
                        new Dictionary<string, object?>(StringComparer.Ordinal) { ["email"] = Input.Email });
                }
                else
                {
                    await SignInManager.SignInAsync(user, isPersistent: false, _externalLoginInfo.LoginProvider);
                    RedirectManager.RedirectTo(ReturnUrl);
                }
            }
        }
        else
        {
            _message = $"Error: {string.Join(',', result.Errors.Select(static error => error.Description))}";
        }
    }

    private ApplicationUser CreateUser()
    {
        try
        {
            return Activator.CreateInstance<ApplicationUser>();
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException($"Can't create an instance of '{nameof(ApplicationUser)}'. " +
                $"Ensure that '{nameof(ApplicationUser)}' is not an abstract class and has a parameterless constructor", exception);
        }
    }

    private IUserEmailStore<ApplicationUser> GetEmailStore()
    {
        if (!UserManager.SupportsUserEmail)
        {
            throw new NotSupportedException("The default UI requires a user store with email support.");
        }

        if (UserStore is not IUserEmailStore<ApplicationUser> emailStore)
        {
            throw new NotSupportedException("The default UI requires a user store with email support.");
        }

        return emailStore;
    }

    private sealed class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "{Name} logged in with {LoginProvider} provider.")]
    private static partial void LogExternalLoginSucceeded(ILogger logger, string? name, string loginProvider);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "User created an account using {Name} provider.")]
    private static partial void LogUserCreatedWithProvider(ILogger logger, string name);
}
