using BariManager.Api.Data;
using BariManager.Api.Dtos;
using BariManager.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BariManager.Api.Controllers;

[ApiController]
[Route("api/staff")]
public class StaffController : ControllerBase
{
    private readonly AppDbContext _db;

    public StaffController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<StaffDto>>> GetAll()
    {
        var list = await _db.Staff
            .OrderBy(s => s.Name)
            .Select(s => new StaffDto(s.Id, s.Name, s.Role, s.Phone, s.MonthlySalary, s.IsActive))
            .ToListAsync();
        return Ok(list);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<StaffDto>> GetById(int id)
    {
        var s = await _db.Staff.FindAsync(id);
        if (s is null) return NotFound();
        return Ok(ToDto(s));
    }

    [HttpPost]
    public async Task<ActionResult<StaffDto>> Create(CreateStaffDto input)
    {
        var staff = new Staff
        {
            Name = input.Name.Trim(),
            Role = input.Role.Trim(),
            Phone = input.Phone.Trim(),
            MonthlySalary = input.MonthlySalary
        };
        _db.Staff.Add(staff);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = staff.Id }, ToDto(staff));
    }

    // Edit, or mark as left the job (IsActive = false)
    [HttpPut("{id}")]
    public async Task<ActionResult<StaffDto>> Update(int id, UpdateStaffDto input)
    {
        var staff = await _db.Staff.FindAsync(id);
        if (staff is null) return NotFound();

        staff.Name = input.Name.Trim();
        staff.Role = input.Role.Trim();
        staff.Phone = input.Phone.Trim();
        staff.MonthlySalary = input.MonthlySalary;
        staff.IsActive = input.IsActive;

        await _db.SaveChangesAsync();
        return Ok(ToDto(staff));
    }

    private static StaffDto ToDto(Staff s) =>
        new(s.Id, s.Name, s.Role, s.Phone, s.MonthlySalary, s.IsActive);
}
