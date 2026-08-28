using Microsoft.AspNetCore.Mvc;
using TableFieldApi.Contracts;
using TableFieldApi.Services;

namespace TableFieldApi.Controllers;

[ApiController]
[Route("fields")]
public class FieldsController : ControllerBase
{
    private readonly IFieldService _fieldService;

    public FieldsController(IFieldService fieldService)
    {
        _fieldService = fieldService;
    }

    [HttpGet("{id}")]
    public ActionResult<FieldDto> GetById(string id) => Ok(_fieldService.GetById(id).ToDto());

    [HttpPost]
    public ActionResult<FieldDto> Create(CreateFieldRequest request)
    {
        var dto = _fieldService.Create(request.Name, request.TableId).ToDto();
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    [HttpPut("{id}")]
    public IActionResult Update(string id, UpdateFieldRequest request)
    {
        _fieldService.Update(id, request.Name);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public IActionResult Delete(string id)
    {
        _fieldService.Delete(id);
        return NoContent();
    }
}
