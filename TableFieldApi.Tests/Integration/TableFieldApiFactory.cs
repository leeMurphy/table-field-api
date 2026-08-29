using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using TableFieldApi.Tests.TestSupport;

namespace TableFieldApi.Tests.Integration;

/// <summary>
/// Spins up the full app against a private temp copy of the data files, so integration tests
/// never touch the real tracked data and each test instance starts from known, fixed content.
/// </summary>
public sealed class TableFieldApiFactory : WebApplicationFactory<Program>
{
    public const string TableId = "1";
    public const string TableWithNoFieldsId = "2";
    public const string ExistingFieldId = "f1";

    private const string TablesJson = """
        [
            { "id": "1", "name": "Alpha", "isBasedOnCard": false },
            { "id": "2", "name": "Beta", "isBasedOnCard": true }
        ]
        """;

    private const string FieldsJson = """
        [
            { "id": "f1", "name": "Field One", "tableId": "1" },
            { "id": "f2", "name": "Field Two", "tableId": "1" }
        ]
        """;

    private readonly TempDataFiles _dataFiles = new();

    public TableFieldApiFactory()
    {
        _dataFiles.WriteFile("tables.json", TablesJson);
        _dataFiles.WriteFile("fields.json", FieldsJson);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
        {
            // Absolute paths here, so Repository's Path.Combine(ContentRootPath, ...) resolves them
            // as-is regardless of what content root the test host picks.
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DataFiles:TablesFilePath"] = _dataFiles.PathFor("tables.json"),
                ["DataFiles:FieldsFilePath"] = _dataFiles.PathFor("fields.json"),
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _dataFiles.Dispose();
        }
    }
}
