# Custom ADO.NET Data Service with Caching and Web API Endpoints

An ASP.NET Core Web API that uses ADO.NET with SQL Server (LocalDB) to manage products and orders. It demonstrates connected and disconnected data access, transactions, and memory caching.

**Course:** Advance Web Programming, Viva College
**Author:** Anshika Mishra

## Features

- **Connected model:** CRUD operations using `SqlConnection`, `SqlCommand` and parameterized queries (prevents SQL injection).
- **Disconnected model:** `SqlDataAdapter` and `DataSet` used for the read-heavy product list endpoint.
- **Transaction handling:** placing an order updates three tables (`Orders`, `OrderItems`, `Products`) atomically. If any step fails, everything is rolled back.
- **Caching:** `IMemoryCache` with an expiration time set in `appsettings.json` (`Cache:Minutes`).
- **Cache invalidation:** the cache is cleared after every create, update, delete or order, so clients never see stale data.
- **JSON responses** from all endpoints.

## Technologies

- C# and ASP.NET Core Web API (controllers)
- ADO.NET (`Microsoft.Data.SqlClient`)
- SQL Server LocalDB
- Visual Studio 2026

## Project structure

```
DataServiceApp
├── Controllers
│   ├── ProductsController.cs
│   └── OrdersController.cs
├── Data
│   ├── ProductRepository.cs   (connected CRUD + disconnected read)
│   └── OrderRepository.cs     (transaction)
├── Models
│   ├── Product.cs
│   └── OrderModels.cs
├── Services
│   └── CacheService.cs
├── appsettings.json
└── Program.cs
```

## API endpoints

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/products` | List products (optional `?category=Stationery`), uses DataSet and cache |
| GET | `/api/products/{id}` | Get one product (SqlDataReader), cached |
| POST | `/api/products` | Create a product |
| PUT | `/api/products/{id}` | Update a product |
| DELETE | `/api/products/{id}` | Delete a product |
| POST | `/api/orders` | Place an order (transaction across 3 tables) |

### Example order request

```json
{
  "customerName": "Anshika",
  "items": [
    { "productId": 1, "quantity": 2 },
    { "productId": 3, "quantity": 5 }
  ]
}
```

## How to run

1. Install Visual Studio with the **ASP.NET and web development** workload.
2. Open the project and run the `Database.sql` script in **SQL Server Object Explorer** (`(localdb)\MSSQLLocalDB`) to create the `ShopDb` database with sample data.
3. Check the connection string in `appsettings.json`:
   ```
   Server=(localdb)\MSSQLLocalDB;Database=ShopDb;Trusted_Connection=True;TrustServerCertificate=True;
   ```
4. Press **F5**. Note the port shown in the console, then open `https://localhost:<port>/api/products`.

## Configuring the cache

In `appsettings.json`:

```json
"Cache": { "Minutes": 5 }
```

Change the number to set how long cached data is kept.

## How the requirements are met

| Requirement | Where |
|---|---|
| Repository with CRUD using SqlConnection/SqlCommand and parameters | `Data/ProductRepository.cs` |
| Disconnected retrieval with SqlDataAdapter and DataSet | `ProductRepository.GetAllDisconnected` |
| Transaction with commit and rollback | `Data/OrderRepository.cs` (`PlaceOrder`) |
| At least three REST endpoints returning JSON | `Controllers/` |
| Memory cache with configurable expiration | `Services/CacheService.cs` and `appsettings.json` |

## Testing

- **Cache:** call `GET /api/products` repeatedly. The console logs `CACHE MISS` the first time and `CACHE HIT` afterwards. After a write it logs `CACHE INVALIDATED`.
- **Transaction rollback:** place an order where the second item has more quantity than the available stock. The API returns `400 Bad Request`, and the stock of the first item is unchanged because the whole transaction was rolled back.

## Screenshots
### Products list (disconnected DataSet read)
<img width="931" height="344" alt="image" src="https://github.com/user-attachments/assets/657e7fde-b987-439f-9b73-4cfcd6234c10" />

### Create product and order (transaction)
<img width="567" height="302" alt="image" src="https://github.com/user-attachments/assets/ac800a71-2b28-479f-9f0b-55bc5e732719" />


### Rollback test
<img width="923" height="356" alt="image" src="https://github.com/user-attachments/assets/28929069-ef26-4c2b-b5f9-a413c0a5ba2c" />

### Cache hit and miss
<img width="1366" height="768" alt="image" src="https://github.com/user-attachments/assets/7e562f57-296a-430e-b61e-a602100bf860" />




