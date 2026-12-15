namespace Core.Shared;

// Categoría de un error de negocio. Determina el código HTTP con el que se responde (ver ResultHttpExtensions).
public enum ErrorType
{
    Failure = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Forbidden = 4,
    Unauthorized = 5,
}
