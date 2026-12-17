using Microsoft.AspNetCore.Components;

namespace Quedly.Components.Account.Common;

public sealed partial class ShowRecoveryCodes
{
    [Parameter]
    public IReadOnlyList<string> RecoveryCodes { get; set; } = [];

    [Parameter]
    public string? StatusMessage { get; set; }
}
