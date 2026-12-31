using Crosscutting.Api.Middlewares;
using Crosscutting.Common.Correlation;
using Crosscutting.Common.Exceptions;
using Microsoft.AspNetCore.Http;

namespace Crosscutting.Tests;

[TestClass]
public sealed class ExceptionProblemDetailsMapperTests
{
    [TestMethod]
    [DataRow(typeof(BadHttpRequestException), StatusCodes.Status400BadRequest)]
    [DataRow(typeof(ArgumentException), StatusCodes.Status400BadRequest)]
    [DataRow(typeof(UnauthorizedException), StatusCodes.Status401Unauthorized)]
    [DataRow(typeof(ForbiddenException), StatusCodes.Status403Forbidden)]
    [DataRow(typeof(NotFoundException), StatusCodes.Status404NotFound)]
    [DataRow(typeof(ConflictException), StatusCodes.Status409Conflict)]
    [DataRow(typeof(ServiceUnavailableException), StatusCodes.Status503ServiceUnavailable)]
    [DataRow(typeof(InvalidOperationException), StatusCodes.Status409Conflict)]
    [DataRow(typeof(Exception), StatusCodes.Status500InternalServerError)]
    public void Exception_types_map_to_expected_status(Type exceptionType, int statusCode)
    {
        var exception = (Exception)Activator.CreateInstance(exceptionType, ["test failure"])!;

        var context = CreateHttpContext();
        var problemDetails = ExceptionProblemDetailsMapper.Map(context, exception);

        Assert.AreEqual(statusCode, problemDetails.Status);
        Assert.AreEqual("test failure", problemDetails.Detail);
        Assert.AreEqual("GET /orders/42", problemDetails.Instance);
    }

    [TestMethod]
    public void Custom_validation_maps_structured_field_errors()
    {
        var exception = new CustomValidationException(
        [
            new ValidationErrorExceptionItem
            {
                Property = "Name",
                Error = "Name is required",
                Severity = "Error"
            },
            new ValidationErrorExceptionItem
            {
                Property = "Email",
                Error = "Email is invalid",
                Severity = "Warning"
            }
        ]);

        var context = CreateHttpContext();
        var problemDetails = ExceptionProblemDetailsMapper.Map(context, exception);

        Assert.AreEqual(StatusCodes.Status400BadRequest, problemDetails.Status);
        Assert.AreEqual("One or more validation errors occurred.", problemDetails.Title);
        Assert.IsTrue(problemDetails.Extensions.ContainsKey("errors"));
    }

    [TestMethod]
    public void Problem_details_include_correlation_and_trace_ids()
    {
        var context = CreateHttpContext();

        using (CorrelationContext.BeginScope("corr-error-123"))
        {
            var problemDetails = ExceptionProblemDetailsMapper.Map(context, new NotFoundException("missing"));

            Assert.AreEqual("corr-error-123", problemDetails.Extensions["correlationId"]);
        }

        Assert.AreEqual("trace-test-123", context.TraceIdentifier);
    }

    [TestMethod]
    public void Bad_http_request_maps_to_400()
    {
        var problemDetails = ExceptionProblemDetailsMapper.Map(
            CreateHttpContext(),
            new BadHttpRequestException("Malformed request"));

        Assert.AreEqual(StatusCodes.Status400BadRequest, problemDetails.Status);
        Assert.AreEqual("Bad request", problemDetails.Title);
    }

    [TestMethod]
    public void Custom_validation_maps_to_400()
    {
        var problemDetails = ExceptionProblemDetailsMapper.Map(
            CreateHttpContext(),
            new CustomValidationException(
            [
                new ValidationErrorExceptionItem
                {
                    Property = "Id",
                    Error = "Id is required",
                    Severity = "Error"
                }
            ]));

        Assert.AreEqual(StatusCodes.Status400BadRequest, problemDetails.Status);
    }

    [TestMethod]
    public void Unknown_exception_maps_to_500()
    {
        var problemDetails = ExceptionProblemDetailsMapper.Map(
            CreateHttpContext(),
            new IOException("disk failure"));

        Assert.AreEqual(StatusCodes.Status500InternalServerError, problemDetails.Status);
    }

    private static DefaultHttpContext CreateHttpContext()
    {
        var context = new DefaultHttpContext
        {
            TraceIdentifier = "trace-test-123"
        };
        context.Request.Method = "GET";
        context.Request.Path = "/orders/42";
        return context;
    }
}
