using ArchUnitNET.xUnitV3;
using Core.Shared;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static ArchitectureTests.ArchitectureModel;

namespace ArchitectureTests;

// Lo interno de un módulo no se expone (ver skills `domain-entities`, `use-cases` y `persistence`).
public sealed class EncapsulationTests
{
    [Fact]
    public void Entities_ShouldBeInternal() =>
        Classes().That().ResideInNamespaceOrBelow("Core.Modules").And().AreAssignableTo(typeof(Entity))
            .Should().NotBePublic()
            .Because("las entidades no salen del módulo; se exponen Responses o contratos")
            .Check(Loaded);

    [Fact]
    public void EntityConfigurations_ShouldBeInternal() =>
        Classes().That().ResideInNamespaceOrBelow("Core.Modules")
            .And().ImplementInterface(typeof(IEntityTypeConfiguration<>))
            .Should().NotBePublic()
            .Because("la configuración de EF Core es un detalle del módulo")
            .Check(Loaded);

    [Fact]
    public void Validators_ShouldBeInternal() =>
        Classes().That().ResideInNamespaceOrBelow("Core.Modules").And().AreAssignableTo(typeof(AbstractValidator<>))
            .Should().NotBePublic()
            .Because("los validadores son parte del caso de uso")
            .Check(Loaded);

    // Handler de un caso de uso (anidado): lo invoca el endpoint, no es parte de la API pública.
    [Fact]
    public void UseCaseHandlers_ShouldBeInternal() =>
        Classes().That().ResideInNamespaceOrBelow("Core.Modules").And().AreNested()
            .And().HaveName("Handler")
            .Should().NotBePublic()
            .Because("el handler de un caso de uso solo lo usa su endpoint")
            .Check(Loaded);

    // Excepción documentada: Wolverine solo descubre y genera código para handlers de mensajes públicos.
    [Fact]
    public void MessageHandlers_ShouldBePublic() =>
        Classes().That().ResideInNamespaceOrBelow("Core.Modules").And().AreNotNested()
            .And().HaveNameEndingWith("Handler")
            .Should().BePublic()
            .Because("Wolverine solo descubre handlers públicos; uno interno nunca se ejecutaría")
            .Check(Loaded);
}
