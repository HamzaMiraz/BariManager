using BariManager.Api.Data;
using BariManager.Api.Dtos;
using BariManager.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BariManager.Api.Controllers;

[ApiController]
[Route("api/flats")]
public class FlatsController : ControllerBase
{
    private readonly AppDbContext _db;

    // ASP.NET gives us an AppDbContext automatically (dependency injection),
    // because we registered it in Program.cs with AddDbContext
    public FlatsController(AppDbContext db)
    {
        _db = db;
    }

    // GET api/flats  → list all flats
    [HttpGet]
    public async Task<ActionResult<List<FlatDto>>> GetAll()
    {
        var flats = await _db.Flats
            .OrderBy(f => f.Floor)
            .ThenBy(f => f.FlatNumber)
            .Select(f => new FlatDto(f.Id, f.FlatNumber, f.Floor, f.MonthlyServiceCharge, f.IsActive))
            .ToListAsync();

        return Ok(flats); // 200 OK + JSON
    }

    // GET api/flats/5  → one flat
    [HttpGet("{id}")]
    public async Task<ActionResult<FlatDto>> GetById(int id)
    {
        var flat = await _db.Flats.FindAsync(id);
        if (flat is null)
            return NotFound(); // 404

        return Ok(ToDto(flat));
    }

    // POST api/flats  → add a new flat
    [HttpPost]
    public async Task<ActionResult<FlatDto>> Create(CreateFlatDto input)
    {
        var number = input.FlatNumber.Trim().ToUpper();

        if (await _db.Flats.AnyAsync(f => f.FlatNumber == number))
            return Conflict($"Flat {number} already exists."); // 409

        var flat = new Flat
        {
            FlatNumber = number,
            Floor = input.Floor,
            MonthlyServiceCharge = input.MonthlyServiceCharge
        };

        _db.Flats.Add(flat);          // 1. tell EF: "this is new"
        await _db.SaveChangesAsync(); // 2. EF runs INSERT, and flat.Id gets its new value

        // 201 Created + where to find it (api/flats/{id}) + the new flat
        return CreatedAtAction(nameof(GetById), new { id = flat.Id }, ToDto(flat));
    }

    // PUT api/flats/5  → edit a flat (also used to deactivate: IsActive = false)
    [HttpPut("{id}")]
    public async Task<ActionResult<FlatDto>> Update(int id, UpdateFlatDto input)
    {
        var flat = await _db.Flats.FindAsync(id);
        if (flat is null)
            return NotFound();

        var number = input.FlatNumber.Trim().ToUpper();

        if (await _db.Flats.AnyAsync(f => f.FlatNumber == number && f.Id != id))
            return Conflict($"Flat {number} already exists.");

        flat.FlatNumber = number;
        flat.Floor = input.Floor;
        flat.MonthlyServiceCharge = input.MonthlyServiceCharge;
        flat.IsActive = input.IsActive;

        await _db.SaveChangesAsync(); // EF sees what changed and runs UPDATE

        return Ok(ToDto(flat));
    }

    // No DELETE on purpose: a flat has money history. Set IsActive = false instead.

    private static FlatDto ToDto(Flat f) =>
        new(f.Id, f.FlatNumber, f.Floor, f.MonthlyServiceCharge, f.IsActive);
}
