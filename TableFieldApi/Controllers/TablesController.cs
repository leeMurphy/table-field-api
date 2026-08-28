using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TableFieldApi.Contracts;
using TableFieldApi.Services;

namespace TableFieldApi.Controllers;

/// <summary>
/// Provides read access to tables, including searching by name and resolving a table's fields.
/// Tables are read-only through this API.
/// </summary>
[ApiController]
[Route("tables")]
public class TablesController : ControllerBase
{
    private readonly ITableService _tableService;

    public TablesController(ITableService tableService)
    {
        _tableService = tableService;
    }

    /// <summary>Gets a single table by its id.</summary>
    /// <param name="id">The table id.</param>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(TableDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<TableDto> GetById(string id) => Ok(_tableService.GetById(id).ToDto());

    /// <summary>Gets a table along with all fields that reference it.</summary>
    /// <param name="id">The table id.</param>
    [HttpGet("{id}/fields")]
    [ProducesResponseType(typeof(TableWithFieldsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<TableWithFieldsDto> GetWithFields(string id) => Ok(_tableService.GetWithFields(id).ToDto());

    /// <summary>Searches tables by name (case-insensitive, partial match).</summary>
    /// <param name="name">The search text. Required.</param>
    [HttpGet("search")]
    [ProducesResponseType(typeof(IReadOnlyList<TableDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<IReadOnlyList<TableDto>> Search([FromQuery, Required] string name) =>
        Ok(_tableService.Search(name).Select(t => t.ToDto()).ToList());
}
