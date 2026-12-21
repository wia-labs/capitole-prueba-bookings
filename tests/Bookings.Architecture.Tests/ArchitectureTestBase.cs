using System.Reflection;
using NetArchTest.Rules;

namespace Bookings.Architecture.Tests;

public abstract class ArchitectureTestBase
{
    protected const string DomainNamespace = "Bookings.Domain";
    protected const string ApplicationNamespace = "Bookings.Application";
    protected const string InfrastructureNamespace = "Bookings.Infrastructure";
    protected const string ApiNamespace = "Bookings.Api";
    protected const string ContractsNamespace = "Bookings.Contracts";
    protected const string WorkerNamespace = "Bookings.Notifications.Worker";

    // Paquetes de infraestructura que los proyectos internos no deben usar.
    protected static readonly string[] InfrastructurePackages =
    [
        "Microsoft.EntityFrameworkCore",
        "Npgsql",
        "RabbitMQ",
        "MassTransit",
        "Microsoft.AspNetCore",
    ];

    protected static readonly Assembly DomainAssembly = Assembly.Load(DomainNamespace);
    protected static readonly Assembly ApplicationAssembly = Assembly.Load(ApplicationNamespace);
    protected static readonly Assembly InfrastructureAssembly = Assembly.Load(InfrastructureNamespace);
    protected static readonly Assembly ApiAssembly = Assembly.Load(ApiNamespace);
    protected static readonly Assembly ContractsAssembly = Assembly.Load(ContractsNamespace);
    protected static readonly Assembly WorkerAssembly = Assembly.Load(WorkerNamespace);

    protected static void AssertNoDependencies(Assembly assembly, params string[] forbidden)
    {
        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"{assembly.GetName().Name} no debe depender de [{string.Join(", ", forbidden)}]. " +
            $"Infractores: {FormatFailingTypes(result)}");
    }

    protected static string FormatFailingTypes(TestResult result) =>
        result.FailingTypeNames is null ? "ninguno" : string.Join(", ", result.FailingTypeNames);
}
