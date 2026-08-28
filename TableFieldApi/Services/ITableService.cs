using TableFieldApi.Models;

namespace TableFieldApi.Services;

public interface ITableService
{
    Table GetById(string id);

    TableWithFields GetWithFields(string id);

    IReadOnlyList<Table> Search(string name);
}
