using System.Globalization;

namespace VikashERP.Web.Wasm.Components.Shared;

public sealed record AppSelectOption(string Value, string Label, bool Disabled)
{
    public string? SearchText { get; init; }

    public static AppSelectOption From(object? value, string? label, bool disabled = false) =>
        new(Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty, label ?? string.Empty, disabled);
}
