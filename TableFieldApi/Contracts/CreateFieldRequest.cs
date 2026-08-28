using System.ComponentModel.DataAnnotations;

namespace TableFieldApi.Contracts;

public class CreateFieldRequest
{
    [Required]
    [MaxLength(200)]
    public required string Name { get; init; }

    [Required]
    public required string TableId { get; init; }
}
