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
using KepriAPI.Services;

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
        // SessionHandler = new SupabaseSessionHandler() <-- This must be implemented by the developer
    };

    // Note the creation as a singleton.
    builder.Services.AddSingleton(provider => new Client(url, key, options));
    builder.Services.AddScoped<IDbConnection>(provider=>new NpgsqlConnection(builder.Configuration.GetConnectionString("DefaultConnection")));
    builder.Services.AddHostedService<AnalyticsCollectionService>();
    // Add the Auth to the services
    builder.Services.AddAuthorization();

    string jwtSecret = builder.Configuration["Authentication:JwtSecret"];
    if (string.IsNullOrEmpty(jwtSecret))
    {
        throw new InvalidOperationException("The JwtSecret is not set in the configuration.");
    }

    var bytes = Encoding.UTF8.GetBytes(jwtSecret);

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
    // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();
    builder.Services.AddStackExchangeRedisCache(options=>{
        options.Configuration=builder.Configuration.GetConnectionString("Redis");
        options.InstanceName="KepriCache";
    });
    
    builder.Services.AddScoped<IRedisCacheService,RedisCacheService>();
    

    var app = builder.Build();

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();
    }

    app.UseHttpsRedirection();
    app.UseAuthorization();

    // Enable middleware to serve generated Swagger as a JSON endpoint.
    app.UseSwagger();
    //allowing from frontend dev env
    app.UseCors(MyAllowSpecificOrigins);

    // Enable middleware to serve Swagger UI (HTML, JS, CSS, etc.),
    // specifying the Swagger JSON endpoint.
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "KepriAPI V1");
        c.RoutePrefix = string.Empty; // Set Swagger UI at the app's root
    });

    app.MapControllers();
    app.Run();
}
catch (Exception ex)
{
    Console.WriteLine($"An error occurred: {ex.Message}");
    Console.WriteLine(ex.StackTrace);
    throw;
}