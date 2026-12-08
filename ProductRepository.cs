using System.Data;
using DataServiceApp.Models;
using Microsoft.Data.SqlClient;

namespace DataServiceApp.Data;

public class ProductRepository
{
    private readonly string _connString;

    public ProductRepository(IConfiguration config)
    {
        _connString = config.GetConnectionString("ShopDb")
            ?? throw new InvalidOperationException("Connection string 'ShopDb' not found.");
    }

    // ---------- CONNECTED MODEL (CRUD) ----------

    public Product? GetById(int id)
    {
        const string sql =
            "SELECT ProductId, Name, Category, Price, Stock FROM Products WHERE ProductId = @Id";

        using var conn = new SqlConnection(_connString);
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        conn.Open();

        using var reader = cmd.ExecuteReader();
        return reader.Read() ? MapProduct(reader) : null;
    }

    public int Create(Product p)
    {
        const string sql =
            @"INSERT INTO Products (Name, Category, Price, Stock)
              VALUES (@Name, @Category, @Price, @Stock);
              SELECT CAST(SCOPE_IDENTITY() AS INT);";

        using var conn = new SqlConnection(_connString);
        using var cmd = new SqlCommand(sql, conn);
        AddProductParams(cmd, p);
        conn.Open();
        return (int)cmd.ExecuteScalar()!;
    }

    public bool Update(Product p)
    {
        const string sql =
            @"UPDATE Products
              SET Name = @Name, Category = @Category, Price = @Price, Stock = @Stock
              WHERE ProductId = @Id";

        using var conn = new SqlConnection(_connString);
        using var cmd = new SqlCommand(sql, conn);
        AddProductParams(cmd, p);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = p.ProductId;
        conn.Open();
        return cmd.ExecuteNonQuery() > 0;
    }

    public bool Delete(int id)
    {
        const string sql = "DELETE FROM Products WHERE ProductId = @Id";

        using var conn = new SqlConnection(_connString);
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        conn.Open();
        return cmd.ExecuteNonQuery() > 0;
    }

    // ---------- DISCONNECTED MODEL (read-heavy) ----------

    public List<Product> GetAllDisconnected(string? category = null)
    {
        const string sql =
            @"SELECT ProductId, Name, Category, Price, Stock
              FROM Products
              WHERE (@Category IS NULL OR Category = @Category)
              ORDER BY Name";

        var ds = new DataSet();

        using (var conn = new SqlConnection(_connString))
        using (var cmd = new SqlCommand(sql, conn))
        using (var adapter = new SqlDataAdapter(cmd))
        {
            cmd.Parameters.Add("@Category", SqlDbType.NVarChar, 50).Value =
                string.IsNullOrWhiteSpace(category) ? DBNull.Value : category;

            // Fill opens and closes the connection itself.
            // After this, we work with the data fully disconnected.
            adapter.Fill(ds, "Products");
        }

        var list = new List<Product>();
        foreach (DataRow row in ds.Tables["Products"]!.Rows)
        {
            list.Add(new Product
            {
                ProductId = (int)row["ProductId"],
                Name = (string)row["Name"],
                Category = (string)row["Category"],
                Price = (decimal)row["Price"],
                Stock = (int)row["Stock"]
            });
        }
        return list;
    }

    // ---------- helpers ----------

    private static Product MapProduct(SqlDataReader r) => new()
    {
        ProductId = r.GetInt32(0),
        Name = r.GetString(1),
        Category = r.GetString(2),
        Price = r.GetDecimal(3),
        Stock = r.GetInt32(4)
    };

    private static void AddProductParams(SqlCommand cmd, Product p)
    {
        cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = p.Name;
        cmd.Parameters.Add("@Category", SqlDbType.NVarChar, 50).Value = p.Category;
        cmd.Parameters.Add("@Price", SqlDbType.Decimal).Value = p.Price;
        cmd.Parameters.Add("@Stock", SqlDbType.Int).Value = p.Stock;
    }
}