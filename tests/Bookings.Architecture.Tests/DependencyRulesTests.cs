using NetArchTest.Rules;

namespace Bookings.Architecture.Tests;

public class DependencyRulesTests : ArchitectureTestBase
{
    [Fact]
    public void Domain_NoReferenciaOtrosProyectos()
    {
        AssertNoDependencies(
            DomainAssembly,
            ApplicationNamespace,
            InfrastructureNamespace,
            ApiNamespace,
            ContractsNamespace,
            WorkerNamespace);
    }

    [Fact]
    public void Domain_NoUsaPaquetesDeInfraestructura()
    {
        AssertNoDependencies(
            DomainAssembly,
            [.. InfrastructurePackages, "MediatR", "Mediator", "FluentValidation", "Microsoft.Extensions"]);
    }

    // Contracts se permite porque un handler de eventos de dominio traduce a eventos de integración (AGENTS.md 6.2).
    [Fact]
    public void Application_SoloDependeDeDomain()
    {
        AssertNoDependencies(
            ApplicationAssembly,
            [InfrastructureNamespace, ApiNamespace, WorkerNamespace, .. InfrastructurePackages]);
    }

    [Fact]
    public void Infrastructure_NoDependeDeApiNiWorker()
    {
        AssertNoDependencies(InfrastructureAssembly, ApiNamespace, WorkerNamespace);
    }

    [Fact]
    public void Api_NoDependeDelWorker()
    {
        AssertNoDependencies(ApiAssembly, WorkerNamespace);
    }

    [Fact]
    public void Api_ControllersSonFinos_NoUsanDominioNiInfraestructura()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespace($"{ApiNamespace}.Controllers")
            .ShouldNot()
            .HaveDependencyOnAny(DomainNamespace, InfrastructureNamespace)
            .GetResult();

        Assert.True(result.IsSuccessful, $"Controllers con dependencias prohibidas: {FormatFailingTypes(result)}");
    }

    [Fact]
    public void Contracts_NoDependeDeNingunProyectoDeLaSolucion()
    {
        AssertNoDependencies(
            ContractsAssembly,
            DomainNamespace,
            ApplicationNamespace,
            InfrastructureNamespace,
            ApiNamespace,
            WorkerNamespace);
    }

    [Fact]
    public void Worker_SoloDependeDeContracts()
    {
        AssertNoDependencies(
            WorkerAssembly,
            DomainNamespace,
            ApplicationNamespace,
            InfrastructureNamespace,
            ApiNamespace);
    }
}
