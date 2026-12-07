using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VikashERP.Web.Wasm.Models;

namespace VikashERP.Web.Wasm.Services;

public interface ISalaryConfigurationService
{
    Task<List<SalaryConfigDto>> GetConfigurationsAsync();
    Task<List<RoleUserDto>> GetUsersByRoleAsync(string roleName);
    Task<bool> CreateConfigurationAsync(CreateSalaryConfigDto request);
    Task<bool> UpdateConfigurationAsync(Guid id, UpdateSalaryConfigDto request);
    Task<bool> DeleteConfigurationAsync(Guid id);
}
