namespace WeatherCoreApi.Models.Entities;

public class roles
{
    public byte role_id { get; set; }
    public string role_name { get; set; } = null!;

    public ICollection<users> users { get; set; } = new List<users>();
}
