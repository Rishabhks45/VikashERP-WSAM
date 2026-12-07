using System;
using VikashERP.Web.Wasm.Services.Interfaces;
using VikashERP.Web.Wasm.Models;

namespace VikashERP.Web.Wasm.Services.Interfaces;

public interface IUserProfileService
{
    event Action<UserProfileDto>? OnProfileUpdated;
    void NotifyProfileUpdated(UserProfileDto profile);
    Task<UserAccountDto?> GetProfileAsync(Guid userId);
    Task<bool> UpdateProfileAsync(Guid userId, UpdateUserAccountDto profile);
}
