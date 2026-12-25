using InternDashBoard.Api.Data; 
using InternDashBoard.Api.Models; 
using Microsoft.AspNetCore.Identity; 
using Microsoft.AspNetCore.Mvc; 
using Microsoft.EntityFrameworkCore; 

namespace InternDashBoard.Api.Controllers;

[ApiController] 
[Route("api/[controller]")] 
public class UserController : ControllerBase
{
    private readonly InternDashBoardContext _context; 
    private readonly IPasswordHasher<User> _passwordHasher; 

    public UserController(
        InternDashBoardContext context,
        IPasswordHasher<User> passwordHasher)
    {
        _context = context; // Saves the database context.
        _passwordHasher = passwordHasher; // Saves the password hasher.
    }

    [HttpGet] // GET /api/User
    public async Task<IActionResult> GetUsers()
    {
        // AsNoTracking makes this read-only query lighter.
        var users = await _context.Users
            .AsNoTracking()
            .Select(u => new UserResponse
            {
                UserId = u.UserId,
                FileNo = u.FileNo,
                FullName = u.FullName,
                Email = u.Email,
                BadgeId = u.BadgeId,
                DepartmentId = u.DepartmentId,
                IsActive = u.IsActive
            })
            .ToListAsync();

        // Returns the safe user data.
        return Ok(users);
    }

    [HttpGet("{id}")] // GET /api/User/1
    public async Task<IActionResult> GetUser(int id)
    {
        // Gets only the fields that are safe to return.
        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.UserId == id)
            .Select(u => new UserResponse
            {
                UserId = u.UserId,
                FileNo = u.FileNo,
                FullName = u.FullName,
                Email = u.Email,
                BadgeId = u.BadgeId,
                DepartmentId = u.DepartmentId,
                IsActive = u.IsActive
            })
            .FirstOrDefaultAsync();

        // Returns 404 if the user doesn't exist.
        if (user == null)
        {
            return NotFound("User not found.");
        }

        return Ok(user); // Returns HTTP 200 with the user.
    }

    [HttpPost] // POST /api/User
    public async Task<IActionResult> CreateUser(CreateUserRequest request)
    {
        // Normalizes the email before saving it.
        var email = request.Email.Trim().ToLowerInvariant();

        // Stops duplicate email accounts.
        if (await _context.Users.AnyAsync(u => u.Email == email))
        {
            return Conflict("Email already exists.");
        }

        // Stops duplicate file numbers.
        if (!string.IsNullOrWhiteSpace(request.FileNo) &&
            await _context.Users.AnyAsync(u => u.FileNo == request.FileNo))
        {
            return Conflict("File number already exists.");
        }

        // Stops duplicate badge IDs.
        if (!string.IsNullOrWhiteSpace(request.BadgeId) &&
            await _context.Users.AnyAsync(u => u.BadgeId == request.BadgeId))
        {
            return Conflict("Badge ID already exists.");
        }

        // Checks that the selected department exists.
        if (request.DepartmentId.HasValue &&
            !await _context.Departments.AnyAsync(d =>
                d.DepartmentId == request.DepartmentId.Value))
        {
            return BadRequest("Department does not exist.");
        }

        // Creates the database user.
        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            FileNo = request.FileNo?.Trim(),
            BadgeId = request.BadgeId?.Trim(),
            DepartmentId = request.DepartmentId,
            IsActive = true
        };

        // Converts the password into a secure hash before storage.
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        // Adds the user to EF Core.
        _context.Users.Add(user);

        // Saves the user to SQL Server.
        await _context.SaveChangesAsync();

        // Creates a safe response without PasswordHash.
        var response = new UserResponse
        {
            UserId = user.UserId,
            FileNo = user.FileNo,
            FullName = user.FullName,
            Email = user.Email,
            BadgeId = user.BadgeId,
            DepartmentId = user.DepartmentId,
            IsActive = user.IsActive
        };

        // Returns HTTP 201 with the new user.
        return CreatedAtAction(nameof(GetUser), new { id = user.UserId }, response);
    }

    [HttpPut("{id}")] // PUT /api/User/1
    public async Task<IActionResult> UpdateUser(int id, UpdateUserRequest request)
    {
        // Finds the existing user.
        var user = await _context.Users.FindAsync(id);

        // Returns 404 if the user doesn't exist.
        if (user == null)
        {
            return NotFound("User not found.");
        }

        // Normalizes the new email.
        var email = request.Email.Trim().ToLowerInvariant();

        // Makes sure another user doesn't already use this email.
        if (await _context.Users.AnyAsync(u =>
            u.Email == email && u.UserId != id))
        {
            return Conflict("Email already exists.");
        }

        // Checks that the department exists.
        if (request.DepartmentId.HasValue &&
            !await _context.Departments.AnyAsync(d =>
                d.DepartmentId == request.DepartmentId.Value))
        {
            return BadRequest("Department does not exist.");
        }

        // Updates only the allowed fields.
        user.FullName = request.FullName.Trim();
        user.Email = email;
        user.FileNo = request.FileNo?.Trim();
        user.BadgeId = request.BadgeId?.Trim();
        user.DepartmentId = request.DepartmentId;
        user.UpdatedAt = DateTime.Now;

        // Saves the changes.
        await _context.SaveChangesAsync();

        // Returns safe user information.
        return Ok(new UserResponse
        {
            UserId = user.UserId,
            FileNo = user.FileNo,
            FullName = user.FullName,
            Email = user.Email,
            BadgeId = user.BadgeId,
            DepartmentId = user.DepartmentId,
            IsActive = user.IsActive
        });
    }

    [HttpDelete("{id}")] // DELETE /api/User/1
    public async Task<IActionResult> DeactivateUser(int id)
    {
        // Finds the user.
        var user = await _context.Users.FindAsync(id);

        // Returns 404 if the user doesn't exist.
        if (user == null)
        {
            return NotFound("User not found.");
        }

        // Disables the account instead of deleting its history.
        user.IsActive = false;
        user.UpdatedAt = DateTime.Now;

        // Saves the account change.
        await _context.SaveChangesAsync();

        // Returns 204 because the operation succeeded.
        return NoContent();
    }
}