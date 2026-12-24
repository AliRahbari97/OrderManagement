using BuildingBlocks.ServiceDefaults;
using Ordering.API.Endpoints;
using Ordering.API.ErrorHandling;
using Ordering.Application;
using Ordering.Infrastructure.Persistence;
using Ordering.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults("ordering");

builder.Services.AddOrderingApplication();
builder.Services.AddOrderingInfrastructure(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<OrderingExceptionHandler>();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
	app.MapOpenApi();
	app.MapScalarApiReference();
}

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
	await app.Services.MigrateOrderingDatabaseAsync();

app.MapOrderEndpoints();
app.MapServiceDefaults();

app.Run();
