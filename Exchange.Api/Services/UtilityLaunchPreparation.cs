using Exchange.Api.Options;
using Exchange.Configuration;

namespace Exchange.Api.Services
{
    public sealed class UtilityLaunchPreparation(ApiOptions options, Func<IReadOnlyDictionary<string, string>> captureEnvironment)
    {
        public UtilityLaunchSnapshot Prepare()
        {
            if (!options.EnableExchange)
            {
                throw new UtilityLaunchException("exchange_disabled", "web-only deployment");
            }
            string directory;
            try
            {
                if (!Path.IsPathFullyQualified(options.UtilityPath) || !File.Exists(options.UtilityPath)
                    || !string.Equals(Path.GetExtension(options.UtilityPath), ".exe", StringComparison.OrdinalIgnoreCase))
                {
                    throw new UtilityLaunchException("utility_unavailable", "AdminApi:UtilityPath");
                }
                directory = Path.GetDirectoryName(options.UtilityPath)!;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                throw new UtilityLaunchException("utility_unavailable", "AdminApi:UtilityPath");
            }
            foreach (var asset in new[] { "embeddedsettings.json", "appsettings.json", "exchangeNlog.config" })
            {
                if (!File.Exists(Path.Combine(directory, asset)))
                {
                    throw new UtilityLaunchException("utility_unavailable", asset);
                }
            }
            try
            {
                var inherited = new Dictionary<string, string>(captureEnvironment(), StringComparer.OrdinalIgnoreCase);
                var settings = ExchangeProcess.ResolveDefaults(ExchangeConfigurationLoader.Load(directory, inherited), directory);
                if (!Directory.Exists(settings.ClientWorkingDirectory) || !File.Exists(settings.ClientExecutablePath))
                {
                    throw new UtilityLaunchException("client_executable_invalid", "default client");
                }
                return new UtilityLaunchSnapshot(options.UtilityPath, settings, settings.CreateChildEnvironment(inherited));
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException
                or InvalidOperationException or FormatException or NotSupportedException)
            {
                throw new UtilityLaunchException("exchange_configuration_invalid", "Exchange configuration");
            }
        }
    }
}