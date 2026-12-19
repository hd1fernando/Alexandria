using System.ComponentModel.DataAnnotations;

namespace Alexandria.Models;

public class CreateStateRequest
{
    [Required(ErrorMessage = "Name is required")]
    public string? Name { get; set; }

    [Required(ErrorMessage = "Country is required")]
    public long? CountryId { get; set; }
}
