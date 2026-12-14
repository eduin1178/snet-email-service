using Assembly = System.Reflection.Assembly;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ArchitectureTests;

// Reglas de dependencia entre proyectos (ver skill `architecture-tests`).
public sealed class HostDependencyTests
{
    private static readonly Assembly CoreAssembly = Assembly.Load("Core");
    private static readonly Assembly ApiAssembly = Assembly.Load("Api");
    private static readonly Assembly WorkerAssembly = Assembly.Load("Worker");

    private static readonly Architecture Architecture =
        new ArchLoader().LoadAssemblies(CoreAssembly, ApiAssembly, WorkerAssembly).Build();

    private static readonly IObjectProvider<IType> Core =
        Types().That().ResideInAssembly(CoreAssembly).As("Core");

    private static readonly IObjectProvider<IType> Hosts =
        Types().That().ResideInAssembly(ApiAssembly, WorkerAssembly).As("Hosts (Api, Worker)");

    [Fact]
    public void Core_ShouldNotDependOnHosts() =>
        Types().That().Are(Core).Should().NotDependOnAny(Hosts)
            .Because("los hosts solo componen; Core no conoce quién lo aloja")
            .Check(Architecture);

    [Fact]
    public void Api_ShouldNotDependOnWorker() =>
        Types().That().ResideInAssembly(ApiAssembly).Should()
            .NotDependOnAny(Types().That().ResideInAssembly(WorkerAssembly))
            .Because("Api y Worker son hosts independientes")
            .Check(Architecture);
}
