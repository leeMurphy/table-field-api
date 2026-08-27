using TableFieldApi.Models;

namespace TableFieldApi.Repositories;

public interface IFieldRepository
{
    Field? GetById(string id);

    IReadOnlyList<Field> GetByTableId(string tableId);
}
