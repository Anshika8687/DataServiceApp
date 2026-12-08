using DataServiceApp.Data;
using DataServiceApp.Models;
using DataServiceApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace DataServiceApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly ProductRepository _repo;
    private readonly CacheService _cache;

    public ProductsController(ProductRepository repo, CacheService cache)
    {
        _repo = repo;
        _cache = cache;
    }

    // GET api/products  or  api/products?category=Electronics
    [HttpGet]
    public IActionResult GetAll([FromQuery] string? category)
    {
        string key = "products_list_" + (category ?? "all");
        var products = _cache.GetOrAdd(key, () => _repo.GetAllDisconnected(category));
        return Ok(products);
    }

    // GET api/products/5
    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var product = _cache.GetOrAdd("products_item_" + id, () => _repo.GetById(id));
        return product == null ? NotFound() : Ok(product);
    }

    // POST api/products
    [HttpPost]
    public IActionResult Create([FromBody] Product product)
    {
        product.ProductId = _repo.Create(product);
        _cache.InvalidateAll();
        return CreatedAtAction(nameof(GetById), new { id = product.ProductId }, product);
    }

    // PUT api/products/5
    [HttpPut("{id:int}")]
    public IActionResult Update(int id, [FromBody] Product product)
    {
        product.ProductId = id;
        if (!_repo.Update(product)) return NotFound();

        _cache.InvalidateAll();
        return Ok(product);
    }

    // DELETE api/products/5
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        try
        {
            if (!_repo.Delete(id)) return NotFound();
        }
        catch (SqlException ex) when (ex.Number == 547)   // foreign key conflict
        {
            return Conflict("This product is part of existing orders and cannot be deleted.");
        }

        _cache.InvalidateAll();
        return NoContent();
    }
}