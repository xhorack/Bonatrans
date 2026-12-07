using System.Globalization;
using System.Text.RegularExpressions;
using Bonatrans.Api.Data;
using Bonatrans.Api.Models;

namespace Bonatrans.Api.Services;

public sealed class EquipmentCommandService(
    IEquipmentRepository repository,
    ILogger<EquipmentCommandService> logger)
{
    private readonly SemaphoreSlim _commandLock = new(1, 1);
    private static readonly Regex InventoryNumberPattern = new("^INV-[0-9]{4}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public async Task<Equipment> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var equipment = await repository.GetEquipmentAsync(cancellationToken);
        return equipment.FirstOrDefault(item => item.Id == id) ?? throw ApiException.NotFound(id);
    }

    public async Task<Equipment> CreateAsync(EquipmentWriteRequest request, CancellationToken cancellationToken)
    {
        await _commandLock.WaitAsync(cancellationToken);
        try
        {
            var equipment = (await repository.GetEquipmentAsync(cancellationToken)).ToList();
            var categories = await repository.GetCategoriesAsync(cancellationToken);
            ThrowIfInvalid(request, equipment, categories, currentId: null);

            var created = ToEquipment(request, Guid.NewGuid(), version: 1);
            equipment.Add(created);
            await repository.SaveEquipmentAsync(equipment, cancellationToken);
            logger.LogInformation("Created equipment record {EquipmentId} with inventory number {InventoryNumber}.", created.Id, created.InventoryNumber);
            return created;
        }
        finally
        {
            _commandLock.Release();
        }
    }

    public async Task<Equipment> UpdateAsync(Guid id, EquipmentWriteRequest request, CancellationToken cancellationToken)
    {
        await _commandLock.WaitAsync(cancellationToken);
        try
        {
            var equipment = (await repository.GetEquipmentAsync(cancellationToken)).ToList();
            var current = equipment.FirstOrDefault(item => item.Id == id) ?? throw ApiException.NotFound(id);
            EnsureVersion(current, request.Version);
            var categories = await repository.GetCategoriesAsync(cancellationToken);
            ThrowIfInvalid(request, equipment, categories, currentId: id);

            var updated = ToEquipment(request, id, current.Version + 1);
            updated.IsDeleted = current.IsDeleted;
            updated.DeletedAt = current.DeletedAt;
            equipment[equipment.IndexOf(current)] = updated;
            await repository.SaveEquipmentAsync(equipment, cancellationToken);
            logger.LogInformation("Updated equipment record {EquipmentId}. New version: {Version}.", id, updated.Version);
            return updated;
        }
        finally
        {
            _commandLock.Release();
        }
    }

    public async Task DeleteAsync(Guid id, int version, CancellationToken cancellationToken)
    {
        await _commandLock.WaitAsync(cancellationToken);
        try
        {
            var equipment = (await repository.GetEquipmentAsync(cancellationToken)).ToList();
            var current = equipment.FirstOrDefault(item => item.Id == id) ?? throw ApiException.NotFound(id);
            EnsureVersion(current, version);

            if (current.IsDeleted)
            {
                throw ApiException.Conflict("Záznam už byl zrušen.");
            }

            if (current.Status == EquipmentStatus.Assigned)
            {
                throw ApiException.Conflict("Přidělené vybavení nelze zrušit. Nejdříve ho vrať do skladu.");
            }

            current.IsDeleted = true;
            current.DeletedAt = DateTimeOffset.UtcNow;
            current.Version++;
            current.UpdatedAt = DateTimeOffset.UtcNow;
            await repository.SaveEquipmentAsync(equipment, cancellationToken);
            logger.LogInformation("Soft-deleted equipment record {EquipmentId}. New version: {Version}.", id, current.Version);
        }
        finally
        {
            _commandLock.Release();
        }
    }

    public async Task<Equipment> RestoreAsync(Guid id, int version, CancellationToken cancellationToken)
    {
        await _commandLock.WaitAsync(cancellationToken);
        try
        {
            var equipment = (await repository.GetEquipmentAsync(cancellationToken)).ToList();
            var current = equipment.FirstOrDefault(item => item.Id == id) ?? throw ApiException.NotFound(id);
            EnsureVersion(current, version);

            if (!current.IsDeleted)
            {
                throw ApiException.Conflict("Záznam není zrušený, proto ho nelze obnovit.");
            }

            current.IsDeleted = false;
            current.DeletedAt = null;
            current.Version++;
            current.UpdatedAt = DateTimeOffset.UtcNow;
            await repository.SaveEquipmentAsync(equipment, cancellationToken);
            logger.LogInformation("Restored equipment record {EquipmentId}. New version: {Version}.", id, current.Version);
            return current;
        }
        finally
        {
            _commandLock.Release();
        }
    }

    private static void EnsureVersion(Equipment current, int requestedVersion)
    {
        if (requestedVersion != current.Version)
        {
            throw ApiException.Conflict("Záznam mezitím změnil jiný uživatel. Načti znovu aktuální údaje a opakuj změnu.", "concurrency_conflict");
        }
    }

    private static void ThrowIfInvalid(
        EquipmentWriteRequest request,
        IReadOnlyCollection<Equipment> equipment,
        IReadOnlyCollection<Category> categories,
        Guid? currentId)
    {
        var errors = new Dictionary<string, List<string>>();
        void AddError(string field, string message)
        {
            if (!errors.TryGetValue(field, out var messages))
            {
                messages = [];
                errors[field] = messages;
            }

            messages.Add(message);
        }

        var inventoryNumber = request.InventoryNumber?.Trim() ?? "";
        if (inventoryNumber.Length == 0)
        {
            AddError(nameof(request.InventoryNumber), "Inventární číslo je povinné.");
        }
        else if (!InventoryNumberPattern.IsMatch(inventoryNumber))
        {
            AddError(nameof(request.InventoryNumber), "Použij formát INV-0000, například INV-0042.");
        }
        else if (equipment.Any(item => item.Id != currentId && string.Equals(item.InventoryNumber, inventoryNumber, StringComparison.OrdinalIgnoreCase)))
        {
            AddError(nameof(request.InventoryNumber), "Toto inventární číslo už existuje, včetně zrušených záznamů.");
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            AddError(nameof(request.Name), "Název je povinný.");
        }
        else if (request.Name.Trim().Length > 100)
        {
            AddError(nameof(request.Name), "Název může mít nejvýše 100 znaků.");
        }

        if (!Enum.IsDefined(request.Status))
        {
            AddError(nameof(request.Status), "Vyber platný stav vybavení.");
        }

        if (!categories.Any(category => category.Id == request.CategoryId))
        {
            AddError(nameof(request.CategoryId), "Vybraná kategorie neexistuje.");
        }

        if (request.Status == EquipmentStatus.Assigned)
        {
            if (string.IsNullOrWhiteSpace(request.AssignedTo))
            {
                AddError(nameof(request.AssignedTo), "U přiděleného vybavení je jméno zaměstnance povinné.");
            }
            else if (request.AssignedTo.Trim().Length > 100)
            {
                AddError(nameof(request.AssignedTo), "Jméno zaměstnance může mít nejvýše 100 znaků.");
            }

            if (request.AssignedDate is null)
            {
                AddError(nameof(request.AssignedDate), "U přiděleného vybavení je datum přidělení povinné.");
            }
        }
        else if (!string.IsNullOrWhiteSpace(request.AssignedTo) || request.AssignedDate is not null)
        {
            AddError(nameof(request.AssignedTo), "Údaje o přidělení vyplň pouze ve stavu Přiděleno.");
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (request.PurchaseDate == default)
        {
            AddError(nameof(request.PurchaseDate), "Datum pořízení je povinné.");
        }
        else if (request.PurchaseDate > today)
        {
            AddError(nameof(request.PurchaseDate), "Datum pořízení nesmí být v budoucnosti.");
        }

        if (request.PurchasePrice < 0)
        {
            AddError(nameof(request.PurchasePrice), "Pořizovací cena nesmí být záporná.");
        }
        else if (request.PurchasePrice != decimal.Round(request.PurchasePrice, 2))
        {
            AddError(nameof(request.PurchasePrice), "Cena může mít nejvýše dvě desetinná místa.");
        }

        if (request.WarrantyUntil is DateOnly warrantyUntil && warrantyUntil < request.PurchaseDate)
        {
            AddError(nameof(request.WarrantyUntil), "Konec záruky nesmí být před datem pořízení.");
        }

        if (request.Note?.Length > 1000)
        {
            AddError(nameof(request.Note), "Poznámka může mít nejvýše 1 000 znaků.");
        }

        if (errors.Count > 0)
        {
            throw ApiException.Validation(errors.ToDictionary(item => item.Key, item => item.Value.ToArray()));
        }
    }

    private static Equipment ToEquipment(EquipmentWriteRequest request, Guid id, int version) => new()
    {
        Id = id,
        InventoryNumber = request.InventoryNumber!.Trim(),
        Name = request.Name!.Trim(),
        CategoryId = request.CategoryId,
        Status = request.Status,
        AssignedTo = request.Status == EquipmentStatus.Assigned ? request.AssignedTo!.Trim() : null,
        AssignedDate = request.Status == EquipmentStatus.Assigned ? request.AssignedDate : null,
        PurchaseDate = request.PurchaseDate,
        PurchasePrice = request.PurchasePrice,
        WarrantyUntil = request.WarrantyUntil,
        Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
        Version = version,
        UpdatedAt = DateTimeOffset.UtcNow
    };
}
