using System.Text.Json;
using Microsoft.Extensions.Options;
using TableFieldApi.Models;
using TableFieldApi.Options;

namespace TableFieldApi.Repositories;

public class FieldRepository : IFieldRepository
{
    private readonly Dictionary<string, Field> _fieldsById;
    private readonly Dictionary<string, List<Field>> _fieldsByTableId;

    public FieldRepository(IOptions<DataFileOptions> options, IHostEnvironment environment)
    {
        var path = Path.Combine(environment.ContentRootPath, options.Value.FieldsFilePath);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Fields data file not found at '{path}'.", path);
        }

        var json = File.ReadAllText(path);
        var fields = JsonSerializer.Deserialize<List<Field>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException($"Fields data file at '{path}' deserialized to null.");

        _fieldsById = fields.ToDictionary(f => f.Id);
        _fieldsByTableId = fields.GroupBy(f => f.TableId).ToDictionary(g => g.Key, g => g.ToList());
    }

    public Field? GetById(string id) => _fieldsById.GetValueOrDefault(id);

    public IReadOnlyList<Field> GetByTableId(string tableId) =>
        _fieldsByTableId.TryGetValue(tableId, out var fields) ? fields : Array.Empty<Field>();
}
