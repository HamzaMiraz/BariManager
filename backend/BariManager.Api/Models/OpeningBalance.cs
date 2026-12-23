namespace BariManager.Api.Models;

// The money the fund already had on the day the system started
public class OpeningBalance
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public DateOnly AsOfDate { get; set; }
}
