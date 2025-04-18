using System;
using System.Data;
using System.Security.Claims;
using System.Text;
using Kepri.API.Models;
using Kepri.API.Services.Inverter;
using Kepri.Domain.Inverters;
using Kepri.Infrastructure.Caching;
//using Kepri.Infrastructure.DB;
using Kepri.Infrastructure.Inverters;
using Kepri.Infrastructure.Services.Inverter;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Quartz;
using Supabase;

namespace Kepri.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        //Adding redis for caching
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = configuration.GetConnectionString("Redis");
            options.InstanceName = "KepriCache";
        });

        // Adds the factory for the inverter httpclients to bypass the ssl error
        services.AddHttpClient("InverterClient").ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler()
        {
            ServerCertificateCustomValidationCallback = (z, x, c, v) =>
            {
                return true;
            }
        });

        // Register HttpClientFactory
        services.AddScoped<IInverterFactory, InverterFactory>();

        //Adding the redis caching service
        services.AddScoped<IRedisCacheService, RedisCacheService>();

        //Adds a custom authorization handler for custom role policies
        services.AddScoped<IAuthorizationHandler, RoleAuthorizationHandler>();

        //Sets the Analytics collection service running to collect the data from the inverters every 5 minutes 
        services.AddHostedService<AnalyticsCollectionService>();

        StringCrypto.SetEncryptionConfiguration(configuration);

        services.AddSingleton(provider => new Client(configuration["Database:Url"]!, configuration["Database:PublicKey"], new SupabaseOptions
        {
            AutoRefreshToken = true,
            AutoConnectRealtime = true,
        }));

        //Adding the Efcore dbcontext
        // services.AddDbContext<KepriDBContext>(options => 
        //     options.UseNpgsql(
        //         configuration.GetConnectionString("DefaultConnection"),
        //         npgsqlOptions => npgsqlOptions.EnableRetryOnFailure(
        //             maxRetryCount: 5,
        //             maxRetryDelay: TimeSpan.FromSeconds(30),
        //             errorCodesToAdd: null
        //         )
        //     )
        // );

        //adds a db connection in case you need to run raw sql
        services.AddScoped<IDbConnection>(provider => new NpgsqlConnection(configuration.GetConnectionString("DefaultConnection")));

        //Adding quartz service
        services.AddQuartz(q =>
        {
            var jobKey = JobKey.Create("night-charging");

            q.AddJob<ChargingPlannerJob>(jobKey)
                .AddTrigger(opts => opts
                    .ForJob(jobKey)
                    .WithIdentity("night-charging-trigger")
                    .StartNow()
                    .WithSchedule(CronScheduleBuilder.DailyAtHourAndMinute(23, 0))
            );

            q.UseSimpleTypeLoader();
        });

        services.AddQuartzHostedService(options =>
        {
            options.WaitForJobsToComplete = true;
        });


        //policies for auth so I can tag them onto the endpoints
        services.AddAuthorization(options =>
        {
            options.AddPolicy("admin", policy => policy.Requirements.Add(new RoleRequirement(3)));
            options.AddPolicy("installer", policy => policy.Requirements.Add(new RoleRequirement(2)));
        });

        var bytes = Encoding.UTF8.GetBytes(configuration["Authentication:JwtSecret"]!);

        // Adding bearer auth to the API
        services.AddAuthentication().AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters()
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(bytes),
                ValidAudience = configuration["Authentication:ValidAudience"],
                ValidIssuer = configuration["Authentication:ValidIssuer"]
            };
        });
    }
}
