using ApexPost.Web.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ApexPost.UnitTests.CounterPlatform;

/// <summary>
/// SEC-06 (Week 6): the demo staff accounts, whose passwords are published in README.md, are seeded only in
/// Development, whatever Database:SeedOnStartup says.
/// </summary>
public sealed class DatabaseSeedingTests
{
    private static IConfiguration SeedOnStartup(bool value) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["Database:SeedOnStartup"] = value.ToString() })
        .Build();

    private static IHostEnvironment Environment(string name) =>
        Mock.Of<IHostEnvironment>(environment => environment.EnvironmentName == name);

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData("Testing")]
    public async Task StartAsync_SeedOnStartupOutsideDevelopment_NeverOpensAScope(string environmentName)
    {
        // Arrange
        var scopes = new Mock<IServiceScopeFactory>(MockBehavior.Strict);
        var service = new DatabaseSeedingHostedService(scopes.Object, SeedOnStartup(true), Environment(environmentName), NullLogger<DatabaseSeedingHostedService>.Instance);

        // Act
        await service.StartAsync(CancellationToken.None);

        // Assert
        scopes.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task StartAsync_SeedOnStartupInDevelopment_RunsTheSeeder()
    {
        // Arrange
        var provider = new Mock<IServiceProvider>();
        var scope = Mock.Of<IServiceScope>(created => created.ServiceProvider == provider.Object);
        var scopes = new Mock<IServiceScopeFactory>();
        scopes.Setup(factory => factory.CreateScope()).Returns(scope);
        var service = new DatabaseSeedingHostedService(scopes.Object, SeedOnStartup(true), Environment(Environments.Development), NullLogger<DatabaseSeedingHostedService>.Instance);

        // Act
        await service.StartAsync(CancellationToken.None);

        // Assert
        scopes.Verify(factory => factory.CreateScope(), Times.Once);
        provider.Verify(services => services.GetService(typeof(ApexPost.Infrastructure.Persistence.DatabaseSeeder)), Times.Once);
    }
}
