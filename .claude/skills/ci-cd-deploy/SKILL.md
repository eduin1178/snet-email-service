---
name: ci-cd-deploy
description: Estándar de CI/CD con GitHub Actions (build, tests, escaneo de vulnerabilidades, CodeQL), imágenes en GHCR y despliegue en Dokploy con MigrationService previo. Úsala al crear o cambiar workflows, Dockerfiles o el proceso de despliegue.
---

# CI/CD y despliegue

## Cuándo usarla
- Crear o modificar workflows en `.github/workflows/`.
- Cambiar cómo se construyen imágenes o se despliega en Dokploy.

## Reglas
1. **CI en cada PR y push a `main`** (`ci.yml`), jobs en paralelo:
   - Backend: `dotnet restore` → `dotnet build -c Release` (warnings = error) → `dotnet test` (Testcontainers usa el Docker del runner).
   - Frontend (`src/Web`): `npm ci` → `typecheck` → `lint` → `format:check` → `test` → `build`.
   - E2E: Playwright contra la app levantada (job separado, puede ir solo en `main`).
2. **Seguridad en cada PR** (bloquea si hay hallazgos altos/críticos):
   - `dotnet list package --vulnerable --include-transitive` (falla si hay resultados).
   - `npm audit --audit-level=high` en `src/Web`.
   - CodeQL (`github/codeql-action`) para `csharp` y `javascript-typescript`.
3. **Imágenes** (`release.yml`, en push a `main` o tag): `api`, `worker` y `migrations` construidas con el SDK de .NET (`dotnet publish /t:PublishContainer`) o Dockerfile; la SPA se incluye en la imagen de `api` (wwwroot). Push a `ghcr.io/<owner>/<repo>-<servicio>` con tags `sha-<commit>` y `latest` del canal.
4. Autenticación a GHCR con `GITHUB_TOKEN` (`permissions: packages: write`).
5. **Despliegue**: el workflow llama al webhook de Dokploy (URL en secret `DOKPLOY_WEBHOOK_URL`). En Dokploy, `migrations` corre como contenedor de un solo uso antes de `api` y `worker`; si falla, no se despliega.
6. Contenedores sin root, con health checks (`/health`) y variables de entorno/secrets definidos en Dokploy.
7. Acciones fijadas por versión mayor o SHA; `permissions` mínimos por workflow.
8. Caché de NuGet y npm en CI.

## Ejemplo
```yaml
jobs:
  backend:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with: { global-json-file: global.json }
      - run: dotnet build -c Release
      - run: dotnet test -c Release --no-build
      - name: Vulnerable packages
        run: |
          dotnet list package --vulnerable --include-transitive | tee vuln.txt
          ! grep -q "has the following vulnerable packages" vuln.txt
```

## Prohibido
- Secretos en el repositorio o en logs del workflow.
- Desplegar sin que CI y escaneos pasen.
- Aplicar migraciones desde Api/Worker.
- Tags de imagen mutables como única referencia del despliegue.

## Verificación
- PR en verde: build, tests, lint, escaneo de dependencias y CodeQL.
