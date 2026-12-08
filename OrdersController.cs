using DataServiceApp.Data;
using DataServiceApp.Models;
using DataServiceApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace DataServiceApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly OrderRepository _repo;
    private readonly CacheService _cache;

    public OrdersController(OrderRepository repo, CacheService cache)
    {
        _repo = repo;
        _cache = cache;
    }

    // POST api/orders
    [HttpPost]
    public IActionResult PlaceOrder([FromBody] OrderRequest request)
    {
        try
        {
            var result = _repo.PlaceOrder(request);
            _cache.InvalidateAll();   // stock changed
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);   // transaction already rolled back
        }
    }
}