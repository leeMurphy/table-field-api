namespace TableFieldApi.Contracts;

public record TableWithFieldsDto(string Id, string Name, bool IsBasedOnCard, IReadOnlyList<FieldDto> Fields);
