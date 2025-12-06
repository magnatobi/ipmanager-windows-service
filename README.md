# IP Manager Windows Service

A Windows Service that automatically manages network IP configurations based on the connected Wi-Fi network. The service monitors your Wi-Fi connection and applies static IP addresses, gateways, and DNS settings when connected to configured networks, or reverts to DHCP for unconfigured networks.

## Features

- **Automatic IP Management**: Automatically applies static IP configurations when connecting to configured Wi-Fi networks
- **SSID-Based Configuration**: Configure different network settings for different Wi-Fi networks (SSIDs)
- **DHCP Fallback**: Automatically reverts to DHCP when connected to unconfigured networks
- **Multiple IP Support**: Configure multiple static IP addresses per network interface
- **Windows Service**: Runs as a background Windows Service, starting automatically with Windows
- **Comprehensive Logging**: Uses Serilog for detailed logging to both console and file
- **Configurable Check Intervals**: Customize how often the service checks for network changes

## Prerequisites

- Windows 10/11 or Windows Server
- .NET 8.0 Runtime
- Administrator privileges (required for installing and running the service, and for modifying network settings)

## Installation

### 1. Build the Project

```bash
dotnet build --configuration Release
```

### 2. Install as Windows Service

Run PowerShell as Administrator and execute:

```powershell
# Navigate to the build output directory
cd ipmanager-windows-service\bin\Release\net8.0

# Install the service
sc.exe create IPManagerService binPath="C:\path\to\ipmanager-windows-service.exe" start=auto
```

Or use the built-in .NET service installer:

```powershell
# Run as Administrator
.\ipmanager-windows-service.exe install
```

### 3. Start the Service

```powershell
sc.exe start IPManagerService
```

Or:

```powershell
.\ipmanager-windows-service.exe start
```

## Configuration

The service is configured via `appsettings.json`. Edit this file to add your Wi-Fi network configurations.

### Configuration Structure

```json
{
  "WifiConfigurations": {
    "ProfileName": {
      "TargetSSID": [ "SSID1", "SSID2" ],
      "InterfaceAlias": "Wi-Fi",
      "StaticIPs": [ "123.456.789.000", "10.20.30.40" ],
      "Gateway": "192.111.222.333",
      "PreferredDNS": "8.8.8.8",
      "CheckIntervalSeconds": 5
    }
  }
}
```

### Configuration Parameters

- **TargetSSID**: Array of SSID names (or partial matches) that trigger this configuration
- **InterfaceAlias**: Network adapter name (default: "Wi-Fi")
- **StaticIPs**: Array of static IP addresses to assign. The first IP is used as the primary with the gateway
- **Gateway**: Default gateway IP address
- **PreferredDNS**: DNS server IP address
- **CheckIntervalSeconds**: How often (in seconds) the service checks for network changes

### Example Configuration

```json
{
  "WifiConfigurations": {
    "Office": {
      "TargetSSID": [ "OfficeWiFi", "Office-Guest" ],
      "InterfaceAlias": "Wi-Fi",
      "StaticIPs": [ "192.111.222.333" ],
      "Gateway": "192.111.222.1",
      "PreferredDNS": "8.8.8.8",
      "CheckIntervalSeconds": 5
    },
    "Home": {
      "TargetSSID": [ "HomeNetwork" ],
      "InterfaceAlias": "Wi-Fi",
      "StaticIPs": [ "10.10.20.50" ],
      "Gateway": "10.10.20.1",
      "PreferredDNS": "1.1.1.1",
      "CheckIntervalSeconds": 3
    }
  }
}
```

## Usage

Once installed and started, the service runs automatically in the background:

1. **Automatic Operation**: The service continuously monitors your Wi-Fi connection
2. **On Connect**: When you connect to a configured SSID, the service applies the static IP configuration
3. **On Disconnect/Unconfigured Network**: When you connect to an unconfigured network, the service reverts to DHCP
4. **State Tracking**: The service tracks the current network state to avoid unnecessary configuration changes

## Logging

Logs are written to:
- **Console**: When running in console mode (for debugging)
- **File**: `C:\Logs\IPManager-YYYYMMDD.log` (daily rolling logs, retains 2 days)

### View Logs

```powershell
# View latest log
Get-Content C:\Logs\IPManager-*.log -Tail 50

# Follow logs in real-time
Get-Content C:\Logs\IPManager-*.log -Wait -Tail 20
```

## Building from Source

### Requirements

- .NET 8.0 SDK
- Visual Studio 2022 or VS Code (optional)

### Build Commands

```bash
# Restore dependencies
dotnet restore

# Build in Debug mode
dotnet build

# Build in Release mode
dotnet build --configuration Release

# Publish for deployment
dotnet publish --configuration Release
```

## Service Management

### Uninstall the Service

```powershell
# Stop the service first
sc.exe stop IPManagerService

# Delete the service
sc.exe delete IPManagerService
```

Or:

```powershell
.\ipmanager-windows-service.exe uninstall
```

### Check Service Status

```powershell
sc.exe query IPManagerService
```

### View Service Logs (Event Viewer)

1. Open Event Viewer
2. Navigate to: `Windows Logs` → `Application`
3. Look for entries from "IP Manager Windows Service"

## Troubleshooting

### Service Won't Start

1. **Check Permissions**: Ensure the service is running with Administrator privileges
2. **Check Logs**: Review `C:\Logs\IPManager-*.log` for error messages
3. **Verify Configuration**: Ensure `appsettings.json` is valid JSON and in the service directory

### IP Configuration Not Applied

1. **Check Interface Alias**: Verify the `InterfaceAlias` matches your network adapter name:
   ```powershell
   Get-NetAdapter | Select-Object Name, Status
   ```
2. **Check SSID Match**: Ensure the SSID in your configuration exactly matches (case-insensitive) or is contained in the actual SSID
3. **Check Logs**: Review service logs for PowerShell errors
4. **Manual Test**: Try running the PowerShell commands manually to verify they work

### Network Adapter Not Found

- Update the `InterfaceAlias` in your configuration to match your actual adapter name
- Common names: "Wi-Fi", "Ethernet", "Local Area Connection"

## Dependencies

- **Microsoft.Extensions.Hosting** (8.0.1) - Hosting infrastructure
- **Microsoft.Extensions.Hosting.WindowsServices** (8.0.1) - Windows Service support
- **Serilog** (4.3.0) - Structured logging
- **Serilog.Sinks.Console** (6.0.0) - Console logging
- **Serilog.Sinks.File** (7.0.0) - File logging
- **SimpleWifi.netstandard** (2.0.0) - Wi-Fi connection detection

## Security Considerations

- The service requires Administrator privileges to modify network settings
- Ensure the service executable and configuration files are protected from unauthorized modification
- Review logs regularly for any suspicious activity

## License

[Specify your license here]

## Contributing

[Add contribution guidelines if applicable]

## Support

[Add support information or issue tracker link]
