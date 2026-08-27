namespace TableFieldApi.Options;

public class DataFileOptions
{
    public const string SectionName = "DataFiles";

    public required string TablesFilePath { get; set; }
    public required string FieldsFilePath { get; set; }
}
