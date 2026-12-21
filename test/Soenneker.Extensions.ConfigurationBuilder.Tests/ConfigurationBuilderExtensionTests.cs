using System.Linq;
using Microsoft.Extensions.Configuration.Json;
using Soenneker.Tests.Unit;
using System.Threading;

namespace Soenneker.Extensions.ConfigurationBuilder.Tests;

public sealed class ConfigurationBuilderExtensionTests : UnitTest
{
    [Test]
    public async System.Threading.Tasks.ValueTask AddAppSettings_canonicalizes_known_environment_casing(CancellationToken cancellationToken)
    {
        var builder = new Microsoft.Extensions.Configuration.ConfigurationBuilder();

        builder.AddAppSettings("development");

        string? path = builder.Sources.OfType<JsonConfigurationSource>().Single().Path;
        await Assert.That(path).IsEqualTo("appsettings.Development.json");
    }

    [Test]
    public async System.Threading.Tasks.ValueTask AddOcelotConfig_uses_base_file_for_unknown_environment(CancellationToken cancellationToken)
    {
        var builder = new Microsoft.Extensions.Configuration.ConfigurationBuilder();

        builder.AddOcelotConfig("Preview");

        string? path = builder.Sources.OfType<JsonConfigurationSource>().Single().Path;
        await Assert.That(path).IsEqualTo("ocelot.json");
    }

    [Test]
    public void Initialize_preserves_retained_sources_and_precedence()
    {
        var builder = new Microsoft.Extensions.Configuration.ConfigurationBuilder();
        var chained = new Microsoft.Extensions.Configuration.ChainedConfigurationSource();
        var args = new Microsoft.Extensions.Configuration.CommandLine.CommandLineConfigurationSource();
        builder.Add(new JsonConfigurationSource());
        builder.Add(chained);
        builder.Add(new JsonConfigurationSource());
        builder.Add(args);

        builder.Initialize("staging");
        var sources = builder.Sources;
        if (sources.Count != 4 || sources[0] != chained || sources[1] != args ||
            sources[2] is not JsonConfigurationSource { Path: "appsettings.Staging.json", Optional: true, ReloadOnChange: false } ||
            sources[3] is not Microsoft.Extensions.Configuration.EnvironmentVariables.EnvironmentVariablesConfigurationSource)
            throw new System.InvalidOperationException("Unexpected configuration source order.");

        builder.AddOcelotConfig("production", optional: false, reloadOnChange: true);
        if (sources[4] is not JsonConfigurationSource { Path: "ocelot.Production.json", Optional: false, ReloadOnChange: true })
            throw new System.InvalidOperationException("Unexpected Ocelot options.");
    }
}
