namespace BariManager.Api.Models;

// Something every flat must pay: a monthly service charge or a special collection (e.g. lift repair)
public class Collection
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public CollectionType Type { get; set; }
    public int Month { get; set; }
    public int Year { get; set; }
    public decimal? TotalAmount { get; set; } // only for Special collections
    public DateOnly DueDate { get; set; }

    public List<FlatDue> Dues { get; set; } = new();
}
