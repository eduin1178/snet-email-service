var builder = DistributedApplication.CreateBuilder(args);

// Target environment for `aspire publish` / `aspire deploy` (generates docker-compose.yaml).
builder.AddDockerComposeEnvironment("compose");

// Infraestructura (ver skill `aspire-infra`).
var postgres = builder.AddPostgres("postgres")
    .WithDataVolume()
    .WithPgAdmin();

var appDb = postgres.AddDatabase("appdb");

var redis = builder.AddRedis("redis")
    .WithDataVolume()
    .WithRedisInsight();

// Solo desarrollo: recibe los correos del proveedor SMTP. En producción se usa Amazon SES.
var mailpit = builder.AddMailPit("mailpit");

// Aplica las migraciones y termina; Api y Worker esperan a que finalice.
var migrations = builder.AddDotnetProject("migrations", "../MigrationService/MigrationService.csproj")
    .WithReference(appDb)
    .WaitFor(appDb);

var api = builder.AddDotnetProject("api", "../Api/Api.csproj")
    .WithReference(appDb)
    .WithReference(redis)
    .WaitFor(redis)
    .WaitForCompletion(migrations)
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();

builder.AddDotnetProject("worker", "../Worker/Worker.csproj")
    .WithReference(appDb)
    .WithReference(redis)
    .WithReference(mailpit)
    .WaitFor(redis)
    .WaitForCompletion(migrations)
    .WithHttpHealthCheck("/health");

var web = builder.AddViteApp("web", "../Web")
    .WithReference(api)
    .WaitFor(api);

// On publish, the Vite build output is copied into the Api's wwwroot,
// so the Api serves the React app (same model as the Visual Studio template).
api.PublishWithContainerFiles(web, "wwwroot");

builder.Build().Run();
