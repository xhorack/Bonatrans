namespace Bonatrans.Api.Services;

public sealed class ApiException(
    int statusCode,
    string title,
    string detail,
    IReadOnlyDictionary<string, string[]>? errors = null,
    string? code = null) : Exception(detail)
{
    public int StatusCode { get; } = statusCode;
    public string Title { get; } = title;
    public IReadOnlyDictionary<string, string[]>? Errors { get; } = errors;
    public string? Code { get; } = code;

    public static ApiException Validation(IReadOnlyDictionary<string, string[]> errors) =>
        new(StatusCodes.Status400BadRequest, "Chyba validace", "Zkontroluj zadané údaje.", errors);

    public static ApiException NotFound(Guid id) =>
        new(StatusCodes.Status404NotFound, "Záznam nenalezen", $"Vybavení {id} nebylo nalezeno.");

    public static ApiException Conflict(string detail, string? code = null) =>
        new(StatusCodes.Status409Conflict, "Konflikt při změně záznamu", detail, code: code);
}
