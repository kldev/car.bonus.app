using Calculations.Api.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddPersistence();

var app = builder.Build();

await app.PrepareDatabaseAsync();

await app.RunAsync();
