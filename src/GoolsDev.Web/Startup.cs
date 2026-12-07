using Azure.Storage.Blobs;
using EspnDataService;
using GoolsDev.Web.Models;
using GoolsDev.Web.Services;
using GoolsDev.Web.Services.Cosmos;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Text.Json;

namespace GoolsDev.Web
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddControllersWithViews();

            services.AddOptions<BmgcFantasyPlayoffsSettings>()
                .BindConfiguration("BmgcFantasyPlayoffsSettings");
            services
                .AddAuthentication()
                .AddGoogle(options =>
                {
                    IConfigurationSection googleAuthNSection =
                        Configuration.GetSection("Authentication:Google");

                    options.ClientId = googleAuthNSection["ClientId"];
                    options.ClientSecret = googleAuthNSection["ClientSecret"];
                });

            services.AddOutputCache(options =>
            {
                options.AddBasePolicy(builder =>
                    builder.Expire(TimeSpan.FromMinutes(5)));
                options.AddPolicy("Expire60m", builder =>
                    builder.Expire(TimeSpan.FromMinutes(60)));
            });

            services.AddMemoryCache()
            .AddSingleton(_ => new BlobServiceClient(Configuration["StorageConnectionString"]))
            .AddSingleton<PickemDataService>();

            services
                .AddSingleton<ICosmosNflGames, CosmosNflGames>()
                .AddSingleton<ICosmosPlayerStats, CosmosPlayerStats>()
                .AddSingleton<ICosmosPickemGames, CosmosPickemGames>()
                .AddSingleton<IEspnNflService, EspnNflService>()
                .AddSingleton(s =>
                {
                    var section = Configuration.GetSection("CosmosSettings");
                    var endpoint = section["DbEndPoint"];
                    var key = section["DBKey"];
                    return new CosmosClient(endpoint, key,
                    new CosmosClientOptions
                    {
                        UseSystemTextJsonSerializerWithOptions = new JsonSerializerOptions
                        {
                            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                            DictionaryKeyPolicy = null
                        }
                    });
                });
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)

        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection()
                .UseStaticFiles()
                .UseRouting()
                .UseAuthorization()
                .UseResponseCaching()
                .UseOutputCache()
                .UseEndpoints(endpoints =>
                {
                    endpoints.MapControllerRoute(
                        name: "default",
                        pattern: "{controller=Home}/{action=Index}/{id?}");
                });
        }
    }
}