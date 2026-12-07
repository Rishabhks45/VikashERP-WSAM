using System;

namespace VikashERP.Web.Wasm.Models;

public class HolidayDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public bool IsRecurring { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateHolidayDto
{
    public string Name { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public bool IsRecurring { get; set; }
    public string? Description { get; set; }
}

public class UpdateHolidayDto
{
    public string Name { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public bool IsRecurring { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}

public class HolidayFormModel
{
    public string Name { get; set; } = string.Empty;
    public DateOnly? Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public bool IsRecurring { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public string Category { get; set; } = "Regional";
}
