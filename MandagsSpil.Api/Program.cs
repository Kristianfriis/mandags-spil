using System.Text.Json.Serialization;
using MandagsSpil.Api.Endpoints;
using MandagsSpil.Api.Hubs;
using MandagsSpil.Api.Infrastructure.Persistence;
using MandagsSpil.Api.Services;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddSingleton<LobbyStateService>();

builder.Services.AddDbContext<WeaponDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Weapons")));

builder.Services.AddScoped<IWeaponService, WeaponService>();

builder.Services.AddSignalR();

builder.Services.AddResponseCompression(opts =>
{
    opts.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
        ["application/octet-stream"]);
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
        builder.AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .SetIsOriginAllowed(_ => true);
    });
});


var app = builder.Build();

app.MapGet("/cod2/classes", (LobbyStateService lobbyStateService) => lobbyStateService.ClassesByNation);

app.MapWeaponsEndpoints();

// Configure the HTTP request pipeline.
app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

app.UseCors("AllowAll");

app.UseResponseCompression();

app.MapHub<LobbyHub>("/lobbyhub");

app.Run();