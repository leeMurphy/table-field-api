using TableFieldApi.Models;

namespace TableFieldApi.Services;

public interface IFieldService
{
    Field GetById(string id);

    Field Create(string name, string tableId);

    Field Update(string id, string name);

    void Delete(string id);
}
