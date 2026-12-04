using FluentAssertions;
using MedicalDentaire.Api.Hosting;
using MedicalDentaire.Domain;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace MedicalDentaire.UnitTests.Hosting;

public sealed class LoginThrottleTests
{
    private static LoginThrottle Create(string environment, string? exempt) => new(
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Auth:ThrottleExemptIps"] = exempt }).Build(),
        TimeProvider.System,
        new Env(environment));

    private static void Fail(LoginThrottle throttle, string ip, int times)
    {
        for (var i = 0; i < times; i++) throttle.RecordFailure(ip);
    }

    [Fact]
    public void Exempt_ip_is_never_blocked_outside_production()
    {
        var throttle = Create("Recette", "10.0.0.9, 10.0.0.10");
        Fail(throttle, "10.0.0.9", 20);
        throttle.Invoking(t => t.ThrowIfBlocked("10.0.0.9")).Should().NotThrow();
        throttle.IsExempt("10.0.0.10").Should().BeTrue();
    }

    [Fact]
    public void Other_ips_are_still_blocked()
    {
        var throttle = Create("Recette", "10.0.0.9");
        Fail(throttle, "10.0.0.1", 5);
        throttle.Invoking(t => t.ThrowIfBlocked("10.0.0.1")).Should().Throw<DomainException>().Which.Code.Should().Be("TOO_MANY_ATTEMPTS");
    }

    [Fact]
    public void Exemption_is_ignored_in_production()
    {
        var throttle = Create(Environments.Production, "10.0.0.9");
        throttle.IsExempt("10.0.0.9").Should().BeFalse();
        Fail(throttle, "10.0.0.9", 5);
        throttle.Invoking(t => t.ThrowIfBlocked("10.0.0.9")).Should().Throw<DomainException>();
    }

    private sealed class Env(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "test";
        public string ContentRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
