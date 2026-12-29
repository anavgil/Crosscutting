using Crosscutting.Api.Options;
using Microsoft.Extensions.Options;

namespace Crosscutting.Tests;

[TestClass]
public sealed class ApiOptionsTests
{
    [TestMethod]
    public void Cors_default_rejects_empty_allowlist()
    {
        var result = new CorsOptionsValidator().Validate(Options.DefaultName, new CorsOptions());

        Assert.IsTrue(result.Failed);
        StringAssert.Contains(result.Failures.First(), "AllowedOrigins");
    }

    [TestMethod]
    public void Cors_allowlist_accepts_absolute_http_origins()
    {
        var result = new CorsOptionsValidator().Validate(Options.DefaultName, new CorsOptions
        {
            AllowedOrigins = ["https://app.example.com"]
        });

        Assert.IsFalse(result.Failed);
    }

    [TestMethod]
    public void Cors_wildcard_requires_explicit_opt_in()
    {
        var result = new CorsOptionsValidator().Validate(Options.DefaultName, new CorsOptions
        {
            AllowAnyOrigin = true
        });

        Assert.IsFalse(result.Failed);
    }

    [TestMethod]
    public void Security_headers_default_to_report_only_csp()
    {
        var options = new SecurityHeadersOptions();

        Assert.IsTrue(options.ContentSecurityPolicyReportOnly);
        Assert.IsFalse(options.UseLegacyXssProtection);
    }

    [TestMethod]
    public void Observability_requires_service_name_and_http_collector()
    {
        var result = new ObservabilityOptionsValidator().Validate(Options.DefaultName, new ObservabilityOptions
        {
            ServiceName = "",
            CollectorUrl = "bad"
        });

        Assert.IsTrue(result.Failed);
    }

    [TestMethod]
    public void Observability_accepts_absolute_http_collector()
    {
        var result = new ObservabilityOptionsValidator().Validate(Options.DefaultName, new ObservabilityOptions
        {
            ServiceName = "test-service",
            CollectorUrl = "http://localhost:4317"
        });

        Assert.IsFalse(result.Failed);
    }
}
