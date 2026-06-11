using AdvancedAccounting.Modules.Core.Services;
using Microsoft.AspNetCore.Components;

namespace AdvancedAccounting.Components;

public abstract class LocalizedComponentBase : ComponentBase, IDisposable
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

    protected string Money(decimal value)
    {
        return LanguageService.FormatCurrency(value);
    }

    protected string Number(decimal value, string format = "N2")
    {
        return LanguageService.FormatNumber(value, format);
    }

    protected string Number(double value, string format = "N2")
    {
        return LanguageService.FormatNumber(value, format);
    }

    protected string Number(int value, string format = "N0")
    {
        return LanguageService.FormatNumber(
            Convert.ToDecimal(value),
            format);
    }

    protected string DateText(
        DateTime value,
        string format = "yyyy/MM/dd")
    {
        return LanguageService.FormatDate(value, format);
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
