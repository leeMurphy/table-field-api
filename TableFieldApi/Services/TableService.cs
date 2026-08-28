using TableFieldApi.Exceptions;
using TableFieldApi.Models;
using TableFieldApi.Repositories;

namespace TableFieldApi.Services;

public class TableService : ITableService
{
    private readonly ITableRepository _tableRepository;
    private readonly IFieldRepository _fieldRepository;

    public TableService(ITableRepository tableRepository, IFieldRepository fieldRepository)
    {
        _tableRepository = tableRepository;
        _fieldRepository = fieldRepository;
    }

    public Table GetById(string id) =>
        _tableRepository.GetById(id) ?? throw new NotFoundException($"Table '{id}' not found.");

    public TableWithFields GetWithFields(string id)
    {
        var table = GetById(id);
        return new TableWithFields(table, _fieldRepository.GetByTableId(id));
    }

    public IReadOnlyList<Table> Search(string name) => _tableRepository.Search(name);
}
