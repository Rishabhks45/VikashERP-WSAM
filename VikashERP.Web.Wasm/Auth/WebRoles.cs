namespace VikashERP.Web.Wasm.Auth;

/// <summary>Existing Web role groups, including the role spellings already emitted by the API.</summary>
internal static class WebRoles
{
    public const string Administrators = "SuperAdmin, Super Admin, Admin";
    public const string Management = Administrators + ", Manager";
    public const string Office = Management + ", BackOfficeUser, Back Office User";
    public const string Staff = Management + ", Employee, BackOfficeUser, Back Office User";
}
