using System.Net.Http.Json;
using System.Text.Json;
using VikashERP.Web.Wasm.Models;
using VikashERP.Web.Wasm.Services.Interfaces;

namespace VikashERP.Web.Wasm.Services;

public class InventoryWebService : IInventoryWebService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;

    public InventoryWebService(IHttpClientFactory httpClientFactory)
    {
        _httpClient = httpClientFactory.CreateClient("VikashERP.Api");
    }

    public async Task<List<GodownStockDto>> GetGodownStockAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("/api/inventory/stock");
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<List<GodownStockDto>>(JsonOptions);
                return result ?? new List<GodownStockDto>();
            }
            return new List<GodownStockDto>();
        }
        catch
        {
            return new List<GodownStockDto>();
        }
    }
}
