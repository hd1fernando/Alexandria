using System.ComponentModel.DataAnnotations;

namespace Alexandria.Models;

public class CreateAuthorRequest
{
    [Required(ErrorMessage = "Name is required")]
    public string? Name { get; set; }

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Email must be in a valid format")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Description is required")]
    [MaxLength(400, ErrorMessage = "Description must not exceed 400 characters")]
    public string? Description { get; set; }
}
