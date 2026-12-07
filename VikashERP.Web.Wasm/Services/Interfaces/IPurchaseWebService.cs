using VikashERP.Web.Wasm.Models;

namespace VikashERP.Web.Wasm.Services.Interfaces;

public interface IPurchaseWebService
{
    Task<List<PurchaseEntryDto>> GetPurchaseEntriesAsync();
    Task<PurchaseEntryDto?> GetPurchaseEntryByIdAsync(Guid id);
    Task<Guid> CreatePurchaseEntryAsync(CreatePurchaseEntryDto dto);
    Task<bool> ApprovePurchaseEntryAsync(Guid id);
}

