using System.ComponentModel.DataAnnotations;

namespace DataServiceApp.Models;

public class OrderItemRequest
{
    public int ProductId { get; set; }

    [Range(1, 1000)]
    public int Quantity { get; set; }
}

public class OrderRequest
{
    [Required, StringLength(100)]
    public string CustomerName { get; set; } = string.Empty;

    [Required, MinLength(1)]
    public List<OrderItemRequest> Items { get; set; } = new();
}

public class OrderResult
{
    public int OrderId { get; set; }
    public decimal TotalAmount { get; set; }
}