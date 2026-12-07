namespace Bonatrans.Web.Models;

public enum EquipmentStatus
{
    InStock,
    Assigned,
    InRepair,
    Retired
}

public sealed record CategoryOption(Guid Id, string Name);

public sealed record EquipmentListRow(
    Guid Id,
    string InventoryNumber,
    string Name,
    Guid CategoryId,
    string CategoryName,
    string Status,
    string? AssignedTo,
    DateOnly? WarrantyUntil,
    int Version,
    bool IsDeleted,
    bool WarrantyExpiringSoon);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages);

public sealed class EquipmentDetails
{
    public Guid Id { get; set; }
    public string InventoryNumber { get; set; } = "";
    public string Name { get; set; } = "";
    public Guid CategoryId { get; set; }
    public EquipmentStatus Status { get; set; }
    public string? AssignedTo { get; set; }
    public DateOnly? AssignedDate { get; set; }
    public DateOnly PurchaseDate { get; set; }
    public decimal PurchasePrice { get; set; }
    public DateOnly? WarrantyUntil { get; set; }
    public string? Note { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public int Version { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed record EquipmentWriteRequest(
    string? InventoryNumber,
    string? Name,
    Guid CategoryId,
    EquipmentStatus Status,
    string? AssignedTo,
    DateOnly? AssignedDate,
    DateOnly PurchaseDate,
    decimal PurchasePrice,
    DateOnly? WarrantyUntil,
    string? Note,
    int Version);

public sealed record VersionRequest(int Version);
