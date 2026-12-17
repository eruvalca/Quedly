using System.Buffers.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using Quedly.Data;

namespace Quedly.Components.Account.Pages.Manage;

public sealed partial class Passkeys(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IdentityRedirectManager redirectManager)
{
    private UserManager<ApplicationUser> UserManager => userManager;
    private SignInManager<ApplicationUser> SignInManager => signInManager;
    private IdentityRedirectManager RedirectManager => redirectManager;

    private const int MaxPasskeyCount = 10;

    private string? _message;
    private ApplicationUser? _user;
    private IList<UserPasskeyInfo>? _currentPasskeys;

    [CascadingParameter]
    private HttpContext? SuppliedHttpContext { get; set; }

    private HttpContext HttpContext => SuppliedHttpContext ?? throw new InvalidOperationException("HttpContext is unavailable.");

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    [SupplyParameterFromForm]
    private string? Action { get; set; }

    [SupplyParameterFromForm]
    private string? CredentialId { get; set; }
    [SupplyParameterFromForm(FormName = "add-passkey")]
    private PasskeyInputModel Input
    {
        get => field ??= new();
        set;
    }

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
        _currentPasskeys = await UserManager.GetPasskeysAsync(_user);
    }

    private async Task AddPasskeyAsync()
    {
        if (_user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        if (!string.IsNullOrEmpty(Input.Error))
        {
            IdentityStatusMessage = $"Error: {Input.Error}";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        if (string.IsNullOrEmpty(Input.CredentialJson))
        {
            IdentityStatusMessage = "Error: The browser did not provide a passkey.";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        if (_currentPasskeys!.Count >= MaxPasskeyCount)
        {
            IdentityStatusMessage = "Error: You have reached the maximum number of allowed passkeys.";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        var attestationResult = await SignInManager.PerformPasskeyAttestationAsync(Input.CredentialJson);
        if (!attestationResult.Succeeded)
        {
            IdentityStatusMessage = $"Error: Could not add the passkey: {attestationResult.Failure.Message}";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        // If the authenticator is known, assign the inferred name
        if (PasskeyAuthenticators.TryGetDefaultDisplayName(attestationResult.Passkey, out var defaultName))
        {
            attestationResult.Passkey.Name = defaultName;
        }

        var addPasskeyResult = await UserManager.AddOrUpdatePasskeyAsync(_user, attestationResult.Passkey);
        if (!addPasskeyResult.Succeeded)
        {
            IdentityStatusMessage = "Error: The passkey could not be added to your account.";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        // If a name was inferred, go back to the passkeys list
        if (!string.IsNullOrEmpty(attestationResult.Passkey.Name))
        {
            IdentityStatusMessage = "Your passkey was added successfully.";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        // For unknown authenticators, prompt the user to enter a name
        var credentialIdBase64Url = Base64Url.EncodeToString(attestationResult.Passkey.CredentialId);
        RedirectManager.RedirectTo($"Account/Manage/RenamePasskey/{credentialIdBase64Url}");
    }

    private async Task UpdatePasskeyAsync()
    {
        switch (Action)
        {
            case "rename":
                RedirectManager.RedirectTo($"Account/Manage/RenamePasskey/{CredentialId}");
                break;
            case "delete":
                await DeletePasskeyAsync();
                break;
            default:
                IdentityStatusMessage = $"Error: Unknown action '{Action}'.";
                RedirectManager.RedirectToCurrentPage();
                break;
        }
    }

    private async Task DeletePasskeyAsync()
    {
        if (_user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        byte[] credentialId;
        try
        {
            credentialId = Base64Url.DecodeFromChars(CredentialId);
        }
        catch (FormatException)
        {
            IdentityStatusMessage = "Error: The specified passkey ID had an invalid format.";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        var result = await UserManager.RemovePasskeyAsync(_user, credentialId);
        if (!result.Succeeded)
        {
            IdentityStatusMessage = "Error: The passkey could not be deleted.";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        IdentityStatusMessage = "Passkey deleted successfully.";
        RedirectManager.RedirectToCurrentPage();
    }
}
