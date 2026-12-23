using BariManager.Api.Data;
using BariManager.Api.Dtos;
using BariManager.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BariManager.Api.Controllers;

[ApiController]
[Route("api/utility-bills")]
public class UtilityBillsController : ControllerBase
{
    private readonly AppDbContext _db;

    public UtilityBillsController(AppDbContext db)
    {
        _db = db;
    }

    // GET api/utility-bills?year=2027&month=1&unpaidOnly=true
    [HttpGet]
    public async Task<ActionResult<List<UtilityBillDto>>> GetAll(int? year, int? month, bool unpaidOnly = false)
    {
        var query = _db.UtilityBills.AsQueryable();
        if (year is not null) query = query.Where(b => b.Year == year);
        if (month is not null) query = query.Where(b => b.Month == month);
        if (unpaidOnly) query = query.Where(b => b.Expense == null);

        var list = await query
            .OrderByDescending(b => b.Year).ThenByDescending(b => b.Month).ThenBy(b => b.Type)
            .Select(b => new UtilityBillDto(
                b.Id, b.Type, b.Month, b.Year, b.Amount, b.DueDate,
                b.Expense != null,                        // paid = an expense points to this bill
                b.Expense != null ? b.Expense.Id : null,
                b.Expense != null ? b.Expense.Date : null))
            .ToListAsync();

        return Ok(list);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<UtilityBillDto>> GetById(int id)
    {
        var bill = await LoadDto(id);
        if (bill is null) return NotFound();
        return Ok(bill);
    }

    // A bill arrived → record it (not paid yet)
    [HttpPost]
    public async Task<ActionResult<UtilityBillDto>> Create(CreateUtilityBillDto input)
    {
        var exists = await _db.UtilityBills.AnyAsync(b =>
            b.Type == input.Type && b.Month == input.Month && b.Year == input.Year);
        if (exists)
            return Conflict($"The {input.Type} bill for {input.Month}/{input.Year} already exists.");

        var bill = new UtilityBill
        {
            Type = input.Type,
            Month = input.Month,
            Year = input.Year,
            Amount = input.Amount,
            DueDate = input.DueDate
        };
        _db.UtilityBills.Add(bill);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = bill.Id }, await LoadDto(bill.Id));
    }

    // POST api/utility-bills/5/pay  → the manager paid the bill: create the linked Expense
    [HttpPost("{id}/pay")]
    public async Task<ActionResult<UtilityBillDto>> Pay(int id, PayUtilityBillDto input)
    {
        var bill = await _db.UtilityBills
            .Include(b => b.Expense)
            .FirstOrDefaultAsync(b => b.Id == id);
        if (bill is null) return NotFound();
        if (bill.Expense is not null) return Conflict("This bill is already paid.");

        _db.Expenses.Add(new Expense
        {
            Category = ExpenseCategory.Utility,
            Description = $"{bill.Type} bill {bill.Month}/{bill.Year}",
            Amount = bill.Amount,
            Date = input.PaidDate,
            Month = bill.Month,
            Year = bill.Year,
            UtilityBillId = bill.Id
        });
        await _db.SaveChangesAsync();

        return Ok(await LoadDto(id));
    }

    // Only an unpaid bill can be deleted (to fix mistakes)
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var bill = await _db.UtilityBills
            .Include(b => b.Expense)
            .FirstOrDefaultAsync(b => b.Id == id);
        if (bill is null) return NotFound();
        if (bill.Expense is not null) return Conflict("A paid bill cannot be deleted.");

        _db.UtilityBills.Remove(bill);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private Task<UtilityBillDto?> LoadDto(int id) =>
        _db.UtilityBills
            .Where(b => b.Id == id)
            .Select(b => new UtilityBillDto(
                b.Id, b.Type, b.Month, b.Year, b.Amount, b.DueDate,
                b.Expense != null,
                b.Expense != null ? b.Expense.Id : null,
                b.Expense != null ? b.Expense.Date : null))
            .FirstOrDefaultAsync();
}
