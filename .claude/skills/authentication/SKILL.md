---
name: authentication
description: Autenticación con ASP.NET Core Identity (cookies para la SPA), API keys para integraciones y OpenIddict como servidor OAuth 2.1 (PKCE, iss, CIMD) para clientes MCP. Úsala al tocar login, sesiones, API keys, tokens o el flujo OAuth.
---

# Autenticación

## Cuándo usarla
- Login, logout, registro, recuperación de contraseña, MFA.
- Crear, rotar o validar API keys.
- Configurar o extender OpenIddict (flujo authorization code, CIMD, consentimiento).

## Reglas
1. **Tres esquemas**, seleccionados por policy scheme según la petición:
   - Cookie de Identity → SPA (mismo origen). `HttpOnly`, `Secure`, `SameSite=Lax`, expiración deslizante.
   - API key → header `Authorization: Bearer <key>` con prefijo reconocible (`sk_...`); para integraciones y agentes.
   - Token OpenIddict (validación local) → clientes OAuth (MCP).
2. Usuario global (Identity); la pertenencia a tenants es una **membresía** con rol. Tras el login el usuario elige tenant activo; la Api verifica la membresía y reemite la cookie con claims `tenant_id` y `permission` (ver `authorization`).
3. API keys: se muestran una sola vez; en BD solo el **hash** (SHA-256) + prefijo para identificarla. Comparación en tiempo constante. Pertenecen a un tenant, tienen permisos propios, expiración opcional y se pueden revocar.
4. OpenIddict sobre el mismo `AppDbContext`: authorization code + `RequireProofKeyForCodeExchange()`, endpoints con passthrough para que la SPA muestre login, selección de tenant y consentimiento. Scopes: `mcp:read`, `mcp:write`, `mcp:send`.
5. CIMD (client_id = URL de metadatos): se resuelve en un handler propio de OpenIddict que descarga el documento con protección SSRF (solo https, sin IPs privadas/metadata, timeout y tamaño máximo), lo cachea y valida `redirect_uris` exactas. No implementar DCR salvo decisión explícita.
6. Antiforgery en endpoints que mutan estado autenticados con cookie.
7. Rate limiting en login, recuperación de contraseña y endpoint de token.
8. Todo evento de autenticación se audita como evento de seguridad (ver `auditing`).

## Ejemplo
```csharp
services.AddOpenIddict()
    .AddCore(o => o.UseEntityFrameworkCore().UseDbContext<AppDbContext>())
    .AddServer(o =>
    {
        o.SetAuthorizationEndpointUris("/connect/authorize").SetTokenEndpointUris("/connect/token");
        o.AllowAuthorizationCodeFlow().AllowRefreshTokenFlow();
        o.RequireProofKeyForCodeExchange();
        o.RegisterScopes("mcp:read", "mcp:write", "mcp:send");
        o.UseAspNetCore().EnableAuthorizationEndpointPassthrough();
    })
    .AddValidation(o => { o.UseLocalServer(); o.UseAspNetCore(); });
```

## Prohibido
- Guardar API keys, tokens o secretos en texto plano o en logs.
- JWT propios emitidos a mano.
- Tokens en `localStorage` en la SPA (la SPA usa solo la cookie).
- Reenviar el token recibido a servicios externos (token passthrough).
- Certificados de desarrollo de OpenIddict fuera de Development.

## Verificación
- Tests: login válido/ inválido (auditado), API key revocada → 401, cambio de tenant sin membresía → 403, flujo OAuth con PKCE.
- `security-audit` sobre cualquier cambio en esta área.
