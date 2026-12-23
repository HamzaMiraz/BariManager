namespace BariManager.Api.Models;

// How much ONE flat owes for ONE collection
public class FlatDue
{
    public int Id { get; set; }
    public decimal Amount { get; set; }

    public int CollectionId { get; set; }
    public Collection? Collection { get; set; }

    public int FlatId { get; set; }
    public Flat? Flat { get; set; }

    public List<Payment> Payments { get; set; } = new();
}
