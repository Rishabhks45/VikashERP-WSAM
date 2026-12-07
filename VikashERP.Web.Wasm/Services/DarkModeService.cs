using Microsoft.JSInterop;
using VikashERP.Web.Wasm.Services.Interfaces;

namespace VikashERP.Web.Wasm.Services;

public class DarkModeService : IDarkModeService
{
    private const string StorageKey = "vikash-dark-mode";
    private readonly IJSRuntime _js;
    private bool _isDarkMode;
    private bool _initialized;

    public DarkModeService(IJSRuntime js) => _js = js;

    public bool IsDarkMode => _isDarkMode;

    public event Action? OnChange;

    public async Task InitializeAsync()
    {
        if (_initialized)
            return;

        try
        {
            var stored = await _js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            _isDarkMode = stored == "true";
            await _js.InvokeVoidAsync("vikashTheme.apply", _isDarkMode);
        }
        catch
        {
            _isDarkMode = false;
        }

        _initialized = true;
        OnChange?.Invoke();
    }

    public async Task SetDarkModeAsync(bool isDarkMode)
    {
        if (_isDarkMode == isDarkMode && _initialized)
            return;

        _isDarkMode = isDarkMode;
        _initialized = true;

        try
        {
            await _js.InvokeVoidAsync("vikashTheme.apply", isDarkMode);
            await _js.InvokeVoidAsync("localStorage.setItem", StorageKey, isDarkMode ? "true" : "false");
        }
        catch
        {
            // In private mode keep the preference for the current session.
        }

        OnChange?.Invoke();
    }

    public Task ToggleAsync() => SetDarkModeAsync(!_isDarkMode);
}
