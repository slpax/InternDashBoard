using InternDashBoard.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;


[ApiController]
[Route("api/[controller]")]

public class DashBoardController : ControllerBase   {
    
    //use this to communcat with DB    
    private readonly InternDashBoardContext _context;
    
    public DashBoardController(InternDashBoardContext context) {
        
        //save it
        _context = context;
    }

    [HttpGet("summery")]
    public async Task<IActionResult> GetSummery()   {
        
        //count all row
        var TotalInterns = await _context.InternProfiles.CountAsync();

        var activeIntern = await _context.InternProfiles
        .CountAsync(i => i.InternshipStatus == "Active");

        // Counts only interns whose status is Completed.
        var completedInterns = await _context.InternProfiles
            .CountAsync(i => i.InternshipStatus == "Completed");

        
        return Ok(new
        {
            TotalInterns,
            activeIntern,
            completedInterns
        });
    }
}