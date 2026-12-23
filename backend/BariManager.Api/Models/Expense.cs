namespace BariManager.Api.Models;

// Money that actually went out of the fund
public class Expense
{
    public int Id { get; set; }
    public ExpenseCategory Category { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public int Month { get; set; }
    public int Year { get; set; }

    // Optional links (int? = can be empty)
    public int? StaffId { get; set; }       // filled only for salaries
    public Staff? Staff { get; set; }

    public int? UtilityBillId { get; set; } // filled only when paying a bill
    public UtilityBill? UtilityBill { get; set; }
}
