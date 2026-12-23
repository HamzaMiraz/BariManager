using BariManager.Api.Data;
using BariManager.Api.Dtos;
using BariManager.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BariManager.Api.Controllers;

[ApiController]
[Route("api/residents")]
public class ResidentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ResidentsController(AppDbContext db)
    {
        _db = db;
    }

    // GET api/residents            → all residents
    // GET api/residents?flatId=3   → only the residents of flat 3
    [HttpGet]
    public async Task<ActionResult<List<ResidentDto>>> GetAll(int? flatId)
    {
        var query = _db.Residents.AsQueryable();

        if (flatId is not null)
            query = query.Where(r => r.FlatId == flatId);

        var residents = await query
            .OrderBy(r => r.Flat!.FlatNumber)
            .ThenBy(r => r.Name)
            // r.Flat!.FlatNumber: EF follows the link and joins the Flats table for us
            .Select(r => new ResidentDto(r.Id, r.FlatId, r.Flat!.FlatNumber, r.Name, r.Phone, r.Type, r.IsActive))
            .ToListAsync();

        return Ok(residents);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ResidentDto>> GetById(int id)
    {
        var resident = await _db.Residents
            .Where(r => r.Id == id)
            .Select(r => new ResidentDto(r.Id, r.FlatId, r.Flat!.FlatNumber, r.Name, r.Phone, r.Type, r.IsActive))
            .FirstOrDefaultAsync();

        if (resident is null)
            return NotFound();

        return Ok(resident);
    }

    [HttpPost]
    public async Task<ActionResult<ResidentDto>> Create(CreateResidentDto input)
    {
        // The flat must exist: a resident always belongs to a flat
        var flat = await _db.Flats.FindAsync(input.FlatId);
        if (flat is null)
            return BadRequest($"Flat with id {input.FlatId} does not exist.");

        var resident = new Resident
        {
            FlatId = input.FlatId, // the link: only the Id is saved
            Name = input.Name.Trim(),
            Phone = input.Phone.Trim(),
            Type = input.Type
        };

        _db.Residents.Add(resident);
        await _db.SaveChangesAsync();

        var dto = new ResidentDto(resident.Id, flat.Id, flat.FlatNumber, resident.Name, resident.Phone, resident.Type, resident.IsActive);
        return CreatedAtAction(nameof(GetById), new { id = resident.Id }, dto);
    }

    // Edit, or mark as moved out (IsActive = false)
    [HttpPut("{id}")]
    public async Task<ActionResult<ResidentDto>> Update(int id, UpdateResidentDto input)
    {
        // Include: load the linked Flat too, so we can return its FlatNumber
        var resident = await _db.Residents
            .Include(r => r.Flat)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (resident is null)
            return NotFound();

        resident.Name = input.Name.Trim();
        resident.Phone = input.Phone.Trim();
        resident.Type = input.Type;
        resident.IsActive = input.IsActive;

        await _db.SaveChangesAsync();

        return Ok(new ResidentDto(resident.Id, resident.FlatId, resident.Flat!.FlatNumber,
            resident.Name, resident.Phone, resident.Type, resident.IsActive));
    }
}
