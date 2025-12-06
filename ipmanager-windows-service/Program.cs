using ipmanager_windows_service;
using Serilog;

namespace ipmanager_windows_service
{
    public class Program        
    {
        public static void Main(string[] args)
        {
            // Configure Serilog
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.Console()
                .WriteTo.File(
                    path: "C:\\Logs\\IPManager-.log", // log file location
                    rollingInterval: RollingInterval.Day,      // daily rolling logs
                    retainedFileCountLimit: 2,               // keep 14 days
                    shared: true)
                .CreateLogger();

            try
            {
                CreateHostBuilder(args).Build().Run();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Service terminated unexpectedly");
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .UseWindowsService()
                .UseSerilog()
                .ConfigureServices((hostContext, services) =>
                {
                    // Bind WifiConfig directly to root
                    services.Configure<WifiConfig>(hostContext.Configuration);
                    services.AddHostedService<Worker>();
                });
    }
}