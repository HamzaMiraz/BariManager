namespace BariManager.Api.Models;

public class Staff
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty; // e.g. "Darwan", "Cleaner"
    public string Phone { get; set; } = string.Empty;
    public decimal MonthlySalary { get; set; }
    public bool IsActive { get; set; } = true;

    public List<Expense> SalaryPayments { get; set; } = new();
}
