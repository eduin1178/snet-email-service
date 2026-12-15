using Core.Shared;

namespace Core.Modules.Samples;

// Público porque Wolverine solo enruta y genera código para tipos públicos. Sigue siendo un evento interno
// del módulo: ningún otro módulo puede escucharlo (lo verifican los tests de arquitectura).
public sealed record NoteCreatedDomainEvent(Guid NoteId) : IDomainEvent;
