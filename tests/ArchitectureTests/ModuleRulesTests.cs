using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static ArchitectureTests.ArchitectureModel;

namespace ArchitectureTests;

// Reglas del monolito modular (ver skills `module-structure` y `architecture-tests`).
public sealed class ModuleRulesTests
{
    [Fact]
    public void Modules_AreDiscovered()
    {
        Modules.ShouldNotBeEmpty();
    }

    // Un módulo solo usa de otro lo que está en su Contracts/. Incluye sus eventos de dominio.
    [Fact]
    public void Modules_ShouldOnlyUseContractsOfOtherModules()
    {
        foreach (string module in Modules)
        {
            foreach (string other in Modules.Where(m => m != module))
            {
                Types().That().ResideInNamespaceOrBelow($"Core.Modules.{module}")
                    .Should().NotDependOnAny(Types().That()
                        .ResideInNamespaceOrBelow($"Core.Modules.{other}")
                        .And().DoNotResideInNamespaceOrBelow($"Core.Modules.{other}.Contracts"))
                    .Because($"{module} solo puede usar Core.Modules.{other}.Contracts")
                    .Check(Loaded);
            }
        }
    }

    [Fact]
    public void SharedKernel_ShouldNotDependOnModulesOrInfrastructure() =>
        Types().That().ResideInNamespaceOrBelow("Core.Shared")
            .Should().NotDependOnAny(Types().That()
                .ResideInNamespaceOrBelow("Core.Modules")
                .Or().ResideInNamespaceOrBelow("Core.Infrastructure"))
            .Because("el kernel compartido no conoce módulos ni infraestructura")
            .Check(Loaded);

    [Fact]
    public void Infrastructure_ShouldNotDependOnModules() =>
        Types().That().ResideInNamespaceOrBelow("Core.Infrastructure")
            .Should().NotDependOnAny(Types().That().ResideInNamespaceOrBelow("Core.Modules"))
            .Because("la infraestructura es transversal y no contiene negocio")
            .Check(Loaded);
}
