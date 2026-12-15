using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.xUnitV3;
using Core.Infrastructure.Persistence;
using Core.Shared;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static ArchitectureTests.ArchitectureModel;

namespace ArchitectureTests;

// Reglas de dependencia entre proyectos (ver skill `architecture-tests`).
public sealed class HostDependencyTests
{
    private static readonly IObjectProvider<IType> Core =
        Types().That().ResideInAssembly(CoreAssembly).As("Core");

    private static readonly IObjectProvider<IType> Hosts =
        Types().That().ResideInAssembly(ApiAssembly, WorkerAssembly, MigrationServiceAssembly)
            .As("Hosts (Api, Worker, MigrationService)");

    [Fact]
    public void Core_ShouldNotDependOnHosts() =>
        Types().That().Are(Core).Should().NotDependOnAny(Hosts)
            .Because("los hosts solo componen; Core no conoce quién lo aloja")
            .Check(Loaded);

    [Fact]
    public void Api_ShouldNotDependOnWorker() =>
        Types().That().ResideInAssembly(ApiAssembly).Should()
            .NotDependOnAny(Types().That().ResideInAssembly(WorkerAssembly))
            .Because("Api y Worker son hosts independientes")
            .Check(Loaded);

    [Fact]
    public void Hosts_ShouldNotUseDbContextOrEntities() =>
        Types().That().Are(Hosts).Should()
            .NotDependOnAny(Types().That().AreAssignableTo(typeof(AppDbContext))
                .Or().AreAssignableTo(typeof(Entity)))
            .Because("los hosts no tienen lógica: el acceso a datos vive en Core")
            .Check(Loaded);
}
