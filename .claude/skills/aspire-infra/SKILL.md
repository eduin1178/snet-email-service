---
name: aspire-infra
description: Orquestación local con .NET Aspire (AppHost: postgres, redis, mailpit, migrations, api, worker, web) e integraciones cliente. Úsala al agregar un recurso de infraestructura o un servicio al entorno de desarrollo.
---

# Infraestructura con Aspire

## Cuándo usarla
- Agregar o cambiar un recurso (base de datos, caché, contenedor auxiliar).
- Agregar un proyecto nuevo al AppHost o cambiar dependencias de arranque.

## Reglas
1. Todo recurso de desarrollo se declara en `src/AppHost/AppHost.cs`. Nombres fijos: `postgres`, `appdb`, `redis`, `mailpit`, `migrations`, `api`, `worker`, `web`.
2. Contenedores con datos usan `WithDataVolume()` y versión de imagen fija (`WithImageTag`).
3. Herramientas de inspección solo en desarrollo: `WithPgAdmin()`, `WithRedisInsight()`.
4. Los servicios reciben conexiones con `WithReference(...)` y esperan con `WaitFor(...)`. Api y Worker esperan las migraciones con `WaitForCompletion(migrations)`.
5. Los proyectos consumen recursos con las **integraciones cliente** de Aspire (`AddNpgsqlDbContext`, `AddRedisClient`...) usando el mismo nombre del recurso.
6. Todos los hosts llaman `builder.AddServiceDefaults()` (OpenTelemetry, health checks, resiliencia) y `app.MapDefaultEndpoints()` si son web.
7. Servicios de nube sin emulador libre se sustituyen localmente: SMTP → Mailpit, S3 → disco local, SQS → colas de PostgreSQL. La selección se hace por configuración, no con `if (IsDevelopment)` en negocio.
8. Parámetros secretos con `builder.AddParameter("name", secret: true)`.
9. El AppHost también genera el despliegue (`aspire publish` con Docker Compose); mantenlo coherente con producción.

## Ejemplo
```csharp
var postgres = builder.AddPostgres("postgres").WithImageTag("17").WithDataVolume().WithPgAdmin();
var appdb = postgres.AddDatabase("appdb");
var redis = builder.AddRedis("redis").WithDataVolume().WithRedisInsight();

var migrations = builder.AddDotnetProject("migrations", "../MigrationService/MigrationService.csproj")
    .WithReference(appdb).WaitFor(appdb);

var api = builder.AddDotnetProject("api", "../Api/Api.csproj")
    .WithReference(appdb).WithReference(redis)
    .WaitForCompletion(migrations).WaitFor(redis)
    .WithHttpHealthCheck("/health").WithExternalHttpEndpoints();

builder.AddDotnetProject("worker", "../Worker/Worker.csproj")
    .WithReference(appdb).WithReference(redis)
    .WaitForCompletion(migrations);
```

## Prohibido
- Cadenas de conexión hardcodeadas en appsettings para recursos de Aspire.
- `docker run` manual o compose paralelo para desarrollo.
- Imágenes con tag `latest`.
- Lógica de negocio dependiente del entorno.

## Verificación
- `aspire run` levanta todos los recursos en estado saludable.
