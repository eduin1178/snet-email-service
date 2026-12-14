var builder = DistributedApplication.CreateBuilder(args);

// Target environment for `aspire publish` / `aspire deploy` (generates docker-compose.yaml).
builder.AddDockerComposeEnvironment("compose");

var api = builder.AddDotnetProject("api", "../Api/Api.csproj")
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();

var web = builder.AddViteApp("web", "../Web")
    .WithReference(api)
    .WaitFor(api);

// On publish, the Vite build output is copied into the Api's wwwroot,
// so the Api serves the React app (same model as the Visual Studio template).
api.PublishWithContainerFiles(web, "wwwroot");

builder.Build().Run();
