using DataServiceApp.Data;
using DataServiceApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<CacheService>();
builder.Services.AddScoped<ProductRepository>();
builder.Services.AddScoped<OrderRepository>();

var app = builder.Build();

app.UseHttpsRedirection();
app.MapControllers();

app.Run();