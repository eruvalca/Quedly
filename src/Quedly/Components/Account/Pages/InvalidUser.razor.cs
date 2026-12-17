using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Quedly.Data;

namespace Quedly.Components.Account.Pages;

public sealed partial class InvalidUser(UserManager<ApplicationUser> userManager)
{
    private UserManager<ApplicationUser> UserManager => userManager;

    private string? _message;

    [CascadingParameter]
    private HttpContext? SuppliedHttpContext { get; set; }

    private HttpContext HttpContext => SuppliedHttpContext ?? throw new InvalidOperationException("HttpContext is unavailable.");

    protected override void OnInitialized() => _message = $"Error: Unable to load user with ID '{UserManager.GetUserId(HttpContext.User)}'.";
}
