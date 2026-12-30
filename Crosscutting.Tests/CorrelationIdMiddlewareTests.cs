using System.Text.RegularExpressions;
using Crosscutting.Api.Middlewares;
using Crosscutting.Api.Options;
using Crosscutting.Common.Correlation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace Crosscutting.Tests;

[TestClass]
public sealed class CorrelationIdMiddlewareTests
{
    private const string HeaderName = "X-Correlation-Id";

    [TestMethod]
    public async Task Supplied_header_is_reused_and_exposed_to_pipeline()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[HeaderName] = "req-42";
        string? observed = null;

        var middleware = CreateMiddleware(httpContext =>
        {
            observed = CorrelationContext.Current;
            Assert.AreEqual("req-42", httpContext.Response.Headers[HeaderName].ToString());
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.AreEqual("req-42", observed);
        Assert.AreEqual("req-42", context.Response.Headers[HeaderName].ToString());
        Assert.AreEqual("req-42", CorrelationIdMiddleware.GetCorrelationId(context));
        Assert.IsNull(CorrelationContext.Current);
    }

    [TestMethod]
    public async Task Missing_header_generates_correlation_id_and_echoes_it()
    {
        var context = new DefaultHttpContext();
        string? observed = null;

        var middleware = CreateMiddleware(httpContext =>
        {
            observed = CorrelationContext.Current;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.IsNotNull(observed);
        StringAssert.Matches(observed, new Regex("^[0-9a-f]{32}$"));
        Assert.AreEqual(observed, context.Response.Headers[HeaderName].ToString());
        Assert.AreEqual(observed, CorrelationIdMiddleware.GetCorrelationId(context));
    }

    [TestMethod]
    [DataRow("invalid value!")]
    [DataRow("line\r\nbreak")]
    [DataRow("")]
    public async Task Invalid_header_is_replaced_with_generated_correlation_id(string invalidValue)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[HeaderName] = invalidValue;
        string? observed = null;

        var middleware = CreateMiddleware(httpContext =>
        {
            observed = CorrelationContext.Current;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.IsNotNull(observed);
        Assert.AreNotEqual(invalidValue, observed);
        StringAssert.Matches(observed, new Regex("^[0-9a-f]{32}$"));
        Assert.AreEqual(observed, context.Response.Headers[HeaderName].ToString());
    }

    [TestMethod]
    public async Task Header_longer_than_maximum_length_is_replaced()
    {
        var options = new CorrelationIdOptions { MaxLength = 16 };
        var context = new DefaultHttpContext();
        context.Request.Headers[HeaderName] = new string('a', 17);
        string? observed = null;

        var middleware = CreateMiddleware(httpContext =>
        {
            observed = CorrelationContext.Current;
            return Task.CompletedTask;
        }, options);

        await middleware.InvokeAsync(context);

        Assert.IsNotNull(observed);
        Assert.AreNotEqual(new string('a', 17), observed);
        StringAssert.Matches(observed, new Regex("^[0-9a-f]{32}$"));
    }

    [TestMethod]
    public async Task Multiple_header_values_are_treated_as_invalid()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[HeaderName] = new StringValues(["first", "second"]);
        string? observed = null;

        var middleware = CreateMiddleware(httpContext =>
        {
            observed = CorrelationContext.Current;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.IsNotNull(observed);
        Assert.AreNotEqual("first", observed);
        StringAssert.Matches(observed, new Regex("^[0-9a-f]{32}$"));
    }

    [TestMethod]
    public async Task Correlation_scope_restores_previous_value_after_request()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[HeaderName] = "inner-id";

        var middleware = CreateMiddleware(_ => Task.CompletedTask);

        using (CorrelationContext.BeginScope("outer-id"))
        {
            await middleware.InvokeAsync(context);

            Assert.AreEqual("outer-id", CorrelationContext.Current);
        }

        Assert.IsNull(CorrelationContext.Current);
    }

    [TestMethod]
    public void Options_validator_rejects_invalid_values()
    {
        var validator = new CorrelationIdOptionsValidator();

        var blankHeader = validator.Validate(Options.DefaultName, new CorrelationIdOptions { HeaderName = " " });
        var invalidMaxLength = validator.Validate(Options.DefaultName, new CorrelationIdOptions { MaxLength = 0 });

        Assert.IsTrue(blankHeader.Failed);
        Assert.IsTrue(invalidMaxLength.Failed);
    }

    private static CorrelationIdMiddleware CreateMiddleware(RequestDelegate next, CorrelationIdOptions? options = null)
    {
        return new CorrelationIdMiddleware(next, Options.Create(options ?? new CorrelationIdOptions()));
    }
}
