using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.JSInterop;
using VikashERP.Web.Wasm.Auth;
using VikashERP.Web.Wasm.Services;

static void Assert(bool val, string name) { if (!val) throw new Exception(name); Console.WriteLine($"PASS {name}"); }
static string Token(string role, int seconds) {
    var payload = System.Text.Json.JsonSerializer.Serialize(new {
        sub = Guid.NewGuid(), email = "example@example.invalid", name = "Test", roles = new[]{role}, timezone_iana = "Asia/Kolkata", exp = DateTimeOffset.UtcNow.AddSeconds(seconds).ToUnixTimeSeconds()
    });
    return $"x.{Convert.ToBase64String(Encoding.UTF8.GetBytes(payload)).TrimEnd('=').Replace('+','-').Replace('/','_')}.y";
}
var js = new LocalJs();
var factory = new Factory();
var auth = new BrowserAuthenticationStateProvider(js, factory);
var login = new UserLoginResponse { Token = Token("SuperAdmin", 180), RefreshToken = "synthetic" };
Assert(await auth.SignInAsync(login, false), "sign-in");
Assert(js.Storage.Keys.Any(k=>k.StartsWith("sessionStorage")), "session store");
Assert(!js.Storage.Keys.Any(k=>k.StartsWith("localStorage")), "no persistent store");
var restored = new BrowserAuthenticationStateProvider(js, factory);
Assert((await restored.GetAuthenticationStateAsync()).User.IsInRole("SuperAdmin"), "reload preserves roles");
Assert(restored.User.FindFirst(ClaimTypes.Email)?.Value == "example@example.invalid" && restored.User.FindFirst("timezone_iana")?.Value == "Asia/Kolkata", "normalized claims");
factory.NextToken=Token("SuperAdmin", 240);
var requests = new Terminal(login.Token);
using var client = new HttpClient(new JwtTokenHandler(restored){InnerHandler=requests});
using var method = await client.GetAsync("https://api.example.invalid/a");
Assert(method.IsSuccessStatusCode && requests.RequestCount == 2 && factory.Refreshes == 1, "GET refreshed and cloned");
await restored.SignInAsync(login, true);
Assert(js.Storage.Keys.Any(k=>k.StartsWith("localStorage")) && !js.Storage.Keys.Any(k=>k.StartsWith("sessionStorage")), "remember-me storage");
using var write = await client.PostAsJsonAsync("https://api.example.invalid/a", new { qty = 1 });
Assert(write.StatusCode == HttpStatusCode.Unauthorized && requests.RequestCount == 3 && factory.Refreshes == 2, "POST never replayed");
await restored.SignOutAsync();
Assert(js.Storage.Count == 0 && !(await restored.GetAuthenticationStateAsync()).User.IsInRole("SuperAdmin"), "logout clears claims and both stores");
sealed class LocalJs : IJSRuntime {
    public Dictionary<string, string> Storage { get; } = new();
    public ValueTask<T> InvokeAsync<T>(string id, object?[]? args)=>InvokeAsync<T>(id, default, args);
    public ValueTask<T> InvokeAsync<T>(string id, CancellationToken ct, object?[]? args) {
        var starts = id.Split('.')[0] + ":" + (string)args![0]!;
        if (id.EndsWith("getItem")) return ValueTask.FromResult((T)(object?)Storage.GetValueOrDefault(starts)!);
        if (id.EndsWith("setItem")) Storage[starts] = (string)args[1]!;
        if (id.EndsWith("removeItem")) Storage.Remove(starts);
        return ValueTask.FromResult(default(T)!);
    }
}
sealed class Factory : HttpMessageHandler, IHttpClientFactory {
    public string? NextToken;
    public int Refreshes;
    public HttpClient CreateClient(string name)=>new HttpClient(this,false){BaseAddress=new Uri("https://api.example.invalid/")};
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct) {
        Refreshes++;
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(new UserLoginResponse{Token=NextToken!,RefreshToken="rotated"})});
    }
}
sealed class Terminal(string rejectedToken) : HttpMessageHandler {
    public int RequestCount;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct) {
        RequestCount++;
        return Task.FromResult(new HttpResponseMessage(req.Headers.Authorization?.Parameter == rejectedToken ? HttpStatusCode.Unauthorized : HttpStatusCode.OK));
    }
}
