namespace Core.Shared.Http;

// Nombres de esquema OpenAPI únicos y legibles para Orval:
//   CreateNote.Request          → CreateNoteRequest
//   CursorPage<ListNotes.Item>  → CursorPageOfListNotesItem
internal static class SchemaNames
{
    public static string For(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        if (Nullable.GetUnderlyingType(type) is { } underlying)
        {
            return For(underlying);
        }

        string name = type.IsGenericType ? type.Name[..type.Name.IndexOf('`', StringComparison.Ordinal)] : type.Name;
        if (type.IsGenericType)
        {
            name += "Of" + string.Concat(type.GetGenericArguments().Select(For));
        }

        return type.IsNested && type.DeclaringType is { } declaring ? For(declaring) + name : name;
    }
}
