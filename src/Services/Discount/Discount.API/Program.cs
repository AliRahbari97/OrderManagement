using System.Text.Json.Serialization;
using BuildingBlocks.ServiceDefaults;
using Discount.API.Endpoints;
using Discount.API.ErrorHandling;
using Discount.Application;
using Discount.Infrastructure.Persistence;
using Discount.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults("discount");

builder.Services.AddDiscountApplication();
builder.Services.AddDiscountInfrastructure(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DiscountExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
	options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
	app.MapOpenApi();
	app.MapScalarApiReference();
}

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
	await app.Services.MigrateDiscountDatabaseAsync();

app.MapDiscountEndpoints();
app.MapServiceDefaults();

app.Run();
