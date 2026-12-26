using MarketApp.Api.Data;
using MarketApp.Api.Handlers;
using MarketApp.Api.Services;
using MarketApp.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System.Diagnostics;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
var appUrl = builder.Configuration["Urls"]!;

// "using" keeps the mutex alive until the app exits; without it the GC could release it early
using var instanceLock = new Mutex(true, "MarketApp", out var isFirstInstance);
if (builder.Environment.IsProduction() && !isFirstInstance)
{
    OpenBrowser(appUrl);
    return;
}

builder.Services.AddSerilog(configuration => configuration.ReadFrom.Configuration(builder.Configuration));

// Validation error keys use the JSON property names (salePrice), not the C# ones (SalePrice)
builder.Services.AddControllers(options =>
        options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()))
    // Enums travel by name ("Inbound"), so the frontend does not depend on their numbers
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddDbContext<MarketAppDbContext>(options => options
    .UseSqlite(builder.Configuration.GetConnectionString("MarketApp"))
    .EnableSensitiveDataLogging());
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IInventoryMovementService, InventoryMovementService>();
builder.Services.AddScoped<ISaleService, SaleService>();
builder.Services.AddScoped<IOpeningBalanceService, OpeningBalanceService>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.MigrateDatabase();

app.UseSerilogRequestLogging();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthorization();

app.MapControllers();

app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

if (app.Environment.IsProduction())
{
    app.Lifetime.ApplicationStarted.Register(() => OpenBrowser(appUrl));
}

app.Run();

static void OpenBrowser(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
