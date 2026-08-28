using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TableFieldApi.Contracts;
using TableFieldApi.Services;

namespace TableFieldApi.Controllers;

[ApiController]
[Route("tables")]
public class TablesController : ControllerBase
{
    private readonly ITableService _tableService;

    public TablesController(ITableService tableService)
    {
        _tableService = tableService;
    }

    [HttpGet("{id}")]
    public ActionResult<TableDto> GetById(string id) => Ok(_tableService.GetById(id).ToDto());

    [HttpGet("{id}/fields")]
    public ActionResult<TableWithFieldsDto> GetWithFields(string id) => Ok(_tableService.GetWithFields(id).ToDto());

    [HttpGet("search")]
    public ActionResult<IReadOnlyList<TableDto>> Search([FromQuery, Required] string name) =>
        Ok(_tableService.Search(name).Select(t => t.ToDto()).ToList());
}
