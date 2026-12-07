using VikashERP.Web.Wasm.Models;

namespace VikashERP.Web.Wasm.Services.Interfaces;

public interface ICustomerShopService
{
    Task<CustomerShopResult> LoadMyShopAsync(CancellationToken cancellationToken = default);

    Task<CustomerShopResult> SaveMyShopAsync(CustomerShopSaveModel model, CancellationToken cancellationToken = default);
}
