using System;
using System.Data;
using System.Security.Claims;
using System.Text;
using Kepri.API.Models;
using Kepri.API.Services.Inverter;
using Kepri.Domain.Inverters;
using Kepri.Infrastructure.BackgroundJobs.Battery;
using Kepri.Infrastructure.Caching;
using Kepri.Infrastructure.DB;
using Kepri.Infrastructure.Inverters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Quartz;
using Quartz.Impl.AdoJobStore;
using Supabase;

namespace Kepri.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static void AddInfrastructure(this WebApplicationBuilder builder)
    {
        //Adding redis for caching
        builder.Services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = builder.Configuration.GetConnectionString("Redis");
            options.InstanceName = "KepriCache";
        });

        // Adds the factory for the inverter httpclients to bypass the ssl error
        builder.Services.AddHttpClient("InverterClient").ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler()
        {
            ServerCertificateCustomValidationCallback = (z, x, c, v) =>
            {
                return true;
            }
        });

        //Adding the redis caching service
        builder.Services.AddScoped<IRedisCacheService, RedisCacheService>();

        //Adds a custom authorization handler for custom role policies

        builder.Services.AddScoped<IAuthorizationHandler, RoleAuthorizationHandler>();

        //Sets the Analytics collection service running to collect the data from the inverters every 5 minutes 
        if(builder.Environment.IsProduction())
            builder.Services.AddHostedService<AnalyticsCollectionService>();
        

        StringCrypto.SetEncryptionConfiguration(builder.Configuration);

        //Adding the Efcore dbcontext
        builder.Services.AddDbContext<KepriDBContext>(options => 
            options.UseNpgsql(
                builder.Configuration.GetConnectionString("DefaultConnection"),
                npgsqlOptions => npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(30),
                    errorCodesToAdd: null
                )
            )
        );
    
        //Adding the Efcore dbcontext for quartz
        builder.Services.AddDbContext<QuartzDbContext>(options =>
            options.UseNpgsql(
                builder.Configuration.GetConnectionString("DefaultConnection"),
                npgsqlOptions => npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(30),
                    errorCodesToAdd: null
                )
            )
        );

        //adds a db connection in case you need to run raw sql
        builder.Services.AddScoped<IDbConnection>(provider => new NpgsqlConnection(builder.Configuration.GetConnectionString("DefaultConnection")));

        builder.Services.AddQuartz(q =>
        {
            q.UseSimpleTypeLoader();

            q.UsePersistentStore(c => {
                c.UsePostgres(postgresOptions=>{
                    postgresOptions.UseDriverDelegate<PostgreSQLDelegate>();
                    postgresOptions.ConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
                    postgresOptions.TablePrefix = "qrtz_";
                });
                c.UseNewtonsoftJsonSerializer();
            });
        });

        builder.Services.AddQuartzHostedService(options =>
        {
            options.WaitForJobsToComplete = true;
        });

        builder.Services.AddSingleton(provider =>
        {
            var schedulerFactory = provider.GetRequiredService<ISchedulerFactory>();
            return schedulerFactory.GetScheduler().Result;
        });


        // Register HttpClientFactory
        builder.Services.AddScoped<IInverterFactory, InverterFactory>();

        //policies for auth so I can tag them onto the endpoints
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("admin", policy => policy.Requirements.Add(new RoleRequirement(3)));
            options.AddPolicy("installer", policy => policy.Requirements.Add(new RoleRequirement(2)));
        });

        var bytes = Encoding.UTF8.GetBytes(builder.Configuration["Authentication:JwtSecret"]!);

        // Adding bearer auth to the API
        builder.Services.AddAuthentication().AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters()
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(bytes),
                ValidAudience = builder.Configuration["Authentication:ValidAudience"],
                ValidIssuer = builder.Configuration["Authentication:ValidIssuer"]
            };
        });
        builder.Services.AddHostedService<QuartzJobInitializerService>();
    }
}
