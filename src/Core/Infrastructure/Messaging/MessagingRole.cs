namespace Core.Infrastructure.Messaging;

// Papel del host en la mensajería: define qué colas escucha y cómo corre Wolverine.
public enum MessagingRole
{
    // Publica mensajes y eventos a la cola `worker` (outbox); no escucha colas.
    Api = 0,

    // Escucha la cola `worker` y ejecuta los handlers.
    Worker = 1,

    // Solo provisiona el almacenamiento de Wolverine (MigrationService): sin agentes ni listeners.
    Migrations = 2,
}
