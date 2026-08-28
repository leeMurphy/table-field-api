using System.ComponentModel.DataAnnotations;

namespace TableFieldApi.Contracts;

public class UpdateFieldRequest
{
    [Required]
    [MaxLength(200)]
    public required string Name { get; init; }
}
