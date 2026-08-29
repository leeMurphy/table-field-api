using System.Net;
using System.Net.Http.Json;
using TableFieldApi.Contracts;

namespace TableFieldApi.Tests.Integration;

public class FieldsEndpointTests
{
    [Fact]
    public async Task GetById_ExistingField_ReturnsField()
    {
        using var factory = new TableFieldApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/fields/{TableFieldApiFactory.ExistingFieldId}");

        response.EnsureSuccessStatusCode();
        var field = await response.Content.ReadFromJsonAsync<FieldDto>();
        Assert.Equal("Field One", field!.Name);
    }

    [Fact]
    public async Task GetById_UnknownField_ReturnsNotFound()
    {
        using var factory = new TableFieldApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/fields/nope");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_KnownTableId_ReturnsCreatedWithLocationHeader()
    {
        using var factory = new TableFieldApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/fields", new { name = "New Field", tableId = TableFieldApiFactory.TableId });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var created = await response.Content.ReadFromJsonAsync<FieldDto>();
        Assert.Equal("New Field", created!.Name);
        Assert.Equal(TableFieldApiFactory.TableId, created.TableId);
    }

    [Fact]
    public async Task Create_UnknownTableId_ReturnsBadRequest()
    {
        using var factory = new TableFieldApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/fields", new { name = "New Field", tableId = "nope" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_ExistingField_ReturnsNoContentAndPersistsTheChange()
    {
        using var factory = new TableFieldApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PutAsJsonAsync($"/fields/{TableFieldApiFactory.ExistingFieldId}", new { name = "Renamed" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var getResponse = await client.GetAsync($"/fields/{TableFieldApiFactory.ExistingFieldId}");
        var updated = await getResponse.Content.ReadFromJsonAsync<FieldDto>();
        Assert.Equal("Renamed", updated!.Name);
    }

    [Fact]
    public async Task Update_UnknownField_ReturnsNotFound()
    {
        using var factory = new TableFieldApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PutAsJsonAsync("/fields/nope", new { name = "X" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_ExistingField_ReturnsNoContentAndRemovesIt()
    {
        using var factory = new TableFieldApiFactory();
        using var client = factory.CreateClient();

        var response = await client.DeleteAsync($"/fields/{TableFieldApiFactory.ExistingFieldId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var getResponse = await client.GetAsync($"/fields/{TableFieldApiFactory.ExistingFieldId}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_UnknownField_ReturnsNotFound()
    {
        using var factory = new TableFieldApiFactory();
        using var client = factory.CreateClient();

        var response = await client.DeleteAsync("/fields/nope");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
