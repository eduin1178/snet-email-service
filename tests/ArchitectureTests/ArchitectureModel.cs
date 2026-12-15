using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using Assembly = System.Reflection.Assembly;

namespace ArchitectureTests;

// Modelo de arquitectura compartido por todas las reglas: se carga una sola vez.
internal static class ArchitectureModel
{
    public static readonly Assembly CoreAssembly = Assembly.Load("Core");
    public static readonly Assembly ApiAssembly = Assembly.Load("Api");
    public static readonly Assembly WorkerAssembly = Assembly.Load("Worker");
    public static readonly Assembly MigrationServiceAssembly = Assembly.Load("MigrationService");

    public static readonly Architecture Loaded = new ArchLoader()
        .LoadAssemblies(CoreAssembly, ApiAssembly, WorkerAssembly, MigrationServiceAssembly)
        .Build();

    // Módulos descubiertos por namespace: Core.Modules.<Module>.
    public static IReadOnlyList<string> Modules { get; } = CoreAssembly.GetTypes()
        .Select(t => t.Namespace)
        .OfType<string>()
        .Where(ns => ns.StartsWith("Core.Modules.", StringComparison.Ordinal))
        .Select(ns => ns.Split('.')[2])
        .Distinct(StringComparer.Ordinal)
        .Order(StringComparer.Ordinal)
        .ToList();
}
