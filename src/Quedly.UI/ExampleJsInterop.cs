using Microsoft.JSInterop;

namespace Quedly.UI;

// This class provides an example of how JavaScript functionality can be wrapped
// in a .NET class for easy consumption. The associated JavaScript module is
// loaded on demand when first needed.
//
// This class can be registered as scoped DI service and then injected into Blazor
// components for use.

public sealed class ExampleJsInterop(IJSRuntime jsRuntime) : IAsyncDisposable
{
    private readonly Lazy<Task<IJSObjectReference>> _moduleTask = new(async () =>
    {
        try
        {
            return await jsRuntime.InvokeAsync<IJSObjectReference>(
                "import",
                CancellationToken.None,
                "./_content/Quedly.UI/exampleJsInterop.js").AsTask();
        }
        catch (JSException ex)
        {
            throw new InvalidOperationException("Unable to import the JavaScript module.", ex);
        }
    });

    public async ValueTask<string> PromptAsync(string message, CancellationToken cancellationToken = default)
    {
        var module = await _moduleTask.Value;

        try
        {
            return await module.InvokeAsync<string>("showPrompt", cancellationToken, message);
        }
        catch (JSException ex)
        {
            throw new InvalidOperationException("Unable to invoke the showPrompt JavaScript function.", ex);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_moduleTask.IsValueCreated)
        {
            var module = await _moduleTask.Value;
            await module.DisposeAsync();
        }

        GC.SuppressFinalize(this);
    }
}
