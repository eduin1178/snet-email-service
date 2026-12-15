using Core.Infrastructure.Messaging;
using Core.Infrastructure.Persistence;

// Host de un solo uso: migra la base, provisiona la mensajería y termina. Api y Worker esperan a que finalice.
var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.AddPersistence();

// El orden importa: las migraciones (que crean la base) y la provisión de Wolverine corren antes de que
// arranque el runtime de Wolverine, que valida el almacenamiento.
builder.AddDatabaseMigration();
builder.AddMessaging(MessagingRole.Migrations);

var host = builder.Build();
host.Run();
