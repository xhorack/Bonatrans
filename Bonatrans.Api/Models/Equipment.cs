namespace Bonatrans.Api.Models;

public sealed class Equipment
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
