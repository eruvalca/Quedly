using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Quedly.Data;

namespace Quedly.Components.Account.Pages;

public sealed partial class ResendEmailConfirmation(UserManager<ApplicationUser> userManager, IEmailSender<ApplicationUser> emailSender, NavigationManager navigationManager)
{
    private UserManager<ApplicationUser> UserManager => userManager;
    private IEmailSender<ApplicationUser> EmailSender => emailSender;
    private NavigationManager NavigationManager => navigationManager;

    private string? _message;
    [SupplyParameterFromForm]
    private InputModel Input
    {
        get => field ??= new();
        set;
    }

    protected override void OnInitialized()
    {
    }

    private async Task OnValidSubmitAsync()
    {
        var user = await UserManager.FindByEmailAsync(Input.Email!);
        if (user is null)
        {
            _message = "Verification email sent. Please check your email.";
            return;
        }

        var userId = await UserManager.GetUserIdAsync(user);
        var code = await UserManager.GenerateEmailConfirmationTokenAsync(user);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
        var callbackUrl = NavigationManager.GetUriWithQueryParameters(
            NavigationManager.ToAbsoluteUri("Account/ConfirmEmail").AbsoluteUri,
            new Dictionary<string, object?>(StringComparer.Ordinal) { ["userId"] = userId, ["code"] = code });
        var storedEmail = await UserManager.GetEmailAsync(user);
        if (string.IsNullOrEmpty(storedEmail))
        {
            throw new InvalidOperationException("Users must have an email.");
        }

        await EmailSender.SendConfirmationLinkAsync(user, storedEmail, HtmlEncoder.Default.Encode(callbackUrl));

        _message = "Verification email sent. Please check your email.";
    }

    private sealed class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";
    }
}
