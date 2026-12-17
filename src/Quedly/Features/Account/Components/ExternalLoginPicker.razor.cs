using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Quedly.Data;

namespace Quedly.Features.Account.Components;

public sealed partial class ExternalLoginPicker(SignInManager<ApplicationUser> signInManager)
{
    private SignInManager<ApplicationUser> SignInManager => signInManager;

    private AuthenticationScheme[] _externalLogins = [];

    [SupplyParameterFromQuery]
    private string? ReturnUrl { get; set; }

    protected override async Task OnInitializedAsync() => _externalLogins = [.. await SignInManager.GetExternalAuthenticationSchemesAsync()];
}
