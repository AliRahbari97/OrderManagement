using BuildingBlocks.ServiceDefaults;
using Accounting.API.Endpoints;
using Accounting.API.ErrorHandling;
using Accounting.Application;
using Accounting.Infrastructure.Persistence;
using Accounting.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults("accounting");

builder.Services.AddAccountingApplication();
builder.Services.AddAccountingInfrastructure(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AccountingExceptionHandler>();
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
	await app.Services.MigrateAccountingDatabaseAsync();

app.MapAccountingEndpoints();
app.MapServiceDefaults();

app.Run();
