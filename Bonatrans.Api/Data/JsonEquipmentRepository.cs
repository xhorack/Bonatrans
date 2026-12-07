using System.Text.Json;
using System.Text.Json.Serialization;
using Bonatrans.Api.Models;

namespace Bonatrans.Api.Data;

public sealed class JsonEquipmentRepository : IEquipmentRepository
{
    private readonly string _dataDirectory;
    private readonly SemaphoreSlim _fileLock = new(1, 1);
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonEquipmentRepository(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configuredDirectory = configuration["Storage:DataDirectory"] ?? "App_Data";
        _dataDirectory = Path.IsPathRooted(configuredDirectory)
            ? configuredDirectory
            : Path.Combine(environment.ContentRootPath, configuredDirectory);
    }

    public async Task<IReadOnlyList<Equipment>> GetEquipmentAsync(CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            return await ReadJsonAsync<List<Equipment>>("equipment.json", cancellationToken);
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public async Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            return await ReadJsonAsync<List<Category>>("categories.json", cancellationToken);
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public async Task SaveEquipmentAsync(IReadOnlyList<Equipment> equipment, CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        var temporaryPath = Path.Combine(_dataDirectory, $"equipment.{Guid.NewGuid():N}.tmp");
        try
        {
            Directory.CreateDirectory(_dataDirectory);
            await using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, useAsync: true))
            {
                await JsonSerializer.SerializeAsync(stream, equipment, _jsonOptions, cancellationToken);
                await stream.FlushAsync(cancellationToken);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, Path.Combine(_dataDirectory, "equipment.json"), overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }

            _fileLock.Release();
        }
    }

    private async Task<T> ReadJsonAsync<T>(string fileName, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_dataDirectory, fileName);
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        return await JsonSerializer.DeserializeAsync<T>(stream, _jsonOptions, cancellationToken)
            ?? throw new InvalidDataException($"Soubor {fileName} neobsahuje platná data.");
    }
}
