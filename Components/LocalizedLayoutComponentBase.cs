using AdvancedAccounting.Modules.Core.Services;
using Microsoft.AspNetCore.Components;

namespace AdvancedAccounting.Components;

public abstract class LocalizedLayoutComponentBase
    : LayoutComponentBase, IDisposable
{
    private int _renderPending;
    private bool _disposed;

    [Inject]
    protected LanguageService LanguageService { get; set; } = null!;

    protected override void OnInitialized()
    {
        LanguageService.OnLanguageChanged += HandleLanguageChanged;
        base.OnInitialized();
    }

    protected string T(string key)
    {
        return LanguageService.T(key);
    }

    public virtual void Dispose()
    {
        _disposed = true;
        LanguageService.OnLanguageChanged -= HandleLanguageChanged;
        GC.SuppressFinalize(this);
    }

    private void HandleLanguageChanged()
    {
        RequestRender();
    }

    private void RequestRender()
    {
        if (_disposed ||
            Interlocked.Exchange(ref _renderPending, 1) == 1)
        {
            return;
        }

        _ = RenderAsync();
    }

    private async Task RenderAsync()
    {
        try
        {
            await InvokeAsync(() =>
            {
                Interlocked.Exchange(ref _renderPending, 0);

                if (!_disposed)
                {
                    StateHasChanged();
                }
            });
        }
        catch (ObjectDisposedException)
        {
            Interlocked.Exchange(ref _renderPending, 0);
        }
    }
}
