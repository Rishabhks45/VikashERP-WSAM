using Microsoft.AspNetCore.Components;

namespace VikashERP.Web.Wasm.Components.Shared;

public sealed record AppTableColumn<T>(
    string Title,
    Func<T, string> Display,
    Func<T, IComparable?> SortValue,
    bool RightAligned = false,
    Func<T, string>? ValueClass = null,
    RenderFragment<T>? CellTemplate = null);
