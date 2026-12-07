using System.Text.Json.Serialization;
using Bonatrans.Api.Data;
using Bonatrans.Api.Models;
using Bonatrans.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
    };
});

builder.Services.AddSingleton<IEquipmentRepository, JsonEquipmentRepository>();
builder.Services.AddSingleton<EquipmentQueryService>();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();

var api = app.MapGroup("/api");

api.MapGet("/categories", async (IEquipmentRepository repository, CancellationToken cancellationToken) =>
    Results.Ok(await repository.GetCategoriesAsync(cancellationToken)));

api.MapGet("/equipment/export", async (
    string? search,
    Guid? categoryId,
    string? status,
    string? sortBy,
    string? sortDirection,
    bool? includeDeleted,
    EquipmentQueryService queryService,
    CancellationToken cancellationToken) =>
{
    EquipmentStatus? parsedStatus = null;
    if (!string.IsNullOrWhiteSpace(status))
    {
        if (!Enum.TryParse<EquipmentStatus>(status, ignoreCase: true, out var value) || !Enum.IsDefined(value))
        {
            return (IResult)Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["status"] = ["Neznámý stav vybavení."]
            });
        }

        parsedStatus = value;
    }

    var query = new EquipmentQuery(1, search, categoryId, parsedStatus, sortBy, sortDirection, includeDeleted ?? false);
    var items = await queryService.GetFilteredAsync(query, cancellationToken);
    var fileName = $"evidence-vybaveni-{DateTime.Today:yyyyMMdd}.csv";

    return Results.File(EquipmentCsvFormatter.Create(items), "text/csv; charset=utf-8", fileName);
});

api.MapGet("/equipment", async (
    int? page,
    string? search,
    Guid? categoryId,
    string? status,
    string? sortBy,
    string? sortDirection,
    bool? includeDeleted,
    EquipmentQueryService queryService,
    CancellationToken cancellationToken) =>
{
    EquipmentStatus? parsedStatus = null;
    if (!string.IsNullOrWhiteSpace(status))
    {
        if (!Enum.TryParse<EquipmentStatus>(status, ignoreCase: true, out var value) || !Enum.IsDefined(value))
        {
            return (IResult)Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["status"] = ["Neznámý stav vybavení."]
            });
        }

        parsedStatus = value;
    }

    var result = await queryService.GetPageAsync(
        new EquipmentQuery(page ?? 1, search, categoryId, parsedStatus, sortBy, sortDirection, includeDeleted ?? false),
        cancellationToken);

    return Results.Ok(result);
});

app.Run();
