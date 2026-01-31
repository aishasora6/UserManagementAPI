using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
namespace UserManagementAPI;
public record UserCreateDto
{
    [Required]
    public string? FirstName { get; init; }
    [Required]
    public string? LastName { get; init; }
    [Required]
    public string? Email { get; init; }
    public string? Role { get; init; }
}