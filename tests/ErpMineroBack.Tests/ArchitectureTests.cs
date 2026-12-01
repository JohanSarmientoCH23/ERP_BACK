using System.Xml.Linq;
using ErpMinero.Application.Common.Interfaces;
using ErpMinero.Domain.Common;
using ErpMinero.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace ErpMineroBack.Tests;

public sealed class ArchitectureTests
{
    private static readonly System.Reflection.Assembly DomainAssembly = typeof(Entity).Assembly;
    private static readonly System.Reflection.Assembly ApplicationAssembly = typeof(IUnitOfWork).Assembly;
    private static readonly System.Reflection.Assembly InfrastructureAssembly = typeof(AppDbContext).Assembly;
    private static readonly System.Reflection.Assembly ApiAssembly = typeof(Program).Assembly;

    [Fact]
    public void Domain_ShouldNotDependOnOtherLayers()
    {
        var referencedNames = DomainAssembly.GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.DoesNotContain("ErpMinero.Application", referencedNames);
        Assert.DoesNotContain("ErpMinero.Infrastructure", referencedNames);
        Assert.DoesNotContain("ErpMinero.Api", referencedNames);
    }

    [Fact]
    public void DomainCsproj_ShouldHaveZeroNuGetPackageReferences()
    {
        var domainCsprojPath = FindRepoFile("Domain", "Domain.csproj");
        var doc = XDocument.Load(domainCsprojPath);
        var packageRefs = doc.Descendants("PackageReference").ToList();

        Assert.Empty(packageRefs);
    }

    [Fact]
    public void Application_ShouldNotDependOnInfrastructureOrApi()
    {
        var referencedNames = ApplicationAssembly.GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.Contains("ErpMinero.Domain", referencedNames);
        Assert.DoesNotContain("ErpMinero.Infrastructure", referencedNames);
        Assert.DoesNotContain("ErpMinero.Api", referencedNames);
    }

    [Fact]
    public void Infrastructure_ShouldNotDependOnApi()
    {
        var referencedNames = InfrastructureAssembly.GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.DoesNotContain("ErpMinero.Api", referencedNames);
    }

    [Fact]
    public void Solution_ShouldProhibitMediatR()
    {
        var assemblies = new[] { DomainAssembly, ApplicationAssembly, InfrastructureAssembly, ApiAssembly };

        foreach (var assembly in assemblies)
        {
            var mediatrRefs = assembly.GetReferencedAssemblies()
                .Where(r => r.Name is not null && r.Name.StartsWith("MediatR", StringComparison.OrdinalIgnoreCase))
                .ToList();

            Assert.Empty(mediatrRefs);
        }
    }

    [Fact]
    public void Controllers_ShouldNotInjectUnitOfWorkDbContextOrRepositories()
    {
        var controllerTypes = ApiAssembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
            .ToList();

        Assert.NotEmpty(controllerTypes);

        foreach (var controller in controllerTypes)
        {
            var ctorParams = controller.GetConstructors()
                .SelectMany(c => c.GetParameters())
                .Select(p => p.ParameterType)
                .ToList();

            foreach (var paramType in ctorParams)
            {
                Assert.NotEqual(typeof(IUnitOfWork), paramType);
                Assert.NotEqual(typeof(AppDbContext), paramType);
                Assert.False(
                    paramType.Name.EndsWith("Repository", StringComparison.Ordinal),
                    $"Controller {controller.Name} must not inject repository {paramType.Name}.");
            }
        }
    }

    private static string FindRepoFile(params string[] relativeSegments)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ErpMineroBack.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return Path.Combine([directory.FullName, .. relativeSegments]);
    }
}
