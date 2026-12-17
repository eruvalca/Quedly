using Microsoft.AspNetCore.Identity;
using Quedly.Data;

namespace Quedly.Features.Account.Components;

public sealed partial class ManageNavMenu(SignInManager<ApplicationUser> signInManager)
{
    private SignInManager<ApplicationUser> SignInManager => signInManager;

    private bool _hasExternalLogins;

    protected override async Task OnInitializedAsync() => _hasExternalLogins = (await SignInManager.GetExternalAuthenticationSchemesAsync()).Any();
}
