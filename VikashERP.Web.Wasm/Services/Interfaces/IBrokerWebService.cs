using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VikashERP.Web.Wasm.Models.Brokers;

namespace VikashERP.Web.Wasm.Services.Interfaces;

public interface IBrokerWebService
{
    Task<List<BrokerListDto>> GetBrokersAsync();
    Task<BrokerDto?> GetBrokerByIdAsync(Guid id);
    Task<BrokerDto?> CreateBrokerAsync(BrokerFormModel model);
    Task<BrokerDto?> UpdateBrokerAsync(Guid id, BrokerFormModel model);
    Task<bool> DeleteBrokerAsync(Guid id);
    Task<List<BrokerLedgerEntryDto>> GetBrokerLedgerAsync(Guid brokerId);
    Task<bool> RecordBrokerTransactionAsync(CreateBrokerTransactionDto dto);
    Task<List<RecentBrokerTransactionDto>> GetRecentBrokerTransactionsAsync();
}

