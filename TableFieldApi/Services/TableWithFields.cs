using TableFieldApi.Models;

namespace TableFieldApi.Services;

public record TableWithFields(Table Table, IReadOnlyList<Field> Fields);
