using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoppingCartAPI.Data;
using ShoppingCartAPI.Models;
using Microsoft.AspNetCore.Authorization;   // ← add this

namespace ShoppingCartAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize] // default: protected
public class ProductsController(AppDbContext db) : ControllerBase
{
    // GET: /api/products to public
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<Product>>> GetAll()
        => await db.Products.Include(p => p.Category).AsNoTracking().ToListAsync();

    // GET: /api/products/5  to public
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<Product>> GetById(int id)
    {
        var prod = await db.Products
                           .Include(p => p.Category)
                           .AsNoTracking()
                           .FirstOrDefaultAsync(p => p.Id == id);
        return prod is null ? NotFound() : Ok(prod);
    }

    // POST: /api/products  to Admin only
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<Product>> Create([FromBody] Product input)
    {
        if (string.IsNullOrWhiteSpace(input.Name)) return BadRequest("Name is required.");
        if (input.Price < 0) return BadRequest("Price cannot be negative.");

        db.Products.Add(input);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = input.Id }, input);
    }

    // PUT: /api/products/5  to Admin only
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] Product input)
    {
        if (id != input.Id) return BadRequest("ID mismatch.");
        var exists = await db.Products.AnyAsync(p => p.Id == id);
        if (!exists) return NotFound();

        db.Entry(input).State = EntityState.Modified;
        await db.SaveChangesAsync();
        return NoContent();
    }

    // DELETE: /api/products/5  to Admin only
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var prod = await db.Products.FindAsync(id);
        if (prod is null) return NotFound();

        db.Products.Remove(prod);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
