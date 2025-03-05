using Microsoft.EntityFrameworkCore;
using KepriAPI.Models;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Supabase;
try
{
    var builder = WebApplication.CreateBuilder(args);

    // Add services to the container.
    builder.Services.AddControllers();

    var url = builder.Configuration["Database:Url"]!;
    var key = builder.Configuration["Database:PublicKey"];
    var options = new SupabaseOptions
    {
        AutoRefreshToken = true,
        AutoConnectRealtime = true,
        // SessionHandler = new SupabaseSessionHandler() <-- This must be implemented by the developer
    };

    // Note the creation as a singleton.
    builder.Services.AddSingleton(provider => new Client(url, key, options));

    // Add the Auth to the services
    builder.Services.AddAuthorization();
    string x;
    try
    {
        x = builder.Configuration["Authentication:JwtSecret"];
    }
    catch (Exception ex)
    {
        Console.WriteLine("The JwtSecret couldnt be found");
        return;
    }
    var bytes = Encoding.UTF8.GetBytes(x);

    //Adding bearer auth to th api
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

    // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();

    // Register the charging service
    //builder.Services.AddHostedService<ChargingAlgoService>();



    var app = builder.Build();

    app.MapGet("/", () => "Hello World!");

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseHttpsRedirection();

    app.UseAuthorization();

    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Console.WriteLine(ex.Message);
}