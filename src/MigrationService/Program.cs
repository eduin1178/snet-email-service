using Core.Infrastructure.Persistence;
using MigrationService;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.AddPersistence();
builder.Services.AddHostedService<MigrationWorker>();

var host = builder.Build();
host.Run();
