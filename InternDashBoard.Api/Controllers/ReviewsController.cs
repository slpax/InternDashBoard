using System.Security.Claims;
using InternDashBoard.Api.Data;
using InternDashBoard.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InternDashBoard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReviewsController : ControllerBase
{
    private readonly InternDashBoardContext _context;

    public ReviewsController(InternDashBoardContext context)
    {
        _context = context;
    }


    // Intern sees their own reviews.
    [HttpGet("me")]
    public async System.Threading.Tasks.Task<IActionResult> GetMyReviews()
    {
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var reviews = await _context.CodeReviews
            .AsNoTracking()
            .Where(r => r.InternUserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.ReviewId,
                r.InternUserId,
                InternName = r.InternUser.FullName,

                r.ReviewerUserId,
                ReviewerName = r.ReviewerUser.FullName,

                r.ArtifactId,
                r.FeatureName,
                r.ReviewUrl,
                r.Feedback,
                r.Rating,
                r.Status,
                r.CreatedAt,
                r.ReviewedAt,
                r.UpdatedAt
            })
            .ToListAsync();

        return Ok(reviews);
    }


    // Manager/Admin sees reviews for one intern.
    [Authorize(Roles = "Manager,Admin")]
    [HttpGet("intern/{userId:int}")]
    public async System.Threading.Tasks.Task<IActionResult>
        GetInternReviews(int userId)
    {
        var isIntern = await _context.UserRoles
            .AnyAsync(ur =>
                ur.UserId == userId &&
                ur.Role.RoleName == "Intern");

        if (!isIntern)
        {
            return NotFound(new
            {
                message = "Intern not found."
            });
        }

        var reviews = await _context.CodeReviews
            .AsNoTracking()
            .Where(r => r.InternUserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.ReviewId,
                r.InternUserId,
                InternName = r.InternUser.FullName,

                r.ReviewerUserId,
                ReviewerName = r.ReviewerUser.FullName,

                r.ArtifactId,
                r.FeatureName,
                r.ReviewUrl,
                r.Feedback,
                r.Rating,
                r.Status,
                r.CreatedAt,
                r.ReviewedAt,
                r.UpdatedAt
            })
            .ToListAsync();

        return Ok(reviews);
    }


    // Gets one review.
    [HttpGet("{id:int}")]
    public async System.Threading.Tasks.Task<IActionResult>
        GetReview(int id)
    {
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var review = await _context.CodeReviews
            .AsNoTracking()
            .Where(r => r.ReviewId == id)
            .Select(r => new
            {
                r.ReviewId,
                r.InternUserId,
                InternName = r.InternUser.FullName,

                r.ReviewerUserId,
                ReviewerName = r.ReviewerUser.FullName,

                r.ArtifactId,
                r.FeatureName,
                r.ReviewUrl,
                r.Feedback,
                r.Rating,
                r.Status,
                r.CreatedAt,
                r.ReviewedAt,
                r.UpdatedAt
            })
            .FirstOrDefaultAsync();

        if (review == null)
        {
            return NotFound(new
            {
                message = "Review not found."
            });
        }

        // Intern can only view their own review.
        var managerOrAdmin =
            User.IsInRole("Manager") ||
            User.IsInRole("Admin");

        if (review.InternUserId != userId &&
            !managerOrAdmin)
        {
            return Forbid();
        }

        return Ok(review);
    }


    // Manager/Admin creates a review.
    [Authorize(Roles = "Manager,Admin")]
    [HttpPost]
    public async System.Threading.Tasks.Task<IActionResult>
        CreateReview(CreateCodeReviewRequest request)
    {
        var reviewerIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(
            reviewerIdValue,
            out var reviewerUserId))
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(
            request.FeatureName))
        {
            return BadRequest(new
            {
                message = "Feature name is required."
            });
        }

        // User must have Intern role.
        var isIntern = await _context.UserRoles
            .AnyAsync(ur =>
                ur.UserId == request.InternUserId &&
                ur.Role.RoleName == "Intern");

        if (!isIntern)
        {
            return BadRequest(new
            {
                message =
                    "Selected user is not an intern."
            });
        }

        // Checks optional artifact.
        if (request.ArtifactId.HasValue)
        {
            var artifactExists =
                await _context.ProjectArtifacts
                    .AnyAsync(a =>
                        a.ArtifactId ==
                        request.ArtifactId.Value);

            if (!artifactExists)
            {
                return BadRequest(new
                {
                    message =
                        "Project artifact does not exist."
                });
            }
        }

        var review = new CodeReview
        {
            InternUserId = request.InternUserId,
            ReviewerUserId = reviewerUserId,
            ArtifactId = request.ArtifactId,
            FeatureName = request.FeatureName.Trim(),
            ReviewUrl = request.ReviewUrl,
            Feedback = null,
            Rating = null,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow,
            ReviewedAt = null,
            UpdatedAt = DateTime.UtcNow
        };

        _context.CodeReviews.Add(review);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            review.ReviewId,
            review.InternUserId,
            review.ReviewerUserId,
            review.ArtifactId,
            review.FeatureName,
            review.ReviewUrl,
            review.Status,
            review.CreatedAt
        });
    }


    // Manager/Admin submits or updates review result.
    [Authorize(Roles = "Manager,Admin")]
    [HttpPut("{id:int}")]
    public async System.Threading.Tasks.Task<IActionResult>
        UpdateReview(
            int id,
            UpdateCodeReviewRequest request)
    {
        var review = await _context.CodeReviews
            .FirstOrDefaultAsync(r =>
                r.ReviewId == id);

        if (review == null)
        {
            return NotFound(new
            {
                message = "Review not found."
            });
        }

        var allowedStatuses = new[]
        {
            "Pending",
            "In Review",
            "Reviewed"
        };

        if (!allowedStatuses.Contains(
            request.Status))
        {
            return BadRequest(new
            {
                message =
                    "Status must be Pending, In Review, or Reviewed."
            });
        }

        review.Feedback = request.Feedback;
        review.Rating = request.Rating;
        review.Status = request.Status;
        review.UpdatedAt = DateTime.UtcNow;

        // Sets review completion time.
        if (request.Status == "Reviewed")
        {
            review.ReviewedAt =
                review.ReviewedAt ??
                DateTime.UtcNow;
        }
        else
        {
            review.ReviewedAt = null;
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            review.ReviewId,
            review.Feedback,
            review.Rating,
            review.Status,
            review.ReviewedAt,
            review.UpdatedAt
        });
    }
}
