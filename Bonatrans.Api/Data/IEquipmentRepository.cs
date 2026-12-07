using Bonatrans.Api.Models;

namespace Bonatrans.Api.Data;

public interface IEquipmentRepository
{
    Task<IReadOnlyList<Equipment>> GetEquipmentAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken);
    Task SaveEquipmentAsync(IReadOnlyList<Equipment> equipment, CancellationToken cancellationToken);
}
