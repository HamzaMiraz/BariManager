using BariManager.Api.Data;
using BariManager.Api.Dtos;
using BariManager.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BariManager.Api.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public PaymentsController(AppDbContext db)
    {
        _db = db;
    }

    // GET api/payments?flatId=1&collectionId=2  → payment history (filters are optional)
    [HttpGet]
    public async Task<ActionResult<List<PaymentDto>>> GetAll(int? flatId, int? collectionId)
    {
        var query = _db.Payments.AsQueryable();
        if (flatId is not null) query = query.Where(p => p.FlatDue!.FlatId == flatId);
        if (collectionId is not null) query = query.Where(p => p.FlatDue!.CollectionId == collectionId);

        var list = await query
            .OrderByDescending(p => p.PaidDate).ThenByDescending(p => p.Id)
            // Two links deep: Payment → FlatDue → Flat / Collection
            .Select(p => new PaymentDto(
                p.Id, p.FlatDueId,
                p.FlatDue!.Flat!.FlatNumber,
                p.FlatDue.Collection!.Title,
                p.Amount, p.PaidDate, p.Method, p.Note))
            .ToListAsync();

        return Ok(list);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<PaymentDto>> GetById(int id)
    {
        var payment = await LoadDto(id);
        if (payment is null)
            return NotFound();

        return Ok(payment);
    }

    // POST api/payments  → a flat pays (all or part of) a due
    [HttpPost]
    public async Task<ActionResult<PaymentDto>> Create(CreatePaymentDto input)
    {
        var due = await _db.FlatDues
            .Where(d => d.Id == input.FlatDueId)
            .Select(d => new
            {
                d.Amount,
                AlreadyPaid = d.Payments.Sum(p => p.Amount)
            })
            .FirstOrDefaultAsync();

        if (due is null)
            return BadRequest($"Due with id {input.FlatDueId} does not exist.");

        // Business rule: nobody can pay more than they owe
        var remaining = due.Amount - due.AlreadyPaid;
        if (remaining <= 0)
            return BadRequest("This due is already fully paid.");
        if (input.Amount > remaining)
            return BadRequest($"Only {remaining} is left to pay on this due.");

        var payment = new Payment
        {
            FlatDueId = input.FlatDueId,
            Amount = input.Amount,
            PaidDate = input.PaidDate,
            Method = input.Method,
            Note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim()
        };

        _db.Payments.Add(payment);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = payment.Id }, await LoadDto(payment.Id));
    }

    // Shared by GetById and Create
    private Task<PaymentDto?> LoadDto(int id) =>
        _db.Payments
            .Where(p => p.Id == id)
            .Select(p => new PaymentDto(
                p.Id, p.FlatDueId,
                p.FlatDue!.Flat!.FlatNumber,
                p.FlatDue.Collection!.Title,
                p.Amount, p.PaidDate, p.Method, p.Note))
            .FirstOrDefaultAsync();

    // No PUT / DELETE on purpose: a recorded payment is money history.
    // Corrections will come with the audit log (v2), so every change is visible to everyone.
}
