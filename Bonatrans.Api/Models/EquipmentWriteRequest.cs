namespace Bonatrans.Api.Models;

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
