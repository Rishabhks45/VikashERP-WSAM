using VikashERP.Web.Wasm.Models;

namespace VikashERP.Web.Wasm.Services.Interfaces;

public interface IOrganizationBrandingService
{
    OrganizationPublicModel Current { get; }

    event Action? OnChange;

    Task InitializeAsync();

    Task RefreshAsync();


    string CssVariables { get; }

    string LogoSrc { get; }

    string FaviconSrc { get; }

    string PageTitle { get; }

    string AuthPanelStyle { get; }

    bool HasLoginBackgroundImage { get; }
}
