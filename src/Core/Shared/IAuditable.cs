namespace Core.Shared;

// Entidad con fechas y autor de creación y modificación. Los llena el AuditableInterceptor al guardar.
public interface IAuditable
{
    DateTimeOffset CreatedAt { get; }

    Guid? CreatedBy { get; }

    DateTimeOffset? UpdatedAt { get; }

    Guid? UpdatedBy { get; }

    void SetCreated(DateTimeOffset at, Guid? by);

    void SetUpdated(DateTimeOffset at, Guid? by);
}
