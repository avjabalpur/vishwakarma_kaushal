using NetArchTest.Rules;

namespace VishwakarmaKaushal.ArchitectureTests;

/// <summary>Enforces the Clean Architecture dependency rule: dependencies point inward only.</summary>
public sealed class LayerDependencyTests
{
    private const string Domain = "VishwakarmaKaushal.Domain";
    private const string Application = "VishwakarmaKaushal.Application";
    private const string Infrastructure = "VishwakarmaKaushal.Infrastructure";
    private const string Api = "VishwakarmaKaushal.Api";

    private static readonly System.Reflection.Assembly DomainAssembly = typeof(Domain.Common.Result).Assembly;
    private static readonly System.Reflection.Assembly ApplicationAssembly = typeof(Application.DependencyInjection).Assembly;

    [Fact]
    public void Domain_depends_on_nothing_outside_itself()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(Application, Infrastructure, Api,
                "Microsoft.AspNetCore", "Microsoft.Extensions", "Npgsql", "Dapper", "FluentMigrator")
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Fact]
    public void Application_does_not_depend_on_infrastructure_web_or_database()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(Infrastructure, Api,
                "Microsoft.AspNetCore", "Npgsql", "Dapper", "FluentMigrator")
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Fact]
    public void Infrastructure_does_not_depend_on_the_api()
    {
        var result = Types.InAssembly(typeof(Infrastructure.DependencyInjection).Assembly)
            .ShouldNot()
            .HaveDependencyOn(Api)
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    private static string Describe(NetArchTest.Rules.TestResult result) =>
        "Types breaking the dependency rule: " + string.Join(", ", result.FailingTypeNames ?? []);
}
