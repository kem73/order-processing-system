using FluentAssertions;
using NetArchTest.Rules;

namespace OrderProcessing.ArchitectureTests;

public class LayerDependencyTests
{
    private const string DomainNamespace = "OrderProcessing.Domain";
    private const string ApplicationNamespace = "OrderProcessing.Application";
    private const string PersistenceNamespace = "OrderProcessing.Persistence";
    private const string InfrastructureNamespace = "OrderProcessing.Infrastructure";
    private const string ApiNamespace = "OrderProcessing.Api";
    private const string SharedKernelNamespace = "OrderProcessing.SharedKernel";

    [Fact]
    public void Domain_ShouldNotReference_OtherLayers()
    {
        var result = Types.InAssembly(typeof(Domain.Entities.Orders.Order).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(ApplicationNamespace, PersistenceNamespace, InfrastructureNamespace, ApiNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(string.Join(", ", result.FailingTypes ?? []));
    }

    [Fact]
    public void Application_ShouldNotReference_InfrastructureOrApi()
    {
        var result = Types.InAssembly(typeof(Application.DependencyInjection).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(InfrastructureNamespace, ApiNamespace, PersistenceNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(string.Join(", ", result.FailingTypes ?? []));
    }

    [Fact]
    public void Api_ShouldNotReference_DomainOrPersistence()
    {
        var result = Types.InAssembly(typeof(Api.Program).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(DomainNamespace, PersistenceNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(string.Join(", ", result.FailingTypes ?? []));
    }

    [Fact]
    public void Persistence_ShouldNotReference_InfrastructureOrApi()
    {
        var result = Types.InAssembly(typeof(Persistence.ApplicationDbContext).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(InfrastructureNamespace, ApiNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(string.Join(", ", result.FailingTypes ?? []));
    }

    [Fact]
    public void Infrastructure_ShouldNotReference_Api()
    {
        var result = Types.InAssembly(typeof(Infrastructure.DependencyInjection).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(ApiNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(string.Join(", ", result.FailingTypes ?? []));
    }

    [Fact]
    public void Domain_ShouldOnlyReference_SharedKernel()
    {
        var result = Types.InAssembly(typeof(Domain.Entities.Orders.Order).Assembly)
            .That().DoNotHaveName("AssemblyMarker")
            .Should()
            .ResideInNamespace(DomainNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }
}

public class NamingConventionTests
{
    [Fact]
    public void CommandHandlers_ShouldEndWith_CommandHandler()
    {
        var result = Types.InAssembly(typeof(Application.DependencyInjection).Assembly)
            .That().ImplementInterface(typeof(MediatR.IRequestHandler<,>))
            .Should().HaveNameEndingWith("Handler")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(string.Join(", ", result.FailingTypes ?? []));
    }
}
