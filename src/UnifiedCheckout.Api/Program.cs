using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UnifiedCheckout.Api.Application;
using UnifiedCheckout.Api.Domain;
using UnifiedCheckout.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var useInMemory = builder.Configuration.GetValue<bool>("USE_INMEMORY_DB")
    || string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("DefaultConnection"));

builder.Services.AddDbContext<CheckoutDbContext>(options =>
{
    if (useInMemory)
    {
        options.UseInMemoryDatabase("UnifiedRetailCheckoutDb");
    }
    else
    {
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
    }
});

builder.Services.AddScoped<CheckoutService>();

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var (status, code, detail) = exception switch
        {
            EntityNotFoundException e => (StatusCodes.Status404NotFound, e.Code, e.Message),
            ConcurrencyConflictException e => (StatusCodes.Status409Conflict, e.Code, e.Message),
            InsufficientStockException e => (StatusCodes.Status409Conflict, e.Code, e.Message),
            ChannelUnavailableException e => (StatusCodes.Status400BadRequest, e.Code, e.Message),
            InvalidReturnException e => (StatusCodes.Status400BadRequest, e.Code, e.Message),
            ValidationDomainException e => (StatusCodes.Status400BadRequest, e.Code, e.Message),
            _ => (StatusCodes.Status500InternalServerError, "INTERNAL_ERROR", exception?.Message ?? "Unexpected error")
        };

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = code,
            Detail = detail
        });
    });
});

app.UseCors();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CheckoutDbContext>();
    db.Database.EnsureCreated();
    DbInitializer.Seed(db);
}

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "UnifiedCheckout.Api",
    database = useInMemory ? "InMemory" : "PostgreSQL"
}));

app.MapControllers();

app.Run();

public partial class Program;
