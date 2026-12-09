using System.Reflection;
using NetArchTest.Rules;

namespace PropertyManagement.Tests.Architecture;

public class LayerDependencyTests
{
  private const string _applicationNamespace = "PropertyManagement.Backend.Application";
  private const string _infrastructureNamespace = "PropertyManagement.Backend.Infrastructure";
  private const string _apiNamespace = "PropertyManagement.Backend.Api";
  private const string _efCoreNamespace = "Microsoft.EntityFrameworkCore";
  private static readonly Assembly _domainAssembly = typeof(Backend.Domain.AssemblyReference)
    .Assembly;
  private static readonly Assembly _infrastructureAssembly = typeof(Backend.Infrastructure.AssemblyReference)
    .Assembly;
  private static readonly Assembly _applicationAssembly = typeof(Backend.Application.AssemblyReference)
    .Assembly;

  private static void AssertNoViolations(TestResult result, string layer)
    => Assert.True
    (
      result.IsSuccessful,
      $"{layer} types with forbidden dependencies: {string.Join(", ", result.FailingTypeNames ?? [])}"
    );

  [Fact]
  public void Domain_ShouldNotDependOn_OtherLayers()
  {
    TestResult result = Types.InAssembly(_domainAssembly)
      .ShouldNot()
      .HaveDependencyOnAny
      (
        _applicationNamespace,
        _infrastructureNamespace,
        _apiNamespace
      )
      .GetResult();

    AssertNoViolations(result, "Domain");
  }

  [Fact]
  public void Domain_ShouldNotDependOn_EFCore()
  {
    TestResult result = Types.InAssembly(_domainAssembly)
      .ShouldNot()
      .HaveDependencyOn(_efCoreNamespace)
      .GetResult();

    AssertNoViolations(result, "Domain");
  }

  [Fact]
  public void Infrastructure_ShouldNotDependOn_Api()
  {
    TestResult result = Types.InAssembly(_infrastructureAssembly)
      .ShouldNot()
      .HaveDependencyOn(_apiNamespace)
      .GetResult();

    AssertNoViolations(result, "Infrastructure");
  }

  [Fact]
  public void Application_ShouldNotDependOn_Infrastructure_Api()
  {
    TestResult result = Types.InAssembly(_applicationAssembly)
      .ShouldNot()
      .HaveDependencyOnAny(_infrastructureNamespace, _apiNamespace)
      .GetResult();

    AssertNoViolations(result, "Application");
  }
}
