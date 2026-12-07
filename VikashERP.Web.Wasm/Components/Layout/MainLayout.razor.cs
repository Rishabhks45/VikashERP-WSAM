using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using VikashERP.Web.Wasm.Models;
using VikashERP.Web.Wasm.Services.Interfaces;

namespace VikashERP.Web.Wasm.Components.Layout;

public partial class MainLayout : IDisposable
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthStateProvider { get; set; } = default!;
    [Inject] private IDarkModeService DarkModeService { get; set; } = default!;
    [Inject] private IOrganizationBrandingService OrganizationBranding { get; set; } = default!;
    [Inject] private IUserProfileService UserProfileService { get; set; } = default!;
    [Inject] private IJSRuntime JSRuntime { get; set; } = default!;
    [Inject] private IHttpClientFactory HttpClientFactory { get; set; } = default!;

    private bool _drawerOpen;
    private bool _sidebarCollapsed;
    private bool _accountMenuOpen;
    private bool _profileImageFailed;
    private string BrandName => string.IsNullOrWhiteSpace(OrganizationBranding.Current.DisplayName)
        ? "Vikash Iron & Steel"
        : OrganizationBranding.Current.DisplayName.Trim();
    private string? CurrentSection
    {
        get
        {
            var segment = Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath.Trim('/').Split('/').FirstOrDefault();
            if (string.IsNullOrWhiteSpace(segment)) return null;
            return string.Join(' ', segment.Split('-').Select(word =>
                word.Length == 0 ? word : char.ToUpperInvariant(word[0]) + word[1..]));
        }
    }
    private string _userName = "User";
    private string _userEmail = string.Empty;
    private string _userRole = string.Empty;
    private string _userInitials = "U";
    private Guid? _userId;
    private string? _userProfilePictureUrl;
    private string _displayRole => string.IsNullOrWhiteSpace(_userRole) ? "Staff" : _userRole;

    protected override async Task OnInitializedAsync()
    {
        AuthStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
        DarkModeService.OnChange += OnDarkModeChanged;
        OrganizationBranding.OnChange += OnBrandingChanged;
        UserProfileService.OnProfileUpdated += HandleProfileUpdated;
        Navigation.LocationChanged += OnLocationChanged;
        await OrganizationBranding.InitializeAsync();
        await LoadUserAsync();
    }

    private void OnBrandingChanged() => InvokeAsync(StateHasChanged);

    private void OnDarkModeChanged() => InvokeAsync(StateHasChanged);

    private async void OnAuthenticationStateChanged(Task<AuthenticationState> task)
    {
        await LoadUserAsync();
        await LoadUserProfileFromStorageAsync();
        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadUserAsync()
    {
        var authState = await AuthStateProvider.GetAuthenticationStateAsync();
        var user = authState.User;

        if (user.Identity?.IsAuthenticated != true)
        {
            _userId = null;
            _userName = "User";
            _userEmail = string.Empty;
            _userRole = string.Empty;
            _userInitials = "U";
            _userProfilePictureUrl = null;
            return;
        }

        _userName = GetClaim(user, ClaimTypes.Name, "name") ?? "User";
        _userEmail = GetClaim(user, ClaimTypes.Email, JwtRegisteredClaimNames.Email, "email") ?? string.Empty;
        _userRole = user.FindFirst(ClaimTypes.Role)?.Value
            ?? user.FindFirst("roles")?.Value
            ?? string.Empty;
        _userInitials = GetInitials(_userName);
        _userProfilePictureUrl = GetClaim(user, "picture", ClaimTypes.Uri);
        _profileImageFailed = false;
        
        var userIdStr = GetClaim(user, ClaimTypes.NameIdentifier, JwtRegisteredClaimNames.Sub, "sub");
        if (Guid.TryParse(userIdStr, out var uid))
            _userId = uid;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            try
            {
                _sidebarCollapsed = await JSRuntime.InvokeAsync<string?>("localStorage.getItem", "vikash-sidebar-compact") == "true";
            }
            catch (JSException) { }
            await LoadUserProfileFromStorageAsync();
            StateHasChanged();
        }
    }

    private async Task LoadUserProfileFromStorageAsync()
    {
        try
        {
            if (string.IsNullOrEmpty(_userEmail))
            {
                var authState = await AuthStateProvider.GetAuthenticationStateAsync();
                var user = authState.User;
                _userEmail = GetClaim(user, ClaimTypes.Email, JwtRegisteredClaimNames.Email, "email") ?? string.Empty;
                
                var userIdStr = GetClaim(user, ClaimTypes.NameIdentifier, JwtRegisteredClaimNames.Sub, "sub");
                if (Guid.TryParse(userIdStr, out var uid))
                    _userId = uid;
            }

            if (_userId.HasValue)
            {
                var profile = await UserProfileService.GetProfileAsync(_userId.Value);
                if (profile != null)
                {
                    if (!string.IsNullOrEmpty(profile.FirstName) || !string.IsNullOrEmpty(profile.LastName))
                    {
                        _userName = $"{profile.FirstName} {profile.LastName}".Trim();
                        _userInitials = GetInitials(_userName);
                    }
                    if (!string.IsNullOrEmpty(profile.ProfilePictureUrl))
                    {
                        _userProfilePictureUrl = profile.ProfilePictureUrl;
                        _profileImageFailed = false;
                    }
                    StateHasChanged();
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading user profile from server: {ex.Message}");
        }
    }

    private void HandleProfileUpdated(UserProfileDto profile)
    {
        if (profile != null)
        {
            _userName = $"{profile.FirstName} {profile.LastName}".Trim();
            if (string.IsNullOrEmpty(_userName))
            {
                _userName = profile.Email;
            }
            _userInitials = GetInitials(_userName);
            _userProfilePictureUrl = profile.ProfilePictureUrl;
            _profileImageFailed = false;
            InvokeAsync(StateHasChanged);
        }
    }

    private static string? GetClaim(ClaimsPrincipal user, params string[] types)
    {
        foreach (var type in types)
        {
            var value = user.FindFirst(type)?.Value?.Trim();
            if (!string.IsNullOrWhiteSpace(value))
                return value;
        }

        return null;
    }

    private static string GetInitials(string name)
    {
        if (string.IsNullOrEmpty(name)) return "U";

        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1) return parts[0][0].ToString().ToUpper();
        return (parts[0][0].ToString() + parts[parts.Length - 1][0].ToString()).ToUpper();
    }

    private string GetImageUrl(string? path)
    {
        if (string.IsNullOrEmpty(path)) return "";
        if (path.StartsWith("http") || path.StartsWith("data:")) return path;
        
        if (path.StartsWith("/"))
            path = path.Substring(1);
            
        var client = HttpClientFactory.CreateClient("VikashERP.Api");
        return $"{client.BaseAddress}{path}";
    }

    private void DrawerToggle()
    {
        _accountMenuOpen = false;
        _drawerOpen = !_drawerOpen;
    }

    private void CloseDrawer() => _drawerOpen = false;
    private void ToggleAccountMenu() => _accountMenuOpen = !_accountMenuOpen;
    private void CloseAccountMenu() => _accountMenuOpen = false;

    private void HandleAccountMenuKeyDown(Microsoft.AspNetCore.Components.Web.KeyboardEventArgs args)
    {
        if (args.Key == "Escape")
        {
            _accountMenuOpen = false;
        }
    }

    private void OnLocationChanged(object? sender, Microsoft.AspNetCore.Components.Routing.LocationChangedEventArgs args)
    {
        CloseDrawer();
        CloseAccountMenu();
        _ = InvokeAsync(StateHasChanged);
    }

    private async Task ToggleSidebarAsync()
    {
        _sidebarCollapsed = !_sidebarCollapsed;
        try
        {
            await JSRuntime.InvokeVoidAsync("localStorage.setItem", "vikash-sidebar-compact", _sidebarCollapsed ? "true" : "false");
        }
        catch (JSException) { }
    }

    private Task ToggleDarkMode()
    {
        _accountMenuOpen = false;
        return DarkModeService.ToggleAsync();
    }

    private void Logout()
    {
        _accountMenuOpen = false;
        Navigation.NavigateTo("/account/logout");
    }

    private string _globalSearchQuery = string.Empty;

    private void SearchProducts() =>
        Navigation.NavigateTo($"/customer-dashboard?search={Uri.EscapeDataString(_globalSearchQuery.Trim())}");

    private void ResetSearchAndGoHome()
    {
        _globalSearchQuery = string.Empty;
        Navigation.NavigateTo("/customer-dashboard");
    }

    public void Dispose()
    {
        Navigation.LocationChanged -= OnLocationChanged;
        AuthStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
        DarkModeService.OnChange -= OnDarkModeChanged;
        OrganizationBranding.OnChange -= OnBrandingChanged;
        UserProfileService.OnProfileUpdated -= HandleProfileUpdated;
    }
}
