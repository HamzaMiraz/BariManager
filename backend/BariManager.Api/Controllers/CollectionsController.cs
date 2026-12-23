using BariManager.Api.Data;
using BariManager.Api.Dtos;
using BariManager.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BariManager.Api.Controllers;

[ApiController]
[Route("api/collections")]
public class CollectionsController : ControllerBase
{
    private readonly AppDbContext _db;

    public CollectionsController(AppDbContext db)
    {
        _db = db;
    }

    // GET api/collections?year=2027&month=1  → list, with totals
    [HttpGet]
    public async Task<ActionResult<List<CollectionSummaryDto>>> GetAll(int? year, int? month)
    {
        var query = _db.Collections.AsQueryable();
        if (year is not null) query = query.Where(c => c.Year == year);
        if (month is not null) query = query.Where(c => c.Month == month);

        var list = await query
            .OrderByDescending(c => c.Year).ThenByDescending(c => c.Month).ThenBy(c => c.Id)
            .Select(c => new CollectionSummaryDto(
                c.Id, c.Title, c.Type, c.Month, c.Year, c.DueDate,
                c.Dues.Count(),
                c.Dues.Sum(d => d.Amount),
                c.Dues.SelectMany(d => d.Payments).Sum(p => p.Amount)))
            .ToListAsync();

        return Ok(list);
    }

    // GET api/collections/5  → one collection + who paid, who didn't
    [HttpGet("{id}")]
    public async Task<ActionResult<CollectionDetailDto>> GetById(int id)
    {
        var detail = await LoadDetail(id);
        if (detail is null)
            return NotFound();

        return Ok(detail);
    }

    // Shared by GetById and Create
    private async Task<CollectionDetailDto?> LoadDetail(int id)
    {
        var collection = await _db.Collections.FindAsync(id);
        if (collection is null)
            return null;

        // Step 1: let the database add up the payments of every due
        var rows = await _db.FlatDues
            .Where(d => d.CollectionId == id)
            .OrderBy(d => d.Flat!.FlatNumber)
            .Select(d => new
            {
                d.Id,
                d.FlatId,
                d.Flat!.FlatNumber,
                d.Amount,
                Paid = d.Payments.Sum(p => p.Amount)
            })
            .ToListAsync();

        // Step 2: in C#, work out what is left and the status
        var dues = rows
            .Select(r => new FlatDueDto(
                r.Id, r.FlatId, r.FlatNumber, r.Amount, r.Paid,
                Remaining: r.Amount - r.Paid,
                Status: r.Paid >= r.Amount ? "Paid" : r.Paid > 0 ? "Partial" : "Unpaid"))
            .ToList();

        return new CollectionDetailDto(
            collection.Id, collection.Title, collection.Type, collection.Month, collection.Year,
            collection.TotalAmount, collection.DueDate, dues);
    }

    // POST api/collections  → create the collection AND one due for every active flat
    [HttpPost]
    public async Task<ActionResult<CollectionDetailDto>> Create(CreateCollectionDto input)
    {
        var flats = await _db.Flats.Where(f => f.IsActive).ToListAsync();
        if (flats.Count == 0)
            return BadRequest("There are no active flats.");

        // Business rules
        if (input.Type == CollectionType.Monthly)
        {
            var exists = await _db.Collections.AnyAsync(c =>
                c.Type == CollectionType.Monthly && c.Month == input.Month && c.Year == input.Year);
            if (exists)
                return Conflict($"The monthly charge for {input.Month}/{input.Year} already exists.");
        }
        else if (input.TotalAmount is null)
        {
            return BadRequest("TotalAmount is required for a Special collection.");
        }

        var collection = new Collection
        {
            Title = input.Title.Trim(),
            Type = input.Type,
            Month = input.Month,
            Year = input.Year,
            TotalAmount = input.Type == CollectionType.Special ? input.TotalAmount : null,
            DueDate = input.DueDate
        };

        // Each flat's share
        //   Monthly: the flat's own MonthlyServiceCharge
        //   Special: total ÷ number of flats (rounded to 2 decimals)
        decimal? equalShare = input.Type == CollectionType.Special
            ? Math.Round(input.TotalAmount!.Value / flats.Count, 2, MidpointRounding.AwayFromZero)
            : null;

        foreach (var flat in flats)
        {
            collection.Dues.Add(new FlatDue
            {
                FlatId = flat.Id,
                Amount = equalShare ?? flat.MonthlyServiceCharge
            });
        }

        _db.Collections.Add(collection);

        // ONE SaveChanges = one transaction: the collection and ALL its dues are saved together,
        // or nothing is saved if anything fails
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = collection.Id }, await LoadDetail(collection.Id));
    }

    // DELETE api/collections/5  → only allowed if nobody has paid yet (to fix mistakes)
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var collection = await _db.Collections
            .Include(c => c.Dues)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (collection is null)
            return NotFound();

        var hasPayments = await _db.Payments.AnyAsync(p => p.FlatDue!.CollectionId == id);
        if (hasPayments)
            return Conflict("This collection already has payments, so it cannot be deleted.");

        _db.FlatDues.RemoveRange(collection.Dues); // dues first (Restrict delete)
        _db.Collections.Remove(collection);
        await _db.SaveChangesAsync();

        return NoContent(); // 204
    }
}
