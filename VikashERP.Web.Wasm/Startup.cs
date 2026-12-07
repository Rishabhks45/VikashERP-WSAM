using FluentValidation;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using VikashERP.Web.Wasm.Validation;
using VikashERP.Web.Wasm.Api;
using VikashERP.Web.Wasm.Auth;
using VikashERP.Web.Wasm.Services;
using VikashERP.Web.Wasm.Services.Interfaces;
using Cropper.Blazor.Extensions;

namespace VikashERP.Web.Wasm;

internal static class DependencyInjection
{
    public static void AddServices(this WebAssemblyHostBuilder builder)
    {
        var apiUri = ApiEndpoint.Resolve(builder.HostEnvironment.BaseAddress, builder.Configuration["ApiSettings:BaseUrl"]);

        builder.Services.AddWebApi(apiUri);
        builder.Services.AddWebAuthentication();

        builder.Services.AddCropper();
        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<INotificationService, NotificationService>();
        builder.Services.AddScoped<IDarkModeService, DarkModeService>();
        builder.Services.AddScoped<IOrganizationBrandingService, OrganizationBrandingService>();
        builder.Services.AddScoped<IFileUploadService, FileUploadService>();
        builder.Services.AddScoped<IUserProfileService, UserProfileService>();
        builder.Services.AddScoped<ICustomerShopService, CustomerShopService>();
        builder.Services.AddScoped<ICategoryService, CategoryService>();
        builder.Services.AddScoped<IProductWebService, ProductWebService>();
        builder.Services.AddScoped<ISupplierWebService, SupplierWebService>();
        builder.Services.AddScoped<IBrokerWebService, BrokerWebService>();
        builder.Services.AddScoped<IPurchaseWebService, PurchaseWebService>();
        builder.Services.AddScoped<IInventoryWebService, InventoryWebService>();
        builder.Services.AddScoped<ISalesWebService, SalesWebService>();
        builder.Services.AddScoped<ICustomerWebService, CustomerWebService>();
        builder.Services.AddScoped<IExpenseWebService, ExpenseWebService>();
        builder.Services.AddScoped<IHolidayWebService, HolidayWebService>();
        builder.Services.AddScoped<ITimezoneService, TimezoneService>();
        builder.Services.AddScoped<ISalaryConfigurationService, SalaryConfigurationService>();
        builder.Services.AddValidatorsFromAssemblyContaining<LoginFormModelValidator>();
    }
}
