using Core.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();
builder.AddPersistence();

// Add services to the container.
builder.Services.AddProblemDetails();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// Los módulos registran sus endpoints bajo /api/v1 (ver skill `module-structure`).
var api = app.MapGroup("/api");

// Unknown /api routes return 404 instead of falling through to the SPA.
api.MapFallback(() => Results.NotFound());

app.MapDefaultEndpoints();

// Serves the React build (copied into wwwroot on publish).
app.UseFileServer();

// Client-side routing (TanStack Router): unknown non-API routes return index.html.
app.MapFallbackToFile("index.html");

app.Run();
