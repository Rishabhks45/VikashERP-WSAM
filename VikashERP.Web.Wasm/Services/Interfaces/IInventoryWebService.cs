using System.Collections.Generic;
using System.Threading.Tasks;
using VikashERP.Web.Wasm.Models;

namespace VikashERP.Web.Wasm.Services.Interfaces;

public interface IInventoryWebService
{
    Task<List<GodownStockDto>> GetGodownStockAsync();
}
