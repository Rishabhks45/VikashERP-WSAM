using Microsoft.Extensions.DependencyInjection;
using VikashERP.Web.Wasm.Auth;

namespace VikashERP.Web.Wasm.Api;

internal static class WebApiRegistration
{
    public static IServiceCollection AddWebApi(this IServiceCollection services, Uri baseAddress)
    {
        services.AddHttpClient("VikashERP.Api.Anonymous", client => client.BaseAddress = baseAddress);
        services.AddHttpClient("VikashERP.Api", client => client.BaseAddress = baseAddress)
            .AddHttpMessageHandler<JwtTokenHandler>();
        services.AddTransient<JwtTokenHandler>();
        services.AddScoped<HttpClient>(provider =>
            provider.GetRequiredService<IHttpClientFactory>().CreateClient("VikashERP.Api"));
        return services;
    }
}
