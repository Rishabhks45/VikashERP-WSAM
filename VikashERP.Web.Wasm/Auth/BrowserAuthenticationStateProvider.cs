using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using VikashERP.Web.Wasm.Services;

namespace VikashERP.Web.Wasm.Auth;

public sealed class BrowserAuthenticationStateProvider(
    IJSRuntime js, IHttpClientFactory clients) : AuthenticationStateProvider
{
    private const string StorageKey = "vikasherp.session";
    private static readonly ClaimsPrincipal Anonymous = new(new ClaimsIdentity());
    private readonly SemaphoreSlim _gate = new(1, 1);
    private BrowserSession? _session;
    private bool _restored;

    public ClaimsPrincipal User { get; private set; } = Anonymous;

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        await GetAccessTokenAsync();
        return new AuthenticationState(User);
    }

    public async Task<bool> SignInAsync(UserLoginResponse response, bool rememberMe)
    {
        if (!TryReadClaims(response.Token, out var user, out var expiry) ||
            expiry <= DateTimeOffset.UtcNow)
            return false;

        await _gate.WaitAsync();
        try
        {
            _restored = true;
            _session = new BrowserSession(response.Token, response.RefreshToken, rememberMe, expiry);
            await PersistAsync();
            SetUser(user, notify: true);
            return true;
        }
        finally { _gate.Release(); }
    }

    public async Task SignOutAsync()
    {
        await _gate.WaitAsync();
        try { await ClearAsync(); }
        finally { _gate.Release(); }
    }

    public async Task<string?> GetAccessTokenAsync(
        CancellationToken cancellationToken = default,
        string? rejectedToken = null)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!_restored)
                await RestoreAsync();

            var current = _session;
            if (current is null)
                return null;

            var expired = current.ExpiresUtc <= DateTimeOffset.UtcNow;
            var explicitlyRejected = !string.IsNullOrEmpty(rejectedToken) && rejectedToken == current.AccessToken;
            if (!expired && !explicitlyRejected)
                return current.AccessToken;

            if (string.IsNullOrWhiteSpace(current.RefreshToken))
            {
                await ClearAsync();
                return null;
            }

            var client = clients.CreateClient("VikashERP.Api.Anonymous");
            try
            {
                using var result = await client.PostAsJsonAsync(
                    "api/auth/refresh-token",
                    new { AccessToken = current.AccessToken, RefreshToken = current.RefreshToken },
                    cancellationToken);

                if (result.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
                {
                    await ClearAsync();
                    return null;
                }

                if (!result.IsSuccessStatusCode)
                    return null;

                var refreshed = await result.Content.ReadFromJsonAsync<UserLoginResponse>(
                    cancellationToken: cancellationToken);
                if (refreshed is null ||
                    !TryReadClaims(refreshed.Token, out var user, out var expiry) ||
                    expiry <= DateTimeOffset.UtcNow)
                    return null;

                _session = new BrowserSession(refreshed.Token, refreshed.RefreshToken, current.RememberMe, expiry);
                await PersistAsync();
                SetUser(user, notify: true);
                return _session.AccessToken;
            }
            catch (HttpRequestException) { return null; }
            catch (JsonException) { return null; }
            finally
            {
                if (expired && ReferenceEquals(_session, current))
                    SetUser(Anonymous, notify: false);
            }
        }
        finally { _gate.Release(); }
    }

    private async Task RestoreAsync()
    {
        _restored = true;
        foreach (var storage in new[] { "sessionStorage", "localStorage" })
        {
            try
            {
                var json = await js.InvokeAsync<string?>(storage + ".getItem", StorageKey);
                if (string.IsNullOrEmpty(json))
                    continue;

                var saved = JsonSerializer.Deserialize<BrowserSession>(json);
                if (saved is null || !TryReadClaims(saved.AccessToken, out var user, out var expiry))
                {
                    await js.InvokeVoidAsync(storage + ".removeItem", StorageKey);
                    continue;
                }

                _session = saved with { RememberMe = storage == "localStorage", ExpiresUtc = expiry };
                User = expiry > DateTimeOffset.UtcNow ? user : Anonymous;
                return;
            }
            catch (JsonException) { await js.InvokeVoidAsync(storage + ".removeItem", StorageKey); }
            catch (JSException) { /* Sign-in remains available in memory if storage is unavailable. */ }
        }
    }

    private async Task PersistAsync()
    {
        if (_session is null)
            return;
        var storage = _session.RememberMe ? "localStorage" : "sessionStorage";
        await RemoveStoredAsync(_session.RememberMe ? "sessionStorage" : "localStorage");
        try
        {
            await js.InvokeVoidAsync(storage + ".setItem", StorageKey, JsonSerializer.Serialize(_session));
        }
        catch (JSException) { /* Keep the current session usable even if browser storage is disabled. */ }
    }

    private async Task ClearAsync()
    {
        _restored = true;
        _session = null;
        await RemoveStoredAsync("sessionStorage");
        await RemoveStoredAsync("localStorage");
        SetUser(Anonymous, notify: true);
    }

    private async Task RemoveStoredAsync(string storage)
    {
        try { await js.InvokeVoidAsync(storage + ".removeItem", StorageKey); }
        catch (JSException) { }
    }

    private void SetUser(ClaimsPrincipal user, bool notify)
    {
        User = user;
        if (notify)
            NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(user)));
    }

    // These claims are presentation state, not authorization proof. The existing
    // API remains responsible for validating the token and every protected action.
    private static bool TryReadClaims(string token, out ClaimsPrincipal user, out DateTimeOffset expiry)
    {
        user = Anonymous;
        expiry = default;
        var parts = token.Split('.');
        if (parts.Length != 3)
            return false;
        try
        {
            var base64 = parts[1].Replace('-', '+').Replace('_', '/');
            base64 = base64.PadRight((base64.Length + 3) / 4 * 4, '=');
            using var json = JsonDocument.Parse(Convert.FromBase64String(base64));
            if (json.RootElement.ValueKind != JsonValueKind.Object ||
                !json.RootElement.TryGetProperty("exp", out var exp) ||
                exp.ValueKind != JsonValueKind.Number || !exp.TryGetInt64(out var seconds))
                return false;

            expiry = DateTimeOffset.FromUnixTimeSeconds(seconds);
            var claims = new List<Claim>();
            foreach (var item in json.RootElement.EnumerateObject())
            {
                if (item.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var element in item.Value.EnumerateArray())
                        AddClaim(item.Name, element);
                }
                else
                    AddClaim(item.Name, item.Value);
            }

            user = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer", ClaimTypes.Name, ClaimTypes.Role));
            return true;

            void AddClaim(string name, JsonElement element)
            {
                if (element.ValueKind is not (JsonValueKind.String or JsonValueKind.Number))
                    return;
                var value = element.ToString();
                var mapped = name switch
                {
                    "name" => ClaimTypes.Name,
                    "email" => ClaimTypes.Email,
                    "sub" => ClaimTypes.NameIdentifier,
                    "roles" or "role" => ClaimTypes.Role,
                    _ => name
                };
                claims.Add(new Claim(name, value));
                if (mapped != name && !claims.Any(c => c.Type == mapped && c.Value == value))
                    claims.Add(new Claim(mapped, value));
            }
        }
        catch (Exception ex) when (ex is JsonException or FormatException or ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private sealed record BrowserSession(
        string AccessToken, string RefreshToken, bool RememberMe, DateTimeOffset ExpiresUtc);
}
