using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Serilog;
using System;
using System.IO;

namespace MRIImport
{
    public class Program
    {
        public static void Main(string[] args)
        {

            string apppath = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            Directory.SetCurrentDirectory(apppath);


            IConfiguration configuration = new ConfigurationBuilder()
            .AddJsonFile($"{apppath}\\appSettings.json", true, true)
            .Build();

            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(configuration)
                .Enrich.FromLogContext()
                .WriteTo.File($@"C:\inetpub\wwwroot\MRIImport\Logs\logs.txt")
                .CreateLogger();

            Serilog.Log.Information($"Current directory set to {apppath}");

            try
            {

                CreateHostBuilder(args).Build().Run();
            }
            catch (Exception )
            {
            }

        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                }).UseSerilog();
    }
}
