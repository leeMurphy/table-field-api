using TableFieldApi.Models;

namespace TableFieldApi.Repositories;

public interface ITableRepository
{
    Table? GetById(string id);

    IReadOnlyList<Table> Search(string name);
}
