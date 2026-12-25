using System.ComponentModel.DataAnnotations;
using InternDashBoard.Api.Data;
using InternDashBoard.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InternDashBoard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DepartmentController : ControllerBase
{
    private readonly InternDashBoardContext _context;

    public DepartmentController(InternDashBoardContext context)
    {
        _context = context;
    }

    // GET: /api/Department
    [HttpGet]
    public async Task<ActionResult<List<DepartmentResponse>>> GetDepartments()
    {
        // Select only the fields required by the frontend
        var departments = await _context.Departments
            .AsNoTracking()
            .OrderBy(department => department.DepartmentName)
            .Select(department => new DepartmentResponse
            {
                DepartmentId = department.DepartmentId,
                DepartmentName = department.DepartmentName,
                Description = department.Description,
                IsActive = department.IsActive,
                CreatedAt = department.CreatedAt
            })
            .ToListAsync();

        return Ok(departments);
    }

    // GET: /api/Department/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<DepartmentResponse>> GetDepartment(int id)
    {
        var department = await _context.Departments
            .AsNoTracking()
            .Where(item => item.DepartmentId == id)
            .Select(item => new DepartmentResponse
            {
                DepartmentId = item.DepartmentId,
                DepartmentName = item.DepartmentName,
                Description = item.Description,
                IsActive = item.IsActive,
                CreatedAt = item.CreatedAt
            })
            .FirstOrDefaultAsync();

        if (department == null)
        {
            return NotFound("Department not found.");
        }

        return Ok(department);
    }

    // POST: /api/Department
    [HttpPost]
    public async Task<ActionResult<DepartmentResponse>> CreateDepartment(
        CreateDepartmentRequest request)
    {
        var departmentName = request.DepartmentName.Trim();

        // Prevent duplicate department names
        var nameExists = await _context.Departments.AnyAsync(
            department => department.DepartmentName == departmentName);

        if (nameExists)
        {
            return Conflict("A department with this name already exists.");
        }

        var department = new Department
        {
            DepartmentName = departmentName,
            Description = request.Description?.Trim(),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _context.Departments.Add(department);
        await _context.SaveChangesAsync();

        var response = MapDepartment(department);

        return CreatedAtAction(
            nameof(GetDepartment),
            new { id = department.DepartmentId },
            response);
    }

    // PUT: /api/Department/1
    [HttpPut("{id:int}")]
    public async Task<ActionResult<DepartmentResponse>> UpdateDepartment(
        int id,
        UpdateDepartmentRequest request)
    {
        var department = await _context.Departments.FindAsync(id);

        if (department == null)
        {
            return NotFound("Department not found.");
        }

        var departmentName = request.DepartmentName.Trim();

        // Ignore the current department when checking duplicates
        var nameExists = await _context.Departments.AnyAsync(
            item =>
                item.DepartmentId != id &&
                item.DepartmentName == departmentName);

        if (nameExists)
        {
            return Conflict("A department with this name already exists.");
        }

        department.DepartmentName = departmentName;
        department.Description = request.Description?.Trim();
        department.IsActive = request.IsActive;

        await _context.SaveChangesAsync();

        return Ok(MapDepartment(department));
    }

    // DELETE: /api/Department/1
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteDepartment(int id)
    {
        var department = await _context.Departments.FindAsync(id);

        if (department == null)
        {
            return NotFound("Department not found.");
        }

        try
        {
            _context.Departments.Remove(department);
            await _context.SaveChangesAsync();

            return NoContent();
        }
        catch (DbUpdateException)
        {
            // A department referenced by users cannot be deleted
            return Conflict(
                "This department is being used and cannot be deleted.");
        }
    }

    // Converts the database entity into safe response data
    private static DepartmentResponse MapDepartment(Department department)
    {
        return new DepartmentResponse
        {
            DepartmentId = department.DepartmentId,
            DepartmentName = department.DepartmentName,
            Description = department.Description,
            IsActive = department.IsActive,
            CreatedAt = department.CreatedAt
        };
    }
}

// Data accepted when creating a department
public class CreateDepartmentRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string DepartmentName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}

// Data accepted when updating a department
public class UpdateDepartmentRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string DepartmentName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; }
}

// Safe data returned to the frontend
public class DepartmentResponse
{
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}