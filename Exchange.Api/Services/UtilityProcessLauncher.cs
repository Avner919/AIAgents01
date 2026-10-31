using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;

namespace Exchange.Api.Services
{
    public sealed class UtilityLaunchSnapshot
    {
        public UtilityLaunchSnapshot(string utilityPath, ResolvedExchangeSettings settings, IReadOnlyDictionary<string, string> environment)
        {
            UtilityPath = utilityPath;
            UtilityDirectory = Path.GetDirectoryName(utilityPath)!;
            Settings = settings;
            Environment = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(environment, StringComparer.OrdinalIgnoreCase));
        }

        public string UtilityPath { get; }
        public string UtilityDirectory { get; }
        public ResolvedExchangeSettings Settings { get; }
        public IReadOnlyDictionary<string, string> Environment { get; }
    }

    public sealed class UtilityProcessLauncher : IUtilityProcessLauncher
    {
        private readonly Func<ProcessStartInfo, Process?> _start;

        public UtilityProcessLauncher() : this(Process.Start)
        {
        }

        public UtilityProcessLauncher(Func<ProcessStartInfo, Process?> start)
        {
            _start = start;
        }

        public int Start(UtilityLaunchSnapshot snapshot)
        {
            try
            {
                var info = new ProcessStartInfo(snapshot.UtilityPath)
                {
                    WorkingDirectory = snapshot.UtilityDirectory,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                info.Environment.Clear();
                foreach (var pair in snapshot.Environment)
                {
                    info.Environment[pair.Key] = pair.Value;
                }
                using var process = _start(info) ?? throw new UtilityLaunchException("utility_start_failed", "Process.Start");
                return process.Id;
            }
            catch (Exception ex) when (ex is Win32Exception or IOException or UnauthorizedAccessException
                or ArgumentException or InvalidOperationException or NotSupportedException)
            {
                throw new UtilityLaunchException("utility_start_failed", "Process.Start");
            }
        }
    }
}
