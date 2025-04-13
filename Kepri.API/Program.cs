using Microsoft.EntityFrameworkCore;
using Kepri.API.Models;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Supabase;
using Microsoft.Extensions.Logging;
using Npgsql;
using System.Data;
using Kepri.Infrastructure.Caching;
using Microsoft.AspNetCore.Authorization;
using Kepri.API.Services.Inverter;

using Quartz;
using Kepri.Infrastructure.Extensions;
using Microsoft.AspNetCore.Http.HttpResults;

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Add logging
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole();

    // Add services to the container.
    builder.Services.AddControllers();
    

    builder.Services.AddHttpContextAccessor();

    //Debugging
    Console.WriteLine("THIS IS THE CONNSTRING: {connstring}",builder.Configuration["ConnectionStrings:DefaultConnection"]);

    builder.Services.AddInfrastructure(builder.Configuration);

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

    

    var app = builder.Build();

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();
    }



    app.UseHttpsRedirection();
    app.UseAuthentication();
    app.UseAuthorization();

    // More swagger shit
    // Enable middleware to serve Swagger UI (HTML, JS, CSS, etc.),
    // specifying the Swagger JSON endpoint.
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Kepri.API V1");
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
