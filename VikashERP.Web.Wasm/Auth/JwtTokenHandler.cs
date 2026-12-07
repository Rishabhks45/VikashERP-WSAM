using System.Net;
using System.Net.Http.Headers;

namespace VikashERP.Web.Wasm.Auth;

public sealed class JwtTokenHandler(BrowserAuthenticationStateProvider auth) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await auth.GetAccessTokenAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized || string.IsNullOrWhiteSpace(token))
            return response;

        var refreshed = await auth.GetAccessTokenAsync(cancellationToken, rejectedToken: token);

        // Never replay a write, especially invoices, stock, or payments.
        if (string.IsNullOrWhiteSpace(refreshed) || refreshed == token ||
            (request.Method != HttpMethod.Get && request.Method != HttpMethod.Head) ||
            request.Content is not null)
            return response;

        using var retry = new HttpRequestMessage(request.Method, request.RequestUri)
        {
            Version = request.Version,
            VersionPolicy = request.VersionPolicy
        };
        foreach (var header in request.Headers)
            retry.Headers.TryAddWithoutValidation(header.Key, header.Value);
        foreach (var option in request.Options)
            retry.Options.Set(new HttpRequestOptionsKey<object?>(option.Key), option.Value);
        retry.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refreshed);
        response.Dispose();
        return await base.SendAsync(retry, cancellationToken);
    }
}
