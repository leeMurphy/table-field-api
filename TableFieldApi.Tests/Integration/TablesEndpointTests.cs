using System.Net;
using System.Net.Http.Json;
using TableFieldApi.Contracts;

namespace TableFieldApi.Tests.Integration;

public class TablesEndpointTests
{
    [Fact]
    public async Task GetById_ExistingTable_ReturnsTable()
    {
        using var factory = new TableFieldApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/tables/{TableFieldApiFactory.TableId}");

        response.EnsureSuccessStatusCode();
        var table = await response.Content.ReadFromJsonAsync<TableDto>();
        Assert.Equal("Alpha", table!.Name);
    }

    [Fact]
    public async Task GetById_UnknownTable_ReturnsNotFound()
    {
        using var factory = new TableFieldApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/tables/nope");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetWithFields_ExistingTable_ReturnsTableAndItsFields()
    {
        using var factory = new TableFieldApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/tables/{TableFieldApiFactory.TableId}/fields");

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<TableWithFieldsDto>();
        Assert.Equal("Alpha", result!.Name);
        Assert.Equal(2, result.Fields.Count);
    }

    [Fact]
    public async Task Search_MatchingName_ReturnsMatchingTables()
    {
        using var factory = new TableFieldApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/tables/search?name=alp");

        response.EnsureSuccessStatusCode();
        var results = await response.Content.ReadFromJsonAsync<List<TableDto>>();
        var table = Assert.Single(results!);
        Assert.Equal("Alpha", table.Name);
    }

    [Fact]
    public async Task Search_MissingNameQuery_ReturnsBadRequest()
    {
        using var factory = new TableFieldApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/tables/search");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
