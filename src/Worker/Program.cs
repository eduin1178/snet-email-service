using Core.Infrastructure.Messaging;
using Core.Infrastructure.Persistence;
using Core.Modules.Samples;
using Core.Shared;
using JasperFx;

// Host delgado de Wolverine: solo composición. La lógica vive en Core (ver skill `background-messaging`).
var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddPersistence();
builder.AddMessaging(MessagingRole.Worker);
builder.AddModules(
    new SamplesModule());

var app = builder.Build();

app.MapDefaultEndpoints();

// RunJasperFxCommands permite además `codegen write` para regenerar el código de los handlers.
return await app.RunJasperFxCommands(args);
