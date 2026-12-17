using Microsoft.AspNetCore.Components;

namespace Quedly.Features.Account.Components;

public sealed partial class ShowRecoveryCodes
{
    [Parameter]
    public IReadOnlyList<string> RecoveryCodes { get; set; } = [];

    [Parameter]
    public string? StatusMessage { get; set; }
}
