using TableFieldApi.Models;
using TableFieldApi.Services;

namespace TableFieldApi.Contracts;

public static class MappingExtensions
{
    public static TableDto ToDto(this Table table) => new(table.Id, table.Name, table.IsBasedOnCard);

    public static FieldDto ToDto(this Field field) => new(field.Id, field.Name, field.TableId);

    public static TableWithFieldsDto ToDto(this TableWithFields tableWithFields) =>
        new(
            tableWithFields.Table.Id,
            tableWithFields.Table.Name,
            tableWithFields.Table.IsBasedOnCard,
            [.. tableWithFields.Fields.Select(f => f.ToDto())]);
}
