using System.ComponentModel.DataAnnotations;

namespace Alexandria.Models;

public class CreateCountryRequest
{
    [Required(ErrorMessage = "Name is required")]
    public string? Name { get; set; }
}
