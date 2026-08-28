using System.Text.Json;
using TableFieldApi.Repositories;
using TableFieldApi.Tests.TestSupport;

namespace TableFieldApi.Tests.Repositories;

public class TableRepositoryTests
{
    private const string ValidTablesJson = """
        [
            { "id": "1", "name": "Alpha", "isBasedOnCard": false },
            { "id": "2", "name": "Beta", "isBasedOnCard": true }
        ]
        """;

    private static TableRepository CreateRepository(TempDataFiles temp, string json)
    {
        var path = temp.WriteFile("tables.json", json);
        return new TableRepository(RepositoryTestHelpers.Options(tablesPath: path), RepositoryTestHelpers.Environment());
    }

    [Fact]
    public void GetById_KnownId_ReturnsMatchingTable()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidTablesJson);

        var table = repo.GetById("2");

        Assert.NotNull(table);
        Assert.Equal("2", table!.Id);
        Assert.Equal("Beta", table.Name);
        Assert.True(table.IsBasedOnCard);
    }

    [Fact]
    public void GetById_UnknownId_ReturnsNull()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidTablesJson);

        Assert.Null(repo.GetById("nope"));
    }

    [Fact]
    public void Search_IsCaseInsensitiveAndPartialMatch()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidTablesJson);

        var results = repo.Search("ALP");

        var table = Assert.Single(results);
        Assert.Equal("Alpha", table.Name);
    }

    [Fact]
    public void Search_NoMatches_ReturnsEmpty()
    {
        using var temp = new TempDataFiles();
        var repo = CreateRepository(temp, ValidTablesJson);

        Assert.Empty(repo.Search("zzz"));
    }

    [Fact]
    public void Constructor_MissingFile_ThrowsFileNotFoundException()
    {
        using var temp = new TempDataFiles();
        var missingPath = temp.PathFor("does-not-exist.json");

        Assert.Throws<FileNotFoundException>(() =>
            new TableRepository(RepositoryTestHelpers.Options(tablesPath: missingPath), RepositoryTestHelpers.Environment()));
    }

    [Fact]
    public void Constructor_MalformedJson_Throws()
    {
        using var temp = new TempDataFiles();

        Assert.Throws<JsonException>(() => CreateRepository(temp, "{ this is not valid json"));
    }

    [Fact]
    public void Constructor_JsonNull_ThrowsInvalidOperationException()
    {
        using var temp = new TempDataFiles();

        Assert.Throws<InvalidOperationException>(() => CreateRepository(temp, "null"));
    }
}
