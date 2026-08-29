using Microsoft.AspNetCore.Mvc;
using TableFieldApi.Contracts;
using TableFieldApi.Services;

namespace TableFieldApi.Controllers;

/// <summary>Provides CRUD operations for fields.</summary>
[ApiController]
[Route("fields")]
public class FieldsController : ControllerBase
{
    private readonly IFieldService _fieldService;

    public FieldsController(IFieldService fieldService)
    {
        _fieldService = fieldService;
    }

    /// <summary>Gets a single field by its id.</summary>
    /// <param name="id">The field id.</param>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(FieldDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<FieldDto> GetById(string id) => Ok(_fieldService.GetById(id).ToDto());

    /// <summary>Creates a new field on an existing table.</summary>
    /// <param name="request">The field name and the id of the table it belongs to.</param>
    [HttpPost]
    [ProducesResponseType(typeof(FieldDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<FieldDto> Create(CreateFieldRequest request)
    {
        var dto = _fieldService.Create(request.Name, request.TableId).ToDto();
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    /// <summary>Replaces an existing field's name. The field's table cannot be changed.</summary>
    /// <param name="id">The field id.</param>
    /// <param name="request">The field's new name.</param>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public IActionResult Update(string id, UpdateFieldRequest request)
    {
        _fieldService.Update(id, request.Name);
        return NoContent();
    }

    /// <summary>Deletes a field.</summary>
    /// <param name="id">The field id.</param>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public IActionResult Delete(string id)
    {
        _fieldService.Delete(id);
        return NoContent();
    }
}
