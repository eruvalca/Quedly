using Microsoft.AspNetCore.Components;

namespace Quedly.Components.Account.Common;

public sealed partial class StatusMessage
{
    [Parameter]
    public string? Message { get; set; }
}
