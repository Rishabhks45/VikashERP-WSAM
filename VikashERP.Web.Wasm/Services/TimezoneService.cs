using System.Net.Http.Json;
using VikashERP.Web.Wasm.Helpers;
using VikashERP.Web.Wasm.Auth;
using VikashERP.Web.Wasm.Models;
using VikashERP.Web.Wasm.Services.Interfaces;

namespace VikashERP.Web.Wasm.Services;

public class TimezoneService : ITimezoneService
{
    private readonly BrowserAuthenticationStateProvider _auth;
    private readonly HttpClient _httpClient;

    public TimezoneService(BrowserAuthenticationStateProvider auth, IHttpClientFactory httpClientFactory)
    {
        _auth = auth;
        _httpClient = httpClientFactory.CreateClient("VikashERP.Api");
    }

    public string GetIanaId()
    {
        var claim = _auth.User.FindFirst("timezone_iana")?.Value;
        return string.IsNullOrWhiteSpace(claim) ? DateFormatHelper.DefaultIanaId : claim;
    }

    public string FormatDate(DateTime? utc, string empty = "—")
        => DateFormatHelper.FormatDate(utc, GetIanaId(), empty);

    public DateTime ToUtcDate(DateTime localDate)
        => DateFormatHelper.ToUtcDate(localDate, GetIanaId());

    public DateTime GetUserTime(DateTime utc)
        => DateFormatHelper.GetUserTime(utc, GetIanaId());

    public string FormatDateTime(DateTime utc)
        => DateFormatHelper.FormatDateTime(utc, GetIanaId());

    public async Task<List<TimezoneListItemDto>> GetActiveTimezonesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _httpClient.GetFromJsonAsync<List<TimezoneListItemDto>>("api/timezones/active", cancellationToken);
            return result ?? new List<TimezoneListItemDto>();
        }
        catch
        {
            return new List<TimezoneListItemDto>();
        }
    }
}
