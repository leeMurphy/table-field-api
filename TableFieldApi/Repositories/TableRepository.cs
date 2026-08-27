using System.Text.Json;
using Microsoft.Extensions.Options;
using TableFieldApi.Models;
using TableFieldApi.Options;

namespace TableFieldApi.Repositories;

public class TableRepository : ITableRepository
{
    private static readonly JsonSerializerOptions DeserializeOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly Dictionary<string, Table> _tablesById;

    public TableRepository(IOptions<DataFileOptions> options, IHostEnvironment environment)
    {
        var path = Path.Combine(environment.ContentRootPath, options.Value.TablesFilePath);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Tables data file not found at '{path}'.", path);
        }

        var json = File.ReadAllText(path);
        var tables = JsonSerializer.Deserialize<List<Table>>(json, DeserializeOptions)
            ?? throw new InvalidOperationException($"Tables data file at '{path}' deserialized to null.");

        _tablesById = tables.ToDictionary(t => t.Id);
    }

    public Table? GetById(string id) => _tablesById.GetValueOrDefault(id);

    public IReadOnlyList<Table> Search(string name) =>
        [.. _tablesById.Values.Where(t => t.Name.Contains(name, StringComparison.OrdinalIgnoreCase))];
}
