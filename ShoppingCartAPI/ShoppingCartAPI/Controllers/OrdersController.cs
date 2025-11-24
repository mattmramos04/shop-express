using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoppingCartAPI.Data;
using ShoppingCartAPI.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace ShoppingCartAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController(AppDbContext db) : ControllerBase
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public record CheckoutRequest(string? PaymentMethod); // only PaymentMethod

    public record OrderItemDto(int ProductId, string Name, int Quantity, decimal UnitPrice);
    public record OrderDto(int Id, DateTime? PlacedAt, decimal Total, string Status, IEnumerable<OrderItemDto> Items);

    [HttpPost("checkout")]
    public async Task<ActionResult<OrderDto>> Checkout([FromBody] CheckoutRequest req)
    {
        var userId = CurrentUserId;

        var cart = await db.ShoppingCartItems
            .Include(i => i.Product)
            .Where(i => i.UserId == userId)
            .ToListAsync();

        if (cart.Count == 0)
            return BadRequest("Cart is empty.");

        using var tx = await db.Database.BeginTransactionAsync();

        var order = new Order
        {
            UserId = userId,
            // If your Order has these fields, set them as needed:
            // PlacedAt = DateTime.UtcNow,
            // Status = "Pending",
            // Total = cart.Sum(i => i.UnitPrice * i.Quantity),
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(); // generate order.Id

        var items = cart.Select(i => new OrderItem
        {
            OrderId = order.Id,
            ProductId = i.ProductId,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice
        }).ToList();

        db.OrderItems.AddRange(items);

        var total = cart.Sum(i => i.UnitPrice * i.Quantity);

        var payment = new Payment
        {
            OrderId = order.Id,
            Amount = total,
            PaymentMethod = string.IsNullOrWhiteSpace(req.PaymentMethod) ? "Test" : req.PaymentMethod,
            Status = "Completed",
            // PaidAt = DateTime.UtcNow,
        };
        db.Payments.Add(payment);

        // Clear cart with a single SQL
        await db.ShoppingCartItems.Where(i => i.UserId == userId).ExecuteDeleteAsync();

        await db.SaveChangesAsync();
        await tx.CommitAsync();

        // Build response DTO (adjust if Order has date/status fields)
        DateTime? placedAt = null;  // or order.PlacedAt / order.CreatedAt
        string status = "Completed"; // or order.Status

        var dto = new OrderDto(
            order.Id,
            placedAt,
            total,
            status,
            items.Select(oi => new OrderItemDto(
                oi.ProductId,
                cart.First(c => c.ProductId == oi.ProductId).Product!.Name,
                oi.Quantity,
                oi.UnitPrice))
        );

        return Ok(dto);
    }

    // GET /api/orders/{userId}
    [HttpGet("{userId}")]
    public async Task<IEnumerable<OrderDto>> History(string userId)
    {
        var orders = await db.Orders
            .Where(o => o.UserId == userId)
            .Include(o => o.OrderItems!).ThenInclude(i => i.Product)
            .OrderByDescending(o => o.Id)
            .ToListAsync();

        return orders.Select(o =>
        {
            var orderItems = (IEnumerable<OrderItem>?)o.OrderItems ?? Enumerable.Empty<OrderItem>();
            var total = orderItems.Sum(i => i.UnitPrice * i.Quantity);

            DateTime? placedAt = null; // or o.PlacedAt / o.CreatedAt
            string status = "Completed"; // or o.Status

            return new OrderDto(
                o.Id,
                placedAt,
                total,
                status,
                orderItems.Select(i => new OrderItemDto(i.ProductId, i.Product!.Name, i.Quantity, i.UnitPrice))
            );
        });
    }

    [HttpPost("checkout/me")]
    public Task<ActionResult<OrderDto>> CheckoutMe([FromBody] CheckoutRequest body) =>
        Checkout(body);  // no user id passed in the body

    [HttpGet("me")]
    public Task<IEnumerable<OrderDto>> MyHistory() =>
        History(CurrentUserId);
}
