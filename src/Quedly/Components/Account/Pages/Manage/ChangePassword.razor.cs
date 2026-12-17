using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using Quedly.Data;

namespace Quedly.Components.Account.Pages.Manage;

public sealed partial class ChangePassword(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IdentityRedirectManager redirectManager, ILogger<ChangePassword> logger)
{
    private UserManager<ApplicationUser> UserManager => userManager;
    private SignInManager<ApplicationUser> SignInManager => signInManager;
    private IdentityRedirectManager RedirectManager => redirectManager;
    private ILogger<ChangePassword> Logger => logger;

    private string? _message;
    private ApplicationUser? _user;
    private bool _hasPassword;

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

        _hasPassword = await UserManager.HasPasswordAsync(_user);
        if (!_hasPassword)
        {
            RedirectManager.RedirectTo("Account/Manage/SetPassword");
        }
    }

    private async Task OnValidSubmitAsync()
    {
        if (_user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        var changePasswordResult = await UserManager.ChangePasswordAsync(_user, Input.OldPassword, Input.NewPassword);
        if (!changePasswordResult.Succeeded)
        {
            _message = $"Error: {string.Join(',', changePasswordResult.Errors.Select(static error => error.Description))}";
            return;
        }

        await SignInManager.RefreshSignInAsync(_user);
        LogPasswordChanged(Logger);

        IdentityStatusMessage = "Your password has been changed";
        RedirectManager.RedirectToCurrentPage();
    }

    private sealed class InputModel
    {
        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Current password")]
        public string OldPassword { get; set; } = "";

        [Required]
        [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "New password")]
        public string NewPassword { get; set; } = "";

        [DataType(DataType.Password)]
        [Display(Name = "Confirm new password")]
        [Compare("NewPassword", ErrorMessage = "The new password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; } = "";
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User changed their password successfully.")]
    private static partial void LogPasswordChanged(ILogger logger);
}
