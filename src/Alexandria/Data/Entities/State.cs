namespace Alexandria.Data.Entities;

public class State
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public long CountryId { get; set; }
    public Country Country { get; set; } = null!;
}
