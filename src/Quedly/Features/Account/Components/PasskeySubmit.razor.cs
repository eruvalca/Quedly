using Microsoft.AspNetCore.Components;

namespace Quedly.Features.Account.Components;

public sealed partial class PasskeySubmit
{
    [Parameter]
    [EditorRequired]
    public PasskeyOperation Operation { get; set; }
    [Parameter]
    [EditorRequired]
    public string Name { get; set; } = string.Empty;

    [Parameter]
    public string? EmailName { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }
}
