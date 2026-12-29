using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shuttle.Hopper.AzureStorageQueues;
using Shuttle.Hopper.SqlServer.Subscription;
using Shuttle.Hopper.TransportMonitor.SqlServer;

namespace Shuttle.Hopper.TransportMonitor.Server;

internal class Program
{
    private static void Main(string[] args)
    {
        Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);

        var configurationFolder = Environment.GetEnvironmentVariable("CONFIGURATION_FOLDER");

        if (string.IsNullOrEmpty(configurationFolder))
        {
            throw new ApplicationException("Environment variable `CONFIGURATION_FOLDER` has not been set.");
        }

        var appsettingsPath = Path.Combine(configurationFolder, "appsettings.json");

        if (!File.Exists(appsettingsPath))
        {
            throw new ApplicationException($"File '{appsettingsPath}' cannot be accessed/found.");
        }

        Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                var configuration = new ConfigurationBuilder()
                    .AddUserSecrets<Program>()
                    .AddJsonFile(appsettingsPath)
                    .Build();

                services.Configure<TransportMonitorOptions>(configuration.GetSection(TransportMonitorOptions.SectionName));

                var transportMonitorOptions = configuration.GetSection(TransportMonitorOptions.SectionName).Get<TransportMonitorOptions>();

                if (transportMonitorOptions == null)
                {
                    throw new ApplicationException($"Configuration section '{TransportMonitorOptions.SectionName}' cannot be found.");
                }

                var pigeonSection = configuration.GetSection(PigeonOptions.SectionName);

                if (pigeonSection.Exists())
                {
                    var pigeonOptions = pigeonSection.Get<PigeonOptions>() ?? new PigeonOptions();

                    if (string.IsNullOrWhiteSpace(pigeonOptions.Channel))
                    {
                        throw new ApplicationException($"Configuration value '{PigeonOptions.SectionName}:Channel' is required when the Pigeon section is present.");
                    }

                    if (string.IsNullOrWhiteSpace(pigeonOptions.Sender))
                    {
                        throw new ApplicationException($"Configuration value '{PigeonOptions.SectionName}:Sender' is required when the Pigeon section is present.");
                    }

                    if (pigeonOptions.Recipients.Count == 0 || pigeonOptions.Recipients.Any(string.IsNullOrWhiteSpace))
                    {
                        throw new ApplicationException($"Configuration value '{PigeonOptions.SectionName}:Recipients' requires at least one non-empty recipient when the Pigeon section is present.");
                    }

                    services
                        .Configure<PigeonOptions>(pigeonSection)
                        .AddSingleton<ITransportNotifier, PigeonTransportNotifier>();
                }
                else
                {
                    services.AddSingleton<ITransportNotifier, EventTransportNotifier>();
                }

                services
                    .AddSingleton<IConfiguration>(configuration)
                    .AddSingleton<IProcessTracker, ProcessTracker>()
                    .AddTransportMonitor()
                    .UseSqlServer(options =>
                    {
                        configuration.GetSection(TransportMonitorOptions.SectionName).Bind(options);

                        options.ConnectionString = configuration.GetConnectionString("Automation") ?? throw new ApplicationException("Missing connection string 'Automation'.");
                    })
                    .Services
                    .AddHopper(options =>
                    {
                        configuration.GetSection(HopperOptions.SectionName).Bind(options);
                    })
                    .AddMessageHandlersFrom(typeof(Program).Assembly)
                    .UseSqlServerSubscription(options =>
                    {
                        configuration.GetSection(SqlServerSubscriptionOptions.SectionName).Bind(options);

                        if (string.IsNullOrWhiteSpace(options.ConnectionString))
                        {
                            options.ConnectionString = configuration.GetConnectionString("Automation") ?? throw new ApplicationException("Missing connection string 'Automation'.");
                        }
                    })
                    .UseAzureStorageQueues(builder =>
                    {
                        builder.Configure("azure", options =>
                        {
                            configuration.GetSection($"{AzureStorageQueueOptions.SectionName}").Bind(options);

                            if (string.IsNullOrWhiteSpace(options.StorageAccount))
                            {
                                options.ConnectionString = configuration.GetConnectionString("azure") ?? throw new ApplicationException("Missing connection string 'azure'.");
                            }
                        });
                    });
            })
            .Build()
            .Run();
    }
}