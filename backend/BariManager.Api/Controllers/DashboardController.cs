using BariManager.Api.Data;
using BariManager.Api.Dtos;
using BariManager.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BariManager.Api.Controllers;

// Read-only reports: nothing here changes data. Everything is calculated from the other tables.
[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;

    public DashboardController(AppDbContext db)
    {
        _db = db;
    }

    // GET api/dashboard/balance  → how much money the fund has right now
    [HttpGet("balance")]
    public async Task<ActionResult<FundBalanceDto>> GetBalance()
    {
        var opening = await _db.OpeningBalances.Select(o => o.Amount).FirstOrDefaultAsync(); // 0 if not set
        var totalIn = await _db.Payments.SumAsync(p => p.Amount);
        var totalOut = await _db.Expenses.SumAsync(e => e.Amount);

        return Ok(new FundBalanceDto(opening, totalIn, totalOut, opening + totalIn - totalOut));
    }

    // GET api/dashboard/monthly?year=2027&month=1  → the full picture of one month
    [HttpGet("monthly")]
    public async Task<ActionResult<MonthlyReportDto>> GetMonthly(int year, int month)
    {
        if (month < 1 || month > 12)
            return BadRequest("Month must be 1-12.");

        // Date range of the month: from the 1st, up to (not including) the 1st of next month
        var from = new DateOnly(year, month, 1);
        var to = from.AddMonths(1);

        // 1. Money in and out during this month (by the date the money moved)
        var received = await _db.Payments
            .Where(p => p.PaidDate >= from && p.PaidDate < to)
            .SumAsync(p => p.Amount);

        var spent = await _db.Expenses
            .Where(e => e.Date >= from && e.Date < to)
            .SumAsync(e => e.Amount);

        // 2. Where the money went: GROUP BY category → one total per category
        var byCategory = await _db.Expenses
            .Where(e => e.Date >= from && e.Date < to)
            .GroupBy(e => e.Category)
            .Select(g => new { Category = g.Key, Total = g.Sum(e => e.Amount) })
            .OrderByDescending(c => c.Total) // sort while it is still SQL-friendly (anonymous type)
            .Select(c => new CategoryTotalDto(c.Category, c.Total))
            .ToListAsync();

        // 3. Who hasn't paid this month's collections (monthly charge + any special)
        var unpaidDues = await _db.FlatDues
            .Where(d => d.Collection!.Year == year && d.Collection.Month == month)
            .Select(d => new
            {
                d.Id,
                d.Flat!.FlatNumber,
                d.Collection!.Title,
                d.Amount,
                Paid = d.Payments.Sum(p => p.Amount)
            })
            .Where(x => x.Paid < x.Amount)
            .OrderBy(x => x.FlatNumber)
            .Select(x => new UnpaidDueDto(x.Id, x.FlatNumber, x.Title, x.Amount, x.Paid, x.Amount - x.Paid))
            .ToListAsync();

        // 4. Bills of this month that are not paid yet
        var unpaidBills = await _db.UtilityBills
            .Where(b => b.Year == year && b.Month == month && b.Expense == null)
            .Select(b => new UnpaidBillDto(b.Id, b.Type, b.Amount, b.DueDate))
            .ToListAsync();

        // 5. Salary status of every active staff member for this month
        var salaries = await _db.Staff
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new SalaryStatusDto(
                s.Id, s.Name, s.Role, s.MonthlySalary,
                s.SalaryPayments.Any(e => e.Category == ExpenseCategory.Salary && e.Year == year && e.Month == month)))
            .ToListAsync();

        // Many small queries → one answer for React
        return Ok(new MonthlyReportDto(year, month, received, spent, byCategory, unpaidDues, unpaidBills, salaries));
    }

    // GET api/dashboard/flat-balances?onlyOwing=true  → how much each flat owes in total (all months)
    [HttpGet("flat-balances")]
    public async Task<ActionResult<List<FlatBalanceDto>>> GetFlatBalances(bool onlyOwing = false)
    {
        var rows = await _db.Flats
            .OrderBy(f => f.FlatNumber)
            .Select(f => new
            {
                f.Id,
                f.FlatNumber,
                TotalDue = f.Dues.Sum(d => d.Amount),
                TotalPaid = f.Dues.SelectMany(d => d.Payments).Sum(p => p.Amount)
            })
            .ToListAsync();

        var result = rows
            .Select(r => new FlatBalanceDto(r.Id, r.FlatNumber, r.TotalDue, r.TotalPaid, r.TotalDue - r.TotalPaid))
            .Where(r => !onlyOwing || r.Outstanding > 0)
            .ToList();

        return Ok(result);
    }
}
