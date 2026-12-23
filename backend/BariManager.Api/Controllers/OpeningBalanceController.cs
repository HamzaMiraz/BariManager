using BariManager.Api.Data;
using BariManager.Api.Dtos;
using BariManager.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BariManager.Api.Controllers;

// There is only ONE opening balance, so there are no ids in the URL
[ApiController]
[Route("api/opening-balance")]
public class OpeningBalanceController : ControllerBase
{
    private readonly AppDbContext _db;

    public OpeningBalanceController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<OpeningBalanceDto>> Get()
    {
        var row = await _db.OpeningBalances.FirstOrDefaultAsync();
        if (row is null) return NotFound("The opening balance is not set yet.");
        return Ok(new OpeningBalanceDto(row.Amount, row.AsOfDate));
    }

    // "Upsert": update the row if it exists, otherwise insert it
    [HttpPut]
    public async Task<ActionResult<OpeningBalanceDto>> Set(SetOpeningBalanceDto input)
    {
        var row = await _db.OpeningBalances.FirstOrDefaultAsync();
        if (row is null)
        {
            row = new OpeningBalance();
            _db.OpeningBalances.Add(row);
        }

        row.Amount = input.Amount;
        row.AsOfDate = input.AsOfDate;
        await _db.SaveChangesAsync();

        return Ok(new OpeningBalanceDto(row.Amount, row.AsOfDate));
    }
}
