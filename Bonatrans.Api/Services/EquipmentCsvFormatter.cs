using System.Globalization;
using System.Text;
using Bonatrans.Api.Models;

namespace Bonatrans.Api.Services;

public static class EquipmentCsvFormatter
{
    public static byte[] Create(IReadOnlyList<EquipmentListItem> equipment)
    {
        var csv = new StringBuilder();
        csv.AppendLine("\uFEFFInventární číslo;Název;Kategorie;Stav;Přiděleno;Záruka do");

        foreach (var item in equipment)
        {
            var values = new[]
            {
                item.InventoryNumber,
                item.Name,
                item.CategoryName,
                StatusLabel(item.Status),
                item.AssignedTo ?? "",
                item.WarrantyUntil?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? ""
            };

            csv.AppendLine(string.Join(';', values.Select(Escape)));
        }

        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    private static string Escape(string value) => $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";

    private static string StatusLabel(EquipmentStatus status) => status switch
    {
        EquipmentStatus.InStock => "Skladem",
        EquipmentStatus.Assigned => "Přiděleno",
        EquipmentStatus.InRepair => "V opravě",
        EquipmentStatus.Retired => "Vyřazeno",
        _ => status.ToString()
    };
}
