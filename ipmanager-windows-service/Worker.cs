using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SimpleWifi;
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ipmanager_windows_service
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly WifiConfig _config;
        private readonly Wifi _wifi;
        private AccessPoint _accessPoint;

        private enum NetworkState
        { Unknown, StaticIp, Dhcp }

        private NetworkState _lastState = NetworkState.Unknown;

        public Worker(ILogger<Worker> logger, IOptions<WifiConfig> config)
        {
            _logger = logger;
            _wifi = new Wifi();
            _config = config.Value;

            // Log loaded profiles
            //_logger.LogInformation("Loaded Wi-Fi profiles: {profiles}",
            //    string.Join(", ", _config.WifiConfigurations.Keys));
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Wi-Fi Manager Service started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (!IsConnected())
                    {
                        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                        continue;
                    }

                    string connectedSsid = _accessPoint?.Name ?? string.Empty;
                    _logger.LogInformation("Connected to Wi-Fi: {ssid}", connectedSsid);

                    var activeConfig = FindMatchingConfiguration(connectedSsid);

                    if (activeConfig != null)
                    {
                        if (_lastState != NetworkState.StaticIp)
                        {
                            _logger.LogInformation("Applying static IP for SSID '{ssid}'...", connectedSsid);
                            RunPowerShell(SetIpScript(activeConfig));
                            _lastState = NetworkState.StaticIp;
                        }
                        else
                        {
                            _logger.LogInformation("Static IP already active — skipping.");
                        }
                    }
                    else
                    {
                        if (_lastState != NetworkState.Dhcp)
                        {
                            _logger.LogInformation("SSID not configured. Resetting to DHCP...");
                            RunPowerShell(UnsetIpScript());
                            _lastState = NetworkState.Dhcp;
                        }
                        else
                        {
                            _logger.LogInformation("DHCP already active — skipping.");
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error during Wi-Fi configuration check.");
                }

                int interval = _config.WifiConfigurations.Values.FirstOrDefault()?.CheckIntervalSeconds ?? 5;
                await Task.Delay(TimeSpan.FromSeconds(interval), stoppingToken);
            }
        }

        private WifiConfiguration? FindMatchingConfiguration(string ssid)
        {
            return _config.WifiConfigurations
                .Select(kvp => kvp.Value)
                .FirstOrDefault(cfg => cfg.TargetSSID.Any(s => ssid.Contains(s, StringComparison.OrdinalIgnoreCase)));
        }

        private bool IsConnected()
        {
            if (_wifi.ConnectionStatus == WifiStatus.Connected)
            {
                _accessPoint = _wifi.GetAccessPoints().FirstOrDefault(p => p.IsConnected)!;
                return _accessPoint != null;
            }

            _logger.LogWarning("No active Wi-Fi connection detected.");
            _lastState = NetworkState.Unknown;
            return false;
        }

        private void RunPowerShell(string script)
        {
            using var ps = new Process();
            ps.StartInfo.FileName = "powershell.exe";
            ps.StartInfo.Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{script}\"";
            ps.StartInfo.RedirectStandardOutput = true;
            ps.StartInfo.RedirectStandardError = true;
            ps.StartInfo.UseShellExecute = false;
            ps.StartInfo.CreateNoWindow = true;
            ps.Start();

            string output = ps.StandardOutput.ReadToEnd();
            string error = ps.StandardError.ReadToEnd();
            ps.WaitForExit();

            if (!string.IsNullOrWhiteSpace(output))
                _logger.LogInformation(output);

            if (!string.IsNullOrWhiteSpace(error))
                _logger.LogError("PowerShell Error: {error}", error);
        }

        private string SetIpScript(WifiConfiguration config)
        {
            string ipCommands = string.Join(Environment.NewLine,
                config.StaticIPs.Select((ip, i) =>
                    i == 0
                        ? $"New-NetIPAddress -InterfaceAlias '{config.InterfaceAlias}' -IPAddress {ip} -PrefixLength 24 -DefaultGateway {config.Gateway}"
                        : $"New-NetIPAddress -InterfaceAlias '{config.InterfaceAlias}' -IPAddress {ip} -PrefixLength 24"));

            return $@"
                $InterfaceAlias = '{config.InterfaceAlias}'
                $PreferredDNS = '{config.PreferredDNS}'

                $existingIPs = Get-NetIPAddress -InterfaceAlias $InterfaceAlias -ErrorAction SilentlyContinue
                foreach ($ip in $existingIPs) {{
                    Remove-NetIPAddress -InterfaceAlias $InterfaceAlias -IPAddress $ip.IPAddress -Confirm:$false
                }}

                $existingGateway = Get-NetRoute -InterfaceAlias $InterfaceAlias | Where-Object {{$_.DestinationPrefix -eq '0.0.0.0/0'}}
                if ($existingGateway) {{
                    Remove-NetRoute -InterfaceAlias $InterfaceAlias -DestinationPrefix '0.0.0.0/0' -Confirm:$false
                }}

                {ipCommands}

                Set-DnsClientServerAddress -InterfaceAlias $InterfaceAlias -ServerAddresses $PreferredDNS
                Write-Host 'Static IP applied successfully for {config.InterfaceAlias}'
            ";
        }

        private string UnsetIpScript() => @"
            $interfaces = Get-NetAdapter | Where-Object {$_.Status -eq 'Up'}
            foreach ($iface in $interfaces) {
                $InterfaceAlias = $iface.Name

                $existingIPs = Get-NetIPAddress -InterfaceAlias $InterfaceAlias -ErrorAction SilentlyContinue
                foreach ($ip in $existingIPs) {
                    Remove-NetIPAddress -InterfaceAlias $InterfaceAlias -IPAddress $ip.IPAddress -Confirm:$false
                }

                Set-DnsClientServerAddress -InterfaceAlias $InterfaceAlias -ResetServerAddresses

                $existingGateway = Get-NetRoute -InterfaceAlias $InterfaceAlias | Where-Object {$_.DestinationPrefix -eq '0.0.0.0/0'}
                if ($existingGateway) {
                    Remove-NetRoute -InterfaceAlias $InterfaceAlias -DestinationPrefix '0.0.0.0/0' -Confirm:$false
                }

                Set-NetIPInterface -InterfaceAlias $InterfaceAlias -Dhcp Enabled
                Set-DnsClientServerAddress -InterfaceAlias $InterfaceAlias -ResetServerAddresses

                Write-Host ""Network settings reset to DHCP for $InterfaceAlias.""
            }
        ";
    }
}
