using Crosscutting.Api.Identity;
using Crosscutting.Api.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Crosscutting.Tests;

[TestClass]
public sealed class IdentityOptionsTests
{
    [TestMethod]
    public void Authentication_defaults_to_disabled_in_non_production()
    {
        var validator = new AuthenticationOptionsValidator(CreateServices("Development"));

        var result = validator.Validate(Options.DefaultName, new AuthenticationOptions());

        Assert.IsFalse(result.Failed);
    }

    [TestMethod]
    public void Authentication_fails_in_production_when_disabled_without_explicit_opt_out()
    {
        var validator = new AuthenticationOptionsValidator(CreateServices("Production"));

        var result = validator.Validate(Options.DefaultName, new AuthenticationOptions());

        Assert.IsTrue(result.Failed);
        StringAssert.Contains(result.Failures!.First(), "AllowDisabledInProduction");
    }

    [TestMethod]
    public void Authentication_allows_production_opt_out()
    {
        var validator = new AuthenticationOptionsValidator(CreateServices("Production"));

        var result = validator.Validate(Options.DefaultName, new AuthenticationOptions
        {
            AllowDisabledInProduction = true
        });

        Assert.IsFalse(result.Failed);
    }

    [TestMethod]
    public void Authentication_requires_authority_and_audience_when_enabled()
    {
        var validator = new AuthenticationOptionsValidator(CreateServices("Development"));

        var missingAuthority = validator.Validate(Options.DefaultName, new AuthenticationOptions
        {
            Enabled = true,
            Audience = "orders-api"
        });
        var missingAudience = validator.Validate(Options.DefaultName, new AuthenticationOptions
        {
            Enabled = true,
            Authority = "https://issuer.example.com"
        });

        Assert.IsTrue(missingAuthority.Failed);
        StringAssert.Contains(missingAuthority.Failures!.First(), "Authority");
        Assert.IsTrue(missingAudience.Failed);
        StringAssert.Contains(missingAudience.Failures!.First(), "Audience");
    }

    [TestMethod]
    public void Authentication_requires_absolute_http_authority()
    {
        var validator = new AuthenticationOptionsValidator(CreateServices("Development"));

        var result = validator.Validate(Options.DefaultName, new AuthenticationOptions
        {
            Enabled = true,
            Authority = "not-a-url",
            Audience = "orders-api"
        });

        Assert.IsTrue(result.Failed);
        StringAssert.Contains(result.Failures!.First(), "absolute");
    }

    [TestMethod]
    public void Authentication_accepts_enabled_valid_configuration()
    {
        var validator = new AuthenticationOptionsValidator(CreateServices("Development"));

        var result = validator.Validate(Options.DefaultName, new AuthenticationOptions
        {
            Enabled = true,
            Authority = "https://issuer.example.com",
            Audience = "orders-api"
        });

        Assert.IsFalse(result.Failed);
    }

    [TestMethod]
    public void Authentication_rejects_blank_claim_types()
    {
        var validator = new AuthenticationOptionsValidator(CreateServices("Development"));

        var result = validator.Validate(Options.DefaultName, new AuthenticationOptions
        {
            RoleClaimType = " ",
            NameClaimType = ""
        });

        Assert.IsTrue(result.Failed);
        Assert.AreEqual(2, result.Failures!.Count());
    }

    [TestMethod]
    public void Authorization_rejects_blank_permission_claim_type()
    {
        var result = new AuthorizationOptionsValidator().Validate(Options.DefaultName, new AuthorizationOptions
        {
            PermissionClaimType = " "
        });

        Assert.IsTrue(result.Failed);
        StringAssert.Contains(result.Failures!.First(), "PermissionClaimType");
    }

    [TestMethod]
    public void Authorization_requires_authentication_at_startup()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Crosscutting:Authorization:Enabled"] = "true"
            })
            .Build();
        var validator = new IdentityStartupValidator(configuration);

        var failed = validator.Validate(Options.DefaultName, new AuthenticationOptions { Enabled = false });
        var allowed = validator.Validate(Options.DefaultName, new AuthenticationOptions
        {
            Enabled = true,
            Authority = "https://issuer.example.com",
            Audience = "orders-api"
        });

        Assert.IsTrue(failed.Failed);
        StringAssert.Contains(failed.Failures!.First(), "Authorization");
        StringAssert.Contains(failed.Failures!.First(), "Authentication");
        Assert.IsFalse(allowed.Failed);
    }

    [TestMethod]
    public async Task Identity_startup_service_warns_when_capabilities_are_disabled()
    {
        var logger = new CollectingLogger<IdentityStartupService>();
        var service = new IdentityStartupService(
            Options.Create(new AuthenticationOptions()),
            Options.Create(new AuthorizationOptions()),
            logger);

        await service.StartAsync(CancellationToken.None);

        Assert.IsTrue(logger.Messages.Any(message => message.Contains("authentication", StringComparison.OrdinalIgnoreCase)));
        Assert.IsTrue(logger.Messages.Any(message => message.Contains("authorization", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public async Task Identity_startup_service_warns_only_about_disabled_authorization()
    {
        var logger = new CollectingLogger<IdentityStartupService>();
        var service = new IdentityStartupService(
            Options.Create(new AuthenticationOptions
            {
                Enabled = true,
                Authority = "https://issuer.example.com",
                Audience = "orders-api"
            }),
            Options.Create(new AuthorizationOptions()),
            logger);

        await service.StartAsync(CancellationToken.None);

        Assert.AreEqual(1, logger.Messages.Count);
        StringAssert.Contains(logger.Messages[0], "authorization");
        Assert.IsFalse(logger.Messages[0].Contains("authentication", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public async Task Identity_startup_service_does_not_warn_when_both_are_enabled()
    {
        var logger = new CollectingLogger<IdentityStartupService>();
        var service = new IdentityStartupService(
            Options.Create(new AuthenticationOptions
            {
                Enabled = true,
                Authority = "https://issuer.example.com",
                Audience = "orders-api"
            }),
            Options.Create(new AuthorizationOptions { Enabled = true }),
            logger);

        await service.StartAsync(CancellationToken.None);

        Assert.AreEqual(0, logger.Messages.Count);
    }

    private static IServiceProvider CreateServices(string environmentName)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IHostEnvironment>(new TestHostEnvironment
        {
            EnvironmentName = environmentName
        });

        return services.BuildServiceProvider();
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";

        public string ApplicationName { get; set; } = "Crosscutting.Tests";

        public string ContentRootPath { get; set; } = "/tmp";

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private sealed class CollectingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
            {
                Messages.Add(formatter(state, exception));
            }
        }
    }
}
