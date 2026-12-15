namespace Core.Shared;

// Evento de dominio: interno a un módulo. Lo publica Wolverine al guardar, en la misma transacción (outbox).
public interface IDomainEvent;
