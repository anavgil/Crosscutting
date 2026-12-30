using System.Diagnostics;
using Crosscutting.Application.Behaviours;
using Crosscutting.Common.Correlation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Crosscutting.Tests;

[TestClass]
public sealed class RequestResponseLoggingBehaviorTests
{
    [TestMethod]
    public async Task Default_logging_uses_ambient_correlation_id_and_omits_payloads()
    {
        var logger = new CapturingLogger<RequestResponseLoggingBehavior<TestRequest, string>>();
        var behavior = new RequestResponseLoggingBehavior<TestRequest, string>(logger);

        using (CorrelationContext.BeginScope("corr-123"))
        {
            await behavior.Handle(
                new TestRequest("secret-token"),
                cancellationToken => Task.FromResult("secret-response"),
                CancellationToken.None);
        }

        Assert.AreEqual(2, logger.Entries.Count);
        Assert.IsTrue(logger.Entries.All(entry => (string?)entry.Properties["CorrelationId"] == "corr-123"));

        foreach (var entry in logger.Entries)
        {
            Assert.IsFalse(entry.Message.Contains("secret-token", StringComparison.Ordinal));
            Assert.IsFalse(entry.Message.Contains("secret-response", StringComparison.Ordinal));
        }
    }

    [TestMethod]
    public async Task Logging_outside_request_generates_one_correlation_id_for_request_and_response()
    {
        var previousActivity = Activity.Current;
        Activity.Current = null;

        try
        {
            var logger = new CapturingLogger<RequestResponseLoggingBehavior<TestRequest, string>>();
            var behavior = new RequestResponseLoggingBehavior<TestRequest, string>(logger);

            await behavior.Handle(
                new TestRequest("payload"),
                cancellationToken => Task.FromResult("response"),
                CancellationToken.None);

            Assert.AreEqual(2, logger.Entries.Count);

            var requestCorrelationId = (string?)logger.Entries[0].Properties["CorrelationId"];
            var responseCorrelationId = (string?)logger.Entries[1].Properties["CorrelationId"];

            Assert.IsNotNull(requestCorrelationId);
            Assert.AreEqual(requestCorrelationId, responseCorrelationId);
            Assert.IsTrue(Guid.TryParseExact(requestCorrelationId, "N", out _));
        }
        finally
        {
            Activity.Current = previousActivity;
        }
    }

    [TestMethod]
    public async Task Payload_logging_is_opt_in_and_truncated()
    {
        var logger = new CapturingLogger<RequestResponseLoggingBehavior<TestRequest, string>>();
        var behavior = new RequestResponseLoggingBehavior<TestRequest, string>(
            logger,
            Options.Create(new RequestResponseLoggingOptions
            {
                LogPayloads = true,
                MaxPayloadLength = 12
            }));

        using (CorrelationContext.BeginScope("corr-payload"))
        {
            await behavior.Handle(
                new TestRequest("0123456789ABCDEF"),
                cancellationToken => Task.FromResult("response-payload-too-long"),
                CancellationToken.None);
        }

        Assert.AreEqual(2, logger.Entries.Count);
        Assert.IsTrue(logger.Entries.All(entry => (string?)entry.Properties["CorrelationId"] == "corr-payload"));

        foreach (var entry in logger.Entries)
        {
            StringAssert.Contains(entry.Message, "...[truncated]");
            Assert.IsFalse(entry.Message.Contains("0123456789ABCDEF", StringComparison.Ordinal));
            Assert.IsFalse(entry.Message.Contains("response-payload-too-long", StringComparison.Ordinal));
        }
    }

    public sealed record TestRequest(string Value);

    private sealed record LogEntry(LogLevel Level, string Message, Dictionary<string, object?> Properties);

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<LogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
            => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var properties = new Dictionary<string, object?>();

            if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
            {
                foreach (var pair in pairs)
                {
                    properties[pair.Key] = pair.Value;
                }
            }

            Entries.Add(new LogEntry(logLevel, formatter(state, exception), properties));
        }
    }
}
