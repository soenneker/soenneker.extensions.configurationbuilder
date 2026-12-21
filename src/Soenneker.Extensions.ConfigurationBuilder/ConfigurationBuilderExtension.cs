using System;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.CommandLine;
using Microsoft.Extensions.Configuration.Json;
using Soenneker.Enums.DeployEnvironment;

namespace Soenneker.Extensions.ConfigurationBuilder;

/// <summary>
/// Provides extension methods for configuring an <see cref="IConfigurationBuilder"/> with environment-specific app
/// settings, Ocelot configuration files, and environment variables.
/// </summary>
/// <remarks>These extensions help ensure a consistent and predictable configuration source order, particularly in
/// ASP.NET Core applications. They prevent implicit addition of environment-specific JSON files and allow explicit
/// control over which configuration files are loaded based on the specified environment.</remarks>
public static class ConfigurationBuilderExtension
{
    private const bool _defaultOptional = true;
    private const bool _defaultReloadOnChange = false;

    private const string _appSettingsBase = "appsettings.json";
    private const string _appSettingsPrefix = "appsettings.";
    private const string _ocelotBase = "ocelot.json";
    private const string _ocelotPrefix = "ocelot.";

    /// <summary>
    /// Removes every source except chained and command-line sources, then adds one appsettings JSON source and environment variables.
    /// </summary>
    /// <remarks>
    /// Environment variables are added last and therefore take precedence. Custom providers that must be retained should be added after this method.
    /// </remarks>
    /// <param name="builder">The builder to reconfigure.</param>
    /// <param name="environment">The deployment environment used to select the appsettings file.</param>
    /// <returns>The same builder instance.</returns>
    public static IConfigurationBuilder Initialize(this IConfigurationBuilder builder, string? environment)
    {
        IList<IConfigurationSource> sources = builder.Sources;

        if (sources.GetType() == typeof(List<IConfigurationSource>))
        {
            ((List<IConfigurationSource>)sources).RemoveAll(static source => source is not (ChainedConfigurationSource or CommandLineConfigurationSource));
        }
        else
        {
            for (int i = sources.Count - 1; i >= 0; i--)
            {
                if (sources[i] is not (ChainedConfigurationSource or CommandLineConfigurationSource))
                    sources.RemoveAt(i);
            }
        }

        builder.AddAppSettings(environment);

        // Last so Azure App Settings / env vars win
        builder.AddEnvironmentVariables();

        return builder;
    }

    /// <summary>
    /// Adds one appsettings JSON file for the specified environment.
    /// </summary>
    /// <param name="builder">The builder to which the JSON source is added.</param>
    /// <param name="environment">The deployment environment used to select the filename.</param>
    /// <param name="optional">Whether a missing file is allowed.</param>
    /// <param name="reloadOnChange">Whether the source reloads when the file changes.</param>
    /// <returns>The same builder instance.</returns>
    public static IConfigurationBuilder AddAppSettings(this IConfigurationBuilder builder, string? environment, bool optional = _defaultOptional,
        bool reloadOnChange = _defaultReloadOnChange)
    {
        string path = GetPath(environment, _appSettingsBase,
            _appSettingsPrefix + nameof(DeployEnvironment.Production) + ".json",
            _appSettingsPrefix + nameof(DeployEnvironment.Staging) + ".json",
            _appSettingsPrefix + nameof(DeployEnvironment.Development) + ".json");

        return AddJsonSource(builder, path, optional, reloadOnChange);
    }

    /// <summary>
    /// Adds one Ocelot JSON file for the specified environment.
    /// </summary>
    /// <param name="builder">The builder to which the JSON source is added.</param>
    /// <param name="environment">The deployment environment used to select the filename.</param>
    /// <param name="optional">Whether a missing file is allowed.</param>
    /// <param name="reloadOnChange">Whether the source reloads when the file changes.</param>
    /// <returns>The same builder instance.</returns>
    public static IConfigurationBuilder AddOcelotConfig(this IConfigurationBuilder builder, string? environment, bool optional = _defaultOptional,
        bool reloadOnChange = _defaultReloadOnChange)
    {
        string path = GetPath(environment, _ocelotBase,
            _ocelotPrefix + nameof(DeployEnvironment.Production) + ".json",
            _ocelotPrefix + nameof(DeployEnvironment.Staging) + ".json",
            _ocelotPrefix + nameof(DeployEnvironment.Development) + ".json");

        return AddJsonSource(builder, path, optional, reloadOnChange);
    }

    private static IConfigurationBuilder AddJsonSource(IConfigurationBuilder builder, string path, bool optional, bool reloadOnChange)
    {
        ArgumentNullException.ThrowIfNull(builder);
        // All paths here are relative to the configuration builder's file provider.
        builder.Add(new JsonConfigurationSource { Path = path, Optional = optional, ReloadOnChange = reloadOnChange });
        return builder;
    }

    private static string GetPath(string? environment, string fallback, string production, string staging, string development)
    {
        if (string.Equals(environment, nameof(DeployEnvironment.Production), StringComparison.OrdinalIgnoreCase))
            return production;
        if (string.Equals(environment, nameof(DeployEnvironment.Staging), StringComparison.OrdinalIgnoreCase))
            return staging;
        if (string.Equals(environment, nameof(DeployEnvironment.Development), StringComparison.OrdinalIgnoreCase))
            return development;

        return fallback;
    }
}
