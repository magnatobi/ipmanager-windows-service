using System.Collections.Generic;

namespace ipmanager_windows_service
{
    public class WifiConfig
    {
        public Dictionary<string, WifiConfiguration> WifiConfigurations { get; set; } = new();
    }

    public class WifiConfiguration
    {
        public List<string> TargetSSID { get; set; } = new();
        public string InterfaceAlias { get; set; } = "Wi-Fi";
        public List<string> StaticIPs { get; set; } = new();
        public string Gateway { get; set; } = string.Empty;
        public string PreferredDNS { get; set; } = "8.8.8.8";
        public int CheckIntervalSeconds { get; set; } = 1;
    }
}
