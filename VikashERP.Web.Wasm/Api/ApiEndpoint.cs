namespace VikashERP.Web.Wasm.Api;

internal static class ApiEndpoint
{
    public static Uri Resolve(string webBaseAddress, string? configuredApiBase)
    {
        var configured = configuredApiBase?.Trim();
        var apiBase = string.IsNullOrEmpty(configured) ? webBaseAddress : configured;

        if (!Uri.TryCreate(apiBase.TrimEnd('/') + "/", UriKind.Absolute, out var apiUri)
            || (apiUri.Scheme != Uri.UriSchemeHttp && apiUri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException("Configure ApiSettings:BaseUrl as an absolute HTTP(S) URL.");
        }

        return apiUri;
    }
}
