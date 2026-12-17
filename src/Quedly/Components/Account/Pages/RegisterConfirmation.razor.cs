using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Quedly.Data;

namespace Quedly.Components.Account.Pages;

public sealed partial class RegisterConfirmation(UserManager<ApplicationUser> userManager, IEmailSender<ApplicationUser> emailSender, NavigationManager navigationManager, IdentityRedirectManager redirectManager)
{
    private UserManager<ApplicationUser> UserManager => userManager;
    private IEmailSender<ApplicationUser> EmailSender => emailSender;
    private NavigationManager NavigationManager => navigationManager;
    private IdentityRedirectManager RedirectManager => redirectManager;

    private string? _emailConfirmationLink;
    private string? _statusMessage;

    [CascadingParameter]
    private HttpContext? SuppliedHttpContext { get; set; }

    private HttpContext HttpContext => SuppliedHttpContext ?? throw new InvalidOperationException("HttpContext is unavailable.");

    [SupplyParameterFromQuery]
    private string? Email { get; set; }

    [SupplyParameterFromQuery]
    private string? ReturnUrl { get; set; }

    protected override async Task OnInitializedAsync()
    {
        if (Email is null)
        {
            RedirectManager.RedirectTo("");
            return;
        }

        var user = await UserManager.FindByEmailAsync(Email);
        if (user is null)
        {
            HttpContext.Response.StatusCode = StatusCodes.Status404NotFound;
            _statusMessage = "Error finding user for unspecified email";
        }
        else if (EmailSender is IdentityNoOpEmailSender)
        {
            // Once you add a real email sender, you should remove this code that lets you confirm the account
            var userId = await UserManager.GetUserIdAsync(user);
            var code = await UserManager.GenerateEmailConfirmationTokenAsync(user);
            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
            _emailConfirmationLink = NavigationManager.GetUriWithQueryParameters(
                NavigationManager.ToAbsoluteUri("Account/ConfirmEmail").AbsoluteUri,
                new Dictionary<string, object?>(StringComparer.Ordinal) { ["userId"] = userId, ["code"] = code, ["returnUrl"] = ReturnUrl });
        }
    }
}
