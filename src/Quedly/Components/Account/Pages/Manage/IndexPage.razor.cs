using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using Quedly.Data;

namespace Quedly.Components.Account.Pages.Manage;

public sealed partial class IndexPage(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IdentityRedirectManager redirectManager)
{
    private UserManager<ApplicationUser> UserManager => userManager;
    private SignInManager<ApplicationUser> SignInManager => signInManager;
    private IdentityRedirectManager RedirectManager => redirectManager;

    private string? _message;
    private ApplicationUser? _user;
    private string? _username;
    private string? _phoneNumber;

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

        _username = await UserManager.GetUserNameAsync(_user);
        _phoneNumber = await UserManager.GetPhoneNumberAsync(_user);

        Input.PhoneNumber ??= _phoneNumber;
    }

    private async Task OnValidSubmitAsync()
    {
        if (_user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        if (!string.Equals(Input.PhoneNumber, _phoneNumber, StringComparison.Ordinal))
        {
            var setPhoneResult = await UserManager.SetPhoneNumberAsync(_user, Input.PhoneNumber);
            if (!setPhoneResult.Succeeded)
            {
                IdentityStatusMessage = "Error: Failed to set phone number.";
                RedirectManager.RedirectToCurrentPage();
                return;
            }
        }

        await SignInManager.RefreshSignInAsync(_user);
        IdentityStatusMessage = "Your profile has been updated";
        RedirectManager.RedirectToCurrentPage();
    }

    private sealed class InputModel
    {
        [Phone]
        [Display(Name = "Phone number")]
        public string? PhoneNumber { get; set; }
    }
}
