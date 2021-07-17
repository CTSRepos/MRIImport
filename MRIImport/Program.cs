using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

using Serilog;
using System;

namespace MRIImport
{
    public class Program
    {
        public static void Main(string[] args)
        {

            var logger = new LoggerConfiguration()
            .WriteTo.File("Logs/log.txt")
            .Enrich.FromLogContext()
            .CreateLogger();

            try
            {
                CreateHostBuilder(args).Build().Run();

                IConfiguration configuration = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json", true, true)
                .Build();
            }
            catch(Exception ex)
            {
                logger.Error("Error Reading appsettings.json {ex}", ex);
            }

        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .UseSerilog()
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                });
    }
}
