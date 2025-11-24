using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoppingCartAPI.Data;
using ShoppingCartAPI.Models;
using System.Security.Claims;

namespace ShoppingCartAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CartController(AppDbContext db) : ControllerBase
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Make DTOs classes so object initializers work
    public class AddItemDto
    {
        public string? UserId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }
    public class SetQtyDto
    {
        public string? UserId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }

    // ---------- existing routes ----------
    [HttpGet("{userId}")]
    public async Task<ActionResult<IEnumerable<ShoppingCartItem>>> Get(string userId)
        => await db.ShoppingCartItems
                   .Include(i => i.Product)
                   .Where(i => i.UserId == userId)
                   .AsNoTracking()
                   .ToListAsync();

    [HttpPost("add")]
    public async Task<IActionResult> Add([FromBody] AddItemDto req)
    {
        if (req.Quantity <= 0) return BadRequest("Quantity must be > 0.");
        var product = await db.Products.FindAsync(req.ProductId);
        if (product is null) return NotFound("Product not found.");

        var item = await db.ShoppingCartItems
                           .FirstOrDefaultAsync(i => i.UserId == req.UserId && i.ProductId == req.ProductId);

        if (item is null)
        {
            db.ShoppingCartItems.Add(new ShoppingCartItem
            {
                UserId = req.UserId!,
                ProductId = req.ProductId,
                Quantity = req.Quantity,
                UnitPrice = product.Price
            });
        }
        else
        {
            item.Quantity += req.Quantity;
        }

        await db.SaveChangesAsync();
        return Ok();
    }

    [HttpPut("set-qty")]
    public async Task<IActionResult> SetQty([FromBody] SetQtyDto req)
    {
        if (req.Quantity < 0) return BadRequest("Quantity cannot be negative.");
        var item = await db.ShoppingCartItems
                           .FirstOrDefaultAsync(i => i.UserId == req.UserId && i.ProductId == req.ProductId);
        if (item is null) return NotFound();

        if (req.Quantity == 0) db.ShoppingCartItems.Remove(item);
        else item.Quantity = req.Quantity;

        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{userId}/{productId:int}")]
    public async Task<IActionResult> Remove(string userId, int productId)
    {
        var item = await db.ShoppingCartItems
                           .FirstOrDefaultAsync(i => i.UserId == userId && i.ProductId == productId);
        if (item is null) return NotFound();

        db.ShoppingCartItems.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("clear/{userId}")]
    public async Task<IActionResult> Clear(string userId)
    {
        var items = db.ShoppingCartItems.Where(i => i.UserId == userId);
        db.ShoppingCartItems.RemoveRange(items);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- NEW "me" routes (JWT) ----------
    [Authorize]
    [HttpGet] // GET /api/cart
    public Task<ActionResult<IEnumerable<ShoppingCartItem>>> GetMine() =>
        Get(CurrentUserId);

    [Authorize]
    [HttpPost("add/me")] // POST /api/cart/add/me
    public Task<IActionResult> AddMine([FromBody] AddItemDto dto) =>
        Add(new AddItemDto { UserId = CurrentUserId, ProductId = dto.ProductId, Quantity = dto.Quantity });

    [Authorize]
    [HttpPut("set-qty/me")]
    public Task<IActionResult> SetQtyMine([FromBody] SetQtyDto dto) =>
        SetQty(new SetQtyDto { UserId = CurrentUserId, ProductId = dto.ProductId, Quantity = dto.Quantity });

    [Authorize]
    [HttpDelete("{productId:int}/me")]
    public Task<IActionResult> RemoveMine(int productId) =>
        Remove(CurrentUserId, productId);

    [Authorize]
    [HttpDelete("clear/me")]
    public Task<IActionResult> ClearMine() =>
        Clear(CurrentUserId);
}
