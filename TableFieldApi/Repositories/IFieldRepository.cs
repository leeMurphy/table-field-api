using TableFieldApi.Models;

namespace TableFieldApi.Repositories;

public interface IFieldRepository
{
    Field? GetById(string id);

    IReadOnlyList<Field> GetByTableId(string tableId);

    void Add(Field field);

    bool Update(Field field);

    bool Delete(string id);
}
