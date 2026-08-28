using System.Text.Json;
using Microsoft.Extensions.Options;
using TableFieldApi.Models;
using TableFieldApi.Options;

namespace TableFieldApi.Repositories;

public class FieldRepository : IFieldRepository
{
    private static readonly JsonSerializerOptions DeserializeOptions = new() { PropertyNameCaseInsensitive = true };
    private static readonly JsonSerializerOptions SerializeOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };

    private readonly string _path;
    private readonly Dictionary<string, Field> _fieldsById;
    private readonly Dictionary<string, List<Field>> _fieldsByTableId;
    private readonly object _lock = new();

    public FieldRepository(IOptions<DataFileOptions> options, IHostEnvironment environment)
    {
        _path = Path.Combine(environment.ContentRootPath, options.Value.FieldsFilePath);

        if (!File.Exists(_path))
        {
            throw new FileNotFoundException($"Fields data file not found at '{_path}'.", _path);
        }

        var json = File.ReadAllText(_path);
        var fields = JsonSerializer.Deserialize<List<Field>>(json, DeserializeOptions)
            ?? throw new InvalidOperationException($"Fields data file at '{_path}' deserialized to null.");

        _fieldsById = fields.ToDictionary(f => f.Id);
        _fieldsByTableId = fields.GroupBy(f => f.TableId).ToDictionary(g => g.Key, g => g.ToList());
    }

    public Field? GetById(string id)
    {
        lock (_lock)
        {
            return _fieldsById.GetValueOrDefault(id);
        }
    }

    public IReadOnlyList<Field> GetByTableId(string tableId)
    {
        lock (_lock)
        {
            // Snapshot copy: the backing list is mutated in place by Add/Update/Delete, and callers
            // may enumerate the result after the lock is released.
            return _fieldsByTableId.TryGetValue(tableId, out var fields) ? fields.ToList() : [];
        }
    }

    public void Add(Field field)
    {
        lock (_lock)
        {
            if (!_fieldsById.TryAdd(field.Id, field))
            {
                throw new ArgumentException($"A field with id '{field.Id}' already exists.", nameof(field));
            }

            if (!_fieldsByTableId.TryGetValue(field.TableId, out var bucket))
            {
                bucket = [];
                _fieldsByTableId[field.TableId] = bucket;
            }

            bucket.Add(field);

            Persist();
        }
    }

    public bool Update(Field field)
    {
        lock (_lock)
        {
            if (!_fieldsById.TryGetValue(field.Id, out var existing))
            {
                return false;
            }

            // TableId is immutable once a field is created (enforced by the service layer) — the
            // existing record's TableId is what determines which index bucket to update.
            _fieldsById[field.Id] = field;
            var bucket = _fieldsByTableId[existing.TableId];
            bucket[bucket.FindIndex(f => f.Id == field.Id)] = field;

            Persist();
            return true;
        }
    }

    public bool Delete(string id)
    {
        lock (_lock)
        {
            if (!_fieldsById.TryGetValue(id, out var existing))
            {
                return false;
            }

            _fieldsById.Remove(id);
            _fieldsByTableId[existing.TableId].RemoveAll(f => f.Id == id);

            Persist();
            return true;
        }
    }

    // Caller must hold _lock. Writes to a temp file in the same directory, then swaps it in with a
    // single move so a reader (or a crash mid-write) never observes a partially-written file.
    private void Persist()
    {
        var json = JsonSerializer.Serialize(_fieldsById.Values, SerializeOptions);

        var tempPath = $"{_path}.tmp";
        File.WriteAllText(tempPath, json);
        MoveWithRetry(tempPath, _path);
    }

    // On Windows, File.Move can transiently fail with IOException/UnauthorizedAccessException when
    // something else (observed: antivirus real-time scanning) briefly holds a handle on the
    // destination right after it's written. Retry a few times with a short backoff rather than
    // surfacing a spurious failure for what is otherwise a correctly-serialized write.
    private static void MoveWithRetry(string sourcePath, string destinationPath)
    {
        const int maxAttempts = 5;

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Move(sourcePath, destinationPath, overwrite: true);
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts && ex is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(10 * attempt);
            }
        }
    }
}
