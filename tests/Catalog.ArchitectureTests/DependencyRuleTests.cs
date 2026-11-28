using Catalog.Application;
using Catalog.Domain.Catalog;
using NetArchTest.Rules;

namespace Catalog.ArchitectureTests;

public class DependencyRuleTests
{
    [Fact]
    public void Domain_does_not_depend_on_application_infrastructure_or_api()
    {
        var result = Types.InAssembly(typeof(Product).Assembly)
            .Should()
            .NotHaveDependencyOnAny("Catalog.Application", "Catalog.Infrastructure", "Catalog.Api")
            .GetResult();

        Assert.True(result.IsSuccessful, Format(result));
    }

    [Fact]
    public void Application_does_not_depend_on_infrastructure_or_api()
    {
        var result = Types.InAssembly(typeof(DependencyInjection).Assembly)
            .Should()
            .NotHaveDependencyOnAny("Catalog.Infrastructure", "Catalog.Api")
            .GetResult();

        Assert.True(result.IsSuccessful, Format(result));
    }

    private static string Format(TestResult result) =>
        result.FailingTypes is null ? "Dependency rule failed." : string.Join(", ", result.FailingTypes.Select(type => type.FullName));
}
