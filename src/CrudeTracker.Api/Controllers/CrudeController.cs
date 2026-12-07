using Microsoft.AspNetCore.Mvc;
using CrudeTracker.Data;
using Microsoft.EntityFrameworkCore;

namespace CrudeTracker.Api.Controllers;

[ApiController]
[Route("api/crude")] //makes every url in this class start with /api/crude
public class CrudeController : ControllerBase
{
    private readonly CrudeTrackerDbContext _db;
    private const string SeriesCode = "WCESTUS1";

    public CrudeController(CrudeTrackerDbContext db)
    {
        _db = db;
    }

    [HttpGet("weekly")]
public async Task<IActionResult> GetWeekly(DateOnly? from, DateOnly? to)
{
    // 0. reject impossible ranges: from must not be after to
    if (from != null && to != null && from > to)
    {
        return BadRequest($"'from' ({from}) must be on or before 'to' ({to}).");
    }

    // 1. start the query: WCESTUS1 rows only
    var query = _db.Observations
        .Where(o => o.SeriesCode == SeriesCode);

    // 2. add a from filter only if the user sent one
    if (from != null)
    {
        query = query.Where(o => o.Period >= from);
    }

    // 3. add a to filter only if the user sent one
    if (to != null)
    {
        query = query.Where(o => o.Period <= to);
    }

    // 4. sort oldest → newest, then run the SQL
    var result = await query
        .OrderBy(o => o.Period)
        .ToListAsync();

    // 5. send it back as JSON with a 200 status
    return Ok(result);
}
}