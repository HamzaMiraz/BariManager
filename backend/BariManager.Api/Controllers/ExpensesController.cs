using BariManager.Api.Data;
using BariManager.Api.Dtos;
using BariManager.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BariManager.Api.Controllers;

[ApiController]
[Route("api/expenses")]
public class ExpensesController : ControllerBase
{
    private readonly AppDbContext _db;

    public ExpensesController(AppDbContext db)
    {
        _db = db;
    }

    // GET api/expenses?year=2027&month=1&category=Repair  → where did the money go?
    [HttpGet]
    public async Task<ActionResult<List<ExpenseDto>>> GetAll(int? year, int? month, ExpenseCategory? category)
    {
        var query = _db.Expenses.AsQueryable();
        if (year is not null) query = query.Where(e => e.Year == year);
        if (month is not null) query = query.Where(e => e.Month == month);
        if (category is not null) query = query.Where(e => e.Category == category);

        var list = await query
            .OrderByDescending(e => e.Date).ThenByDescending(e => e.Id)
            .Select(e => new ExpenseDto(
                e.Id, e.Category, e.Description, e.Amount, e.Date, e.Month, e.Year,
                e.StaffId, e.Staff != null ? e.Staff.Name : null, e.UtilityBillId))
            .ToListAsync();

        return Ok(list);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ExpenseDto>> GetById(int id)
    {
        var expense = await LoadDto(id);
        if (expense is null) return NotFound();
        return Ok(expense);
    }

    // Salary, repair, cleaning, other.  (Utility bills are paid with POST api/utility-bills/{id}/pay)
    [HttpPost]
    public async Task<ActionResult<ExpenseDto>> Create(CreateExpenseDto input)
    {
        if (input.Category == ExpenseCategory.Utility)
            return BadRequest("Pay utility bills with POST api/utility-bills/{id}/pay.");

        if (input.Category == ExpenseCategory.Salary)
        {
            if (input.StaffId is null)
                return BadRequest("StaffId is required for a salary.");

            var staffExists = await _db.Staff.AnyAsync(s => s.Id == input.StaffId);
            if (!staffExists)
                return BadRequest($"Staff with id {input.StaffId} does not exist.");

            // One salary per staff member per month
            var alreadyPaid = await _db.Expenses.AnyAsync(e =>
                e.Category == ExpenseCategory.Salary && e.StaffId == input.StaffId &&
                e.Month == input.Month && e.Year == input.Year);
            if (alreadyPaid)
                return Conflict($"Salary for {input.Month}/{input.Year} is already paid to this staff member.");
        }
        else if (input.StaffId is not null)
        {
            return BadRequest("StaffId is only used for salaries.");
        }

        var expense = new Expense
        {
            Category = input.Category,
            Description = input.Description.Trim(),
            Amount = input.Amount,
            Date = input.Date,
            Month = input.Month,
            Year = input.Year,
            StaffId = input.StaffId
        };
        _db.Expenses.Add(expense);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = expense.Id }, await LoadDto(expense.Id));
    }

    // No PUT / DELETE on purpose: money history (corrections come with the audit log in v2)

    private Task<ExpenseDto?> LoadDto(int id) =>
        _db.Expenses
            .Where(e => e.Id == id)
            .Select(e => new ExpenseDto(
                e.Id, e.Category, e.Description, e.Amount, e.Date, e.Month, e.Year,
                e.StaffId, e.Staff != null ? e.Staff.Name : null, e.UtilityBillId))
            .FirstOrDefaultAsync();
}
