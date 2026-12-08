using System.Data;
using DataServiceApp.Models;
using Microsoft.Data.SqlClient;

namespace DataServiceApp.Data;

public class OrderRepository
{
    private readonly string _connString;

    public OrderRepository(IConfiguration config)
    {
        _connString = config.GetConnectionString("ShopDb")
            ?? throw new InvalidOperationException("Connection string 'ShopDb' not found.");
    }

    public OrderResult PlaceOrder(OrderRequest request)
    {
        using var conn = new SqlConnection(_connString);
        conn.Open();
        using var tx = conn.BeginTransaction();

        try
        {
            // 1. Create the order header
            int orderId;
            using (var cmd = new SqlCommand(
                @"INSERT INTO Orders (CustomerName) VALUES (@Customer);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tx))
            {
                cmd.Parameters.Add("@Customer", SqlDbType.NVarChar, 100).Value = request.CustomerName;
                orderId = (int)cmd.ExecuteScalar()!;
            }

            decimal total = 0;

            foreach (var item in request.Items)
            {
                // 2. Reduce stock only if enough is available; returns the price
                decimal unitPrice;
                using (var cmd = new SqlCommand(
                    @"UPDATE Products
                      SET Stock = Stock - @Qty
                      OUTPUT inserted.Price
                      WHERE ProductId = @ProductId AND Stock >= @Qty", conn, tx))
                {
                    cmd.Parameters.Add("@Qty", SqlDbType.Int).Value = item.Quantity;
                    cmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;

                    var result = cmd.ExecuteScalar();
                    if (result == null)
                        throw new InvalidOperationException(
                            $"Product {item.ProductId} not found or insufficient stock.");

                    unitPrice = (decimal)result;
                }

                // 3. Insert the order line
                using (var cmd = new SqlCommand(
                    @"INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPrice)
                      VALUES (@OrderId, @ProductId, @Qty, @Price)", conn, tx))
                {
                    cmd.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                    cmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;
                    cmd.Parameters.Add("@Qty", SqlDbType.Int).Value = item.Quantity;
                    cmd.Parameters.Add("@Price", SqlDbType.Decimal).Value = unitPrice;
                    cmd.ExecuteNonQuery();
                }

                total += unitPrice * item.Quantity;
            }

            // 4. Save the final total
            using (var cmd = new SqlCommand(
                "UPDATE Orders SET TotalAmount = @Total WHERE OrderId = @OrderId", conn, tx))
            {
                cmd.Parameters.Add("@Total", SqlDbType.Decimal).Value = total;
                cmd.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                cmd.ExecuteNonQuery();
            }

            tx.Commit();
            return new OrderResult { OrderId = orderId, TotalAmount = total };
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }
}