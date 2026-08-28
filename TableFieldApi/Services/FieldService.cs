using TableFieldApi.Exceptions;
using TableFieldApi.Models;
using TableFieldApi.Repositories;

namespace TableFieldApi.Services;

public class FieldService : IFieldService
{
    private readonly IFieldRepository _fieldRepository;
    private readonly ITableRepository _tableRepository;

    public FieldService(IFieldRepository fieldRepository, ITableRepository tableRepository)
    {
        _fieldRepository = fieldRepository;
        _tableRepository = tableRepository;
    }

    public Field GetById(string id) =>
        _fieldRepository.GetById(id) ?? throw new NotFoundException($"Field '{id}' not found.");

    public Field Create(string name, string tableId)
    {
        if (_tableRepository.GetById(tableId) is null)
        {
            throw new BadRequestException($"Table '{tableId}' does not exist.");
        }

        var field = new Field(Guid.NewGuid().ToString(), name, tableId);
        _fieldRepository.Add(field);
        return field;
    }

    public Field Update(string id, string name)
    {
        var existing = GetById(id);
        var updated = existing with { Name = name };

        if (!_fieldRepository.Update(updated))
        {
            throw new NotFoundException($"Field '{id}' not found.");
        }

        return updated;
    }

    public void Delete(string id)
    {
        if (!_fieldRepository.Delete(id))
        {
            throw new NotFoundException($"Field '{id}' not found.");
        }
    }
}
