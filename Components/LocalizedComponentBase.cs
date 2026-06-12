using AdvancedAccounting.Modules.Core.Services;
using Microsoft.AspNetCore.Components;

namespace AdvancedAccounting.Components;

public abstract class LocalizedComponentBase : ComponentBase, IDisposable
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

    protected string Money(decimal value)
    {
        return LanguageService.FormatCurrency(value);
    }

    protected string MoneyInput(decimal baseValue)
    {
        return LanguageService.FormatCurrencyInput(baseValue);
    }

    protected bool TryMoneyInput(
        string? input,
        out decimal baseValue)
    {
        return LanguageService.TryParseCurrencyInput(
            input,
            out baseValue);
    }

    protected string LocalizedValue(string? value)
    {
        return LanguageService.LocalizeKnownValue(value);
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
