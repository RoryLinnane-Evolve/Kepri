using Microsoft.EntityFrameworkCore;
using KepriAPI.Models;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Supabase;
using Microsoft.Extensions.Logging;
using Npgsql;
using System.Data;
using KepriAPI.Services.Caching;
using Microsoft.AspNetCore.Authorization;
using KepriAPI.Services.Inverter;

using Quartz;
using KepriAPI.Models.DB;

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Add logging
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole();

    // Add services to the container.
    builder.Services.AddControllers();

    var url = builder.Configuration["Database:Url"];
    var key = builder.Configuration["Database:PublicKey"];
    var options = new SupabaseOptions
    {
        AutoRefreshToken = true,
        AutoConnectRealtime = true,
    };

    // Note the creation as a singleton.
    builder.Services.AddSingleton(provider => new Client(url, key, options));
    builder.Services.AddScoped<IDbConnection>(provider=>new NpgsqlConnection(builder.Configuration.GetConnectionString("DefaultConnection")));
    builder.Services.AddDbContext<KepriDbContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
    );

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<IAuthorizationHandler, RoleAuthorizationHandler>();
    builder.Services.AddHostedService<AnalyticsCollectionService>();


    //Adding quartz service
    // builder.Services.AddQuartz(q=>{ 
    //     var jobKey = JobKey.Create("night-charging");
        
    //     q.AddJob<ChargingPlannerJob>(jobKey)
    //         .AddTrigger(opts => opts
    //             .ForJob(jobKey)
    //             .WithIdentity("night-charging-trigger")
    //             .StartNow()
    //             //.WithSchedule(CronScheduleBuilder.DailyAtHourAndMinute(23,03))
    //     );

    //     q.UseSimpleTypeLoader();
    //     // q.UsePersistentStore(s =>
    //     // {
    //     //     s.UsePostgres(pgOptions =>
    //     //     {
    //     //         pgOptions.ConnectionString = builder.Configuration.GetConnectionString("Quartz")!;
    //     //         pgOptions.TablePrefix = "qrtz_";
    //     //     });
    //     //     s.UseNewtonsoftJsonSerializer();
    //     // });
    // });

    // builder.Services.AddQuartzHostedService(options =>
    // {
    //     options.WaitForJobsToComplete = true;
    // });


    //policies for auth so I can tag them onto the endpoints
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("admin", policy => policy.Requirements.Add(new RoleRequirement(3)));
        options.AddPolicy("installer", policy => policy.Requirements.Add(new RoleRequirement(2)));
    });

    var bytes = Encoding.UTF8.GetBytes(builder.Configuration["Authentication:JwtSecret"]);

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

    //Allowing origins, should probably change this
    var  MyAllowSpecificOrigins = "_myAllowSpecificOrigins";
    builder.Services.AddCors(options =>
    {
        options.AddPolicy(name: MyAllowSpecificOrigins,
            policy  =>
            {
                policy.WithOrigins("http://localhost:3000", "http://192.168.0.21:3000")
                    .AllowAnyMethod()
                    .AllowAnyHeader();
        });
    });

    //Adding swagger for people to be able to see the endpoints
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();

    //Adding redis for caching
    builder.Services.AddStackExchangeRedisCache(options=>{
        options.Configuration=builder.Configuration.GetConnectionString("Redis");
        options.InstanceName="KepriCache";
    });
    
    //Adding the redis caching service
    builder.Services.AddScoped<IRedisCacheService,RedisCacheService>();    

    var app = builder.Build();

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();
    }

    app.UseHttpsRedirection();
    app.UseAuthorization();

    // More swagger shit
    // Enable middleware to serve Swagger UI (HTML, JS, CSS, etc.),
    // specifying the Swagger JSON endpoint.
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "KepriAPI V1");
        c.RoutePrefix = string.Empty; // Set Swagger UI at the app's root
    });


    //allowing from frontend dev env
    app.UseCors(MyAllowSpecificOrigins);

    // Maps the controllers in the Controllers folder
    app.MapControllers();
    app.Run();
}
catch (Exception ex)
{
    Console.WriteLine($"An error occurred: {ex.Message}");
    Console.WriteLine(ex.StackTrace);
    throw;
}