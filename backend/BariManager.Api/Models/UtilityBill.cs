namespace BariManager.Api.Models;

// A bill that arrived. It is paid when an Expense points to it.
public class UtilityBill
{
    public int Id { get; set; }
    public UtilityType Type { get; set; }
    public int Month { get; set; }
    public int Year { get; set; }
    public decimal Amount { get; set; }
    public DateOnly DueDate { get; set; }

    public Expense? Expense { get; set; } // null = not paid yet
}
