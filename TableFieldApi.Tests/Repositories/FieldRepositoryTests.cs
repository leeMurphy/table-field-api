using System.Text.Json;
using TableFieldApi.Models;
using TableFieldApi.Repositories;
using TableFieldApi.Tests.TestSupport;

namespace TableFieldApi.Tests.Repositories;

public class FieldRepositoryTests
{
    private const string ValidFieldsJson = """
        [
            { "id": "f1", "name": "Field One", "tableId": "1" },
            { "id": "f2", "name": "Field Two", "tableId": "1" },
            { "id": "f3", "name": "Field Three", "tableId": "2" }
        ]
        """;

    private static FieldRepository CreateRepository(TempDataFiles temp, string json, out string path)
    {
        path = temp.WriteFile("fields.json", json);
        return new FieldRepository(RepositoryTestHelpers.Options(fieldsPath: path), RepositoryTestHelpers.Environment());
    }

    private static FieldRepository CreateRepository(TempDataFiles temp, string json) => CreateRepository(temp, json, out _);

    [Fact]
    public void GetById_KnownId_ReturnsMatchingField()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidFieldsJson);

        var field = repo.GetById("f2");

        Assert.NotNull(field);
        Assert.Equal("Field Two", field!.Name);
        Assert.Equal("1", field.TableId);
    }

    [Fact]
    public void GetById_UnknownId_ReturnsNull()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidFieldsJson);

        Assert.Null(repo.GetById("nope"));
    }

    [Fact]
    public void GetByTableId_ReturnsAllFieldsForThatTable()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidFieldsJson);

        var fields = repo.GetByTableId("1");

        Assert.Equal(2, fields.Count);
        Assert.All(fields, f => Assert.Equal("1", f.TableId));
    }

    [Fact]
    public void GetByTableId_UnknownTable_ReturnsEmpty()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidFieldsJson);

        Assert.Empty(repo.GetByTableId("nope"));
    }

    [Fact]
    public void Constructor_MissingFile_ThrowsFileNotFoundException()
    {
        using var temp = new TempDataFiles();
        var missingPath = temp.PathFor("does-not-exist.json");

        Assert.Throws<FileNotFoundException>(() =>
            new FieldRepository(RepositoryTestHelpers.Options(fieldsPath: missingPath), RepositoryTestHelpers.Environment()));
    }

    [Fact]
    public void Constructor_MalformedJson_Throws()
    {
        using var temp = new TempDataFiles();

        Assert.Throws<JsonException>(() => CreateRepository(temp, "{ this is not valid json"));
    }

    [Fact]
    public void Add_NewField_AppearsInIndexesAndPersistsToDisk()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidFieldsJson, out var path);

        repo.Add(new Field("f4", "Field Four", "1"));

        Assert.NotNull(repo.GetById("f4"));
        Assert.Equal(3, repo.GetByTableId("1").Count);

        // Re-load from disk with a fresh instance to confirm the write actually persisted, not just memory.
        var reloaded = new FieldRepository(RepositoryTestHelpers.Options(fieldsPath: path), RepositoryTestHelpers.Environment());
        Assert.NotNull(reloaded.GetById("f4"));
        Assert.False(File.Exists($"{path}.tmp"));
    }

    [Fact]
    public void Add_FirstFieldForNewTable_CreatesNewIndexBucket()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidFieldsJson);

        repo.Add(new Field("f4", "Field Four", "999"));

        var fields = repo.GetByTableId("999");
        var field = Assert.Single(fields);
        Assert.Equal("f4", field.Id);
    }

    [Fact]
    public void Add_DuplicateId_ThrowsArgumentException()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidFieldsJson);

        Assert.Throws<ArgumentException>(() => repo.Add(new Field("f1", "Duplicate", "1")));
    }

    [Fact]
    public void Update_ExistingField_ReturnsTrueAndPersists()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidFieldsJson, out var path);

        var result = repo.Update(new Field("f1", "Renamed", "1"));

        Assert.True(result);
        Assert.Equal("Renamed", repo.GetById("f1")!.Name);

        var reloaded = new FieldRepository(RepositoryTestHelpers.Options(fieldsPath: path), RepositoryTestHelpers.Environment());
        Assert.Equal("Renamed", reloaded.GetById("f1")!.Name);
    }

    [Fact]
    public void Update_MissingField_ReturnsFalseAndDoesNotPersist()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidFieldsJson, out var path);
        var originalContent = File.ReadAllText(path);

        var result = repo.Update(new Field("nope", "X", "1"));

        Assert.False(result);
        Assert.Equal(originalContent, File.ReadAllText(path));
    }

    [Fact]
    public void Delete_ExistingField_ReturnsTrueRemovesFromIndexesAndPersists()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidFieldsJson, out var path);

        var result = repo.Delete("f1");

        Assert.True(result);
        Assert.Null(repo.GetById("f1"));
        Assert.Single(repo.GetByTableId("1"));

        var reloaded = new FieldRepository(RepositoryTestHelpers.Options(fieldsPath: path), RepositoryTestHelpers.Environment());
        Assert.Null(reloaded.GetById("f1"));
    }

    [Fact]
    public void Delete_MissingField_ReturnsFalseAndDoesNotPersist()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidFieldsJson, out var path);
        var originalContent = File.ReadAllText(path);

        var result = repo.Delete("nope");

        Assert.False(result);
        Assert.Equal(originalContent, File.ReadAllText(path));
    }

    [Fact]
    public void ConcurrentAdds_DoNotCorruptFileOrLoseWrites()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidFieldsJson, out var path);

        const int concurrentWrites = 50;
        var newIds = Enumerable.Range(0, concurrentWrites).Select(i => $"concurrent-{i}").ToList();

        Parallel.ForEach(newIds, id => repo.Add(new Field(id, $"Name {id}", "1")));

        Assert.All(newIds, id => Assert.NotNull(repo.GetById(id)));
        Assert.Equal(3 + concurrentWrites, repo.GetByTableId("1").Count + repo.GetByTableId("2").Count);
        Assert.False(File.Exists($"{path}.tmp"));

        var onDisk = JsonSerializer.Deserialize<List<Field>>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.Equal(3 + concurrentWrites, onDisk!.Count);
        Assert.All(newIds, id => Assert.Contains(onDisk, f => f.Id == id));
    }
}
