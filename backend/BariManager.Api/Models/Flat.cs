namespace BariManager.Api.Models;

public class Flat
{
    public int Id { get; set; }
    public string FlatNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
    public decimal MonthlyServiceCharge { get; set; }
    public bool IsActive { get; set; } = true;

    // Navigation properties: the rows in other tables that belong to this flat
    public List<Resident> Residents { get; set; } = new();
    public List<FlatDue> Dues { get; set; } = new();
}
