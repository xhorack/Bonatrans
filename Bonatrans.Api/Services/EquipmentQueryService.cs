using System.Globalization;
using System.Text;
using Bonatrans.Api.Data;
using Bonatrans.Api.Models;

namespace Bonatrans.Api.Services;

public sealed record EquipmentQuery(
    int Page,
    string? Search,
    Guid? CategoryId,
    EquipmentStatus? Status,
    string? SortBy,
    string? SortDirection,
    bool IncludeDeleted);

public sealed record EquipmentListItem(
    Guid Id,
    string InventoryNumber,
    string Name,
    Guid CategoryId,
    string CategoryName,
    EquipmentStatus Status,
    string? AssignedTo,
    int Version,
    bool IsDeleted);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages);

public sealed class EquipmentQueryService(IEquipmentRepository repository)
{
    private const int PageSize = 10;

    public async Task<PagedResult<EquipmentListItem>> GetPageAsync(EquipmentQuery query, CancellationToken cancellationToken)
    {
        var equipment = await repository.GetEquipmentAsync(cancellationToken);
        var categories = await repository.GetCategoriesAsync(cancellationToken);
        var categoryNames = categories.ToDictionary(category => category.Id, category => category.Name);

        IEnumerable<Equipment> filtered = equipment;
        if (!query.IncludeDeleted)
        {
            filtered = filtered.Where(item => !item.IsDeleted);
        }

        if (query.CategoryId is Guid categoryId)
        {
            filtered = filtered.Where(item => item.CategoryId == categoryId);
        }

        if (query.Status is EquipmentStatus status)
        {
            filtered = filtered.Where(item => item.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = Normalize(query.Search);
            filtered = filtered.Where(item =>
                Normalize(item.InventoryNumber).Contains(search, StringComparison.Ordinal)
                || Normalize(item.Name).Contains(search, StringComparison.Ordinal));
        }

        var totalCount = filtered.Count();
        var sorted = Sort(filtered, query.SortBy, query.SortDirection);
        var page = Math.Max(1, query.Page);
        var items = sorted
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(item => new EquipmentListItem(
                item.Id,
                item.InventoryNumber,
                item.Name,
                item.CategoryId,
                categoryNames.GetValueOrDefault(item.CategoryId, "Neznámá kategorie"),
                item.Status,
                item.AssignedTo,
                item.Version,
                item.IsDeleted))
            .ToArray();

        return new PagedResult<EquipmentListItem>(items, page, PageSize, totalCount, (int)Math.Ceiling(totalCount / (double)PageSize));
    }

    private static IOrderedEnumerable<Equipment> Sort(IEnumerable<Equipment> equipment, string? sortBy, string? direction)
    {
        var descending = string.Equals(direction, "desc", StringComparison.OrdinalIgnoreCase);
        var key = sortBy?.ToLowerInvariant();

        var czechComparer = StringComparer.Create(CultureInfo.GetCultureInfo("cs-CZ"), ignoreCase: true);
        IOrderedEnumerable<Equipment> ordered = (key, descending) switch
        {
            ("name", false) => equipment.OrderBy(item => item.Name, czechComparer),
            ("name", true) => equipment.OrderByDescending(item => item.Name, czechComparer),
            ("status", false) => equipment.OrderBy(item => item.Status),
            ("status", true) => equipment.OrderByDescending(item => item.Status),
            (_, false) => equipment.OrderBy(item => item.InventoryNumber, StringComparer.OrdinalIgnoreCase),
            _ => equipment.OrderByDescending(item => item.InventoryNumber, StringComparer.OrdinalIgnoreCase)
        };

        return ordered.ThenBy(item => item.InventoryNumber, StringComparer.OrdinalIgnoreCase);
    }

    private static string Normalize(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var result = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                result.Append(char.ToLowerInvariant(character));
            }
        }

        return result.ToString().Normalize(NormalizationForm.FormC);
    }
}
