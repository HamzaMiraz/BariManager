namespace BariManager.Api.Models;

public class Payment
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public DateOnly PaidDate { get; set; }
    public PaymentMethod Method { get; set; }
    public string? Note { get; set; }

    public int FlatDueId { get; set; }
    public FlatDue? FlatDue { get; set; }
}
