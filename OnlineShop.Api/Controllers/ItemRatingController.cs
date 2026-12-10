using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Api.Data;
using OnlineShop.Api.DTOs;
using OnlineShop.Api.Entities;
using OnlineShop.Api.Helpers;

namespace OnlineShop.Api.Controllers;

[ApiController]
[Route("api/items/{itemId:int}/ratings")]
public class ItemRatingsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ItemRatingsController(AppDbContext db)
    {
        _db = db;
    }

    private async Task<RatingSummaryResponse> SummaryAsync(int itemId, int me)
    {
        var q = _db.Ratings.AsNoTracking().Where(r => r.ItemId == itemId);

        var count = await q.CountAsync();
        var average = await q.AverageAsync(r => (double?)r.Stars);

        int? mine = null;
        DateTime? myRatedAt = null;

        if (me != 0)
        {
            mine = await q.Where(r => r.UserId == me)
                        .Select(r => (int?)r.Stars)
                        .FirstOrDefaultAsync();

            myRatedAt = await q.Where(r => r.UserId == me)
                            .Select(r => (DateTime?)r.CreatedAt)
                            .FirstOrDefaultAsync();
        }

        var canReview = User.IsInRole("Customer") && me != 0 && await ReviewRules.CanReviewAsync(_db, me, itemId);

        return new RatingSummaryResponse
        {
            Average = average,
            Count = count,
            MyStars = mine,
            MyRatedAt = myRatedAt,
            CanReview = canReview
        };
    }

    //// Get Item Rating
    [HttpGet]
    public async Task<IActionResult> GetAll(int itemId, [FromQuery] PagingQuery paging)
    {
        if (!await ReviewRules.ItemIsPublicAsync(_db, itemId))
            return NotFound(new { message = "کالای مورد نظر یافت نشد." });

        var me = User.GetUserId() ?? 0;
        var isAdmin = User.IsInRole("Admin");

        var summary = await SummaryAsync(itemId, me);

        var query = _db.Ratings.AsNoTracking().Where(r => r.ItemId == itemId);

        

        var items = await query
            .OrderByDescending(r => r.UpdatedAt)
            .ThenByDescending(r => r.Id)
            .Skip(paging.Skip)
            .Take(paging.PageSize)
            .Select(r => new RatingResponse
            {
                Id = r.Id,
                Username = (isAdmin || (me != 0 && r.UserId == me))
                    ? r.User.Username
                    : null,
                Stars = r.Stars,
                CreatedAt = (isAdmin || (me != 0 && r.UserId == me))
                    ? r.CreatedAt
                    : null,
                UpdatedAt = r.UpdatedAt,
                IsMine = me != 0 && r.UserId == me
            })
            .ToListAsync();

        return Ok(new RatingListResponse
        {
            Average = summary.Average,
            Count = summary.Count,
            MyStars = summary.MyStars,
            MyRatedAt = summary.MyRatedAt,
            CanReview = summary.CanReview,
            Ratings = new PagedResult<RatingResponse>
            {
                Items = items,
                Page = paging.Page,
                PageSize = paging.PageSize,
                TotalCount = summary.Count
            }
        });
    }
    //

    ////POST Rate (create and or update)
    [Authorize(Roles = "Customer")]
    [HttpPost]
    public async Task<IActionResult> Rate(int itemId, RatingRequest request)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        var uid = userId.Value;

        if (!await ReviewRules.IsActiveUserAsync(_db, uid)) return Unauthorized();

        if (!await ReviewRules.ItemIsPublicAsync(_db, itemId))
            return NotFound(new { message = "کالای مورد نظر یافت نشد." });

        if (!await ReviewRules.CanReviewAsync(_db, uid, itemId))
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ReviewRules.NotBuyerMessage });

        var rating = await _db.Ratings.FirstOrDefaultAsync(r => r.ItemId == itemId && r.UserId == uid);
        var created = rating is null;
        var now = DateTime.UtcNow;

        if (rating is null)
        {
            rating = new Rating { ItemId = itemId, UserId = uid, Stars = request.Stars, CreatedAt = now, UpdatedAt = now };
            _db.Ratings.Add(rating);
        }
        else
        {
            rating.Stars = request.Stars;
            rating.UpdatedAt = now;
        }

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            _db.Entry(rating).State = EntityState.Detached;

            var existing = await _db.Ratings.FirstAsync(r => r.ItemId == itemId && r.UserId == uid);
            existing.Stars = request.Stars;
            existing.UpdatedAt = now;
            await _db.SaveChangesAsync();
            created = false;
        }

        var summary = await SummaryAsync(itemId, uid);
        return created ? StatusCode(StatusCodes.Status201Created, summary) : Ok(summary);
    }
    //

    //// Delete
    [Authorize(Roles = "Customer")]
    [HttpDelete]
    public async Task<IActionResult> RemoveMine(int itemId)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        var uid = userId.Value;

        var rating = await _db.Ratings.FirstOrDefaultAsync(
            r => r.ItemId == itemId && r.UserId == uid);
        if (rating is null)
            return NotFound(new { message = "امتیازی از شما برای این کالا ثبت نشده است." });

        _db.Ratings.Remove(rating);
        await _db.SaveChangesAsync();

        return Ok(await SummaryAsync(itemId, uid));
    }
    //
}