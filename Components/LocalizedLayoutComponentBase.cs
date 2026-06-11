using AdvancedAccounting.Modules.Core.Services;
using Microsoft.AspNetCore.Components;

namespace AdvancedAccounting.Components;

public abstract class LocalizedLayoutComponentBase
    : LayoutComponentBase, IDisposable
{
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
        LanguageService.OnLanguageChanged -= HandleLanguageChanged;
        GC.SuppressFinalize(this);
    }

    private void HandleLanguageChanged()
    {
        _ = InvokeAsync(StateHasChanged);
    }
}
