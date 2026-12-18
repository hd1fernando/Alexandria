using System.ComponentModel.DataAnnotations;

namespace Alexandria.Models;

public class CreateCategoryRequest
{
    [Required(ErrorMessage = "Name is required")]
    public string? Name { get; set; }
}
