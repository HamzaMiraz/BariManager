namespace BariManager.Api.Models;

public class Resident
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public ResidentType Type { get; set; }
    public bool IsActive { get; set; } = true;

    // Foreign key: which flat this resident lives in
    public int FlatId { get; set; }
    public Flat? Flat { get; set; }
}
