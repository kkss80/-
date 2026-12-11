using BowlingClub.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BowlingClub.Api.Controllers;

[ApiController]
[Route("api/v1/admin/lanes")]
[Authorize(Roles = "Admin")]
public class AdminLanesController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminLanesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        var lanes = _db.Lanes
            .OrderBy(l => l.Number)
            .Select(l => new { l.Id, l.Number, l.IsBlocked })
            .ToList();

        return Ok(lanes);
    }
}