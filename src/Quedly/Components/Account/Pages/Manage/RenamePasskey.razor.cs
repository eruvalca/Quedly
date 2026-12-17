using System.Buffers.Text;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using Quedly.Data;

namespace Quedly.Components.Account.Pages.Manage;

public sealed partial class RenamePasskey(UserManager<ApplicationUser> userManager, IdentityRedirectManager redirectManager)
{
    private UserManager<ApplicationUser> UserManager => userManager;
    private IdentityRedirectManager RedirectManager => redirectManager;

    private ApplicationUser? _user;
    private UserPasskeyInfo? _passkey;

    [CascadingParameter]
    private HttpContext? SuppliedHttpContext { get; set; }

    private HttpContext HttpContext => SuppliedHttpContext ?? throw new InvalidOperationException("HttpContext is unavailable.");

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    [Parameter]
    public string? Id { get; set; }
    [SupplyParameterFromForm]
    private InputModel Input
    {
        get => field ??= new();
        set;
    }

    protected override async Task OnInitializedAsync()
    {
        if (IdentityStatusMessage is not null)
        {
            IdentityStatusMessage = null;
        }

        _user = await UserManager.GetUserAsync(HttpContext.User);
        if (_user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        if (string.IsNullOrEmpty(Id))
        {
            IdentityStatusMessage = "Error: The specified passkey ID had an invalid format.";
            RedirectManager.RedirectTo("Account/Manage/Passkeys");
            return;
        }

        byte[] credentialId;
        try
        {
            credentialId = Base64Url.DecodeFromChars(Id);
        }
        catch (FormatException)
        {
            IdentityStatusMessage = "Error: The specified passkey ID had an invalid format.";
            RedirectManager.RedirectTo("Account/Manage/Passkeys");
            return;
        }

        _passkey = await UserManager.GetPasskeyAsync(_user, credentialId);
        if (_passkey is null)
        {
            IdentityStatusMessage = "Error: The specified passkey could not be found.";
            RedirectManager.RedirectTo("Account/Manage/Passkeys");
            return;
        }
    }

    private async Task RenameAsync()
    {
        if (_user is null || _passkey is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        _passkey.Name = Input.Name;
        var result = await UserManager.AddOrUpdatePasskeyAsync(_user, _passkey);
        if (!result.Succeeded)
        {
            IdentityStatusMessage = "Error: The passkey could not be updated.";
            RedirectManager.RedirectTo("Account/Manage/Passkeys");
            return;
        }

        IdentityStatusMessage = "Passkey updated successfully.";
        RedirectManager.RedirectTo("Account/Manage/Passkeys");
    }

    private sealed class InputModel
    {
        [Required]
        [StringLength(200, ErrorMessage = "Passkey names must be no longer than {1} characters.")]
        public string Name { get; set; } = "";
    }
}
