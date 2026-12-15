---
name: file-storage
description: Almacenamiento de archivos con IFileStorage (S3 en producción, disco local en desarrollo), rutas por tenant y validación de subidas. Úsala al subir, leer o servir archivos.
---

# Almacenamiento de archivos

## Cuándo usarla
- Subir, descargar o borrar archivos (adjuntos, imágenes, importaciones, exportaciones).
- Generar enlaces de descarga temporales.

## Reglas
1. Usa solo `IFileStorage` (`Core.Infrastructure.Storage`). Implementaciones: `S3FileStorage` (producción) y `LocalFileStorage` (desarrollo), elegidas por configuración.
2. Clave del objeto generada por el servidor: `"{tenantId}/{module}/{yyyy}/{MM}/{Guid.CreateVersion7()}{ext}"`. Nunca uses el nombre que envía el usuario como ruta.
3. Guarda en BD los metadatos (clave, nombre original, content type, tamaño, tenant). El nombre original solo para mostrar.
4. Valida en el servidor: tamaño máximo (Options), extensión y content type permitidos (lista blanca), y si aplica la firma del archivo.
5. Lectura en streaming (`OpenReadAsync`), sin cargar archivos grandes en memoria.
6. Descargas: URL prefirmada de corta duración o endpoint que verifica permiso y tenant antes de servir.
7. Al borrar la entidad, borra el objeto vía evento de dominio (no en la misma transacción).
8. Bucket privado; nada público por defecto.

## Ejemplo
```csharp
public interface IFileStorage
{
    Task<string> UploadAsync(string key, Stream content, string contentType, CancellationToken ct);
    Task<Stream> OpenReadAsync(string key, CancellationToken ct);
    Task DeleteAsync(string key, CancellationToken ct);
    Task<Uri> GetDownloadUrlAsync(string key, TimeSpan expiresIn, CancellationToken ct);
}

// En un handler
var key = $"{tenant.TenantId}/projects/{clock.GetUtcNow():yyyy}/{clock.GetUtcNow():MM}/{Guid.CreateVersion7()}.pdf";
await storage.UploadAsync(key, request.File.OpenReadStream(), "application/pdf", ct);
```

## Prohibido
- Usar el nombre de archivo del cliente en la ruta (path traversal).
- Archivos en la base de datos (`bytea`) salvo casos mínimos justificados.
- Buckets o URLs públicas permanentes.
- SDK de AWS directo fuera de `S3FileStorage`.

## Verificación
- Test de integración con `LocalFileStorage`: subida válida, tipo no permitido (400), tamaño excedido (400), acceso de otro tenant (404).
