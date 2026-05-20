using AccessControlService.Database.Repositories;
using AccessControlService.DTOs;
using AccessControlService.Messaging;
using AccessControlService.Services;
using Microsoft.Extensions.Options;
using Shared.RabbitMq;
using AccessControlService.Database.DbContext;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName)
);
builder.Services.AddSingleton<IRabbitMqConnectionProvider, RabbitMqConnectionProvider>();

var accessControlDbConnection =
    builder.Configuration.GetConnectionString("AccessControlDb") ??
    "server=localhost;port=3306;database=AccessControlServicedb;user id=AccessControl;password=AccessControl";
var useMigrations = builder.Configuration.GetValue("Database:UseMigrations", true);

builder.Services.AddDbContext<Context>(options =>
{
    options.UseMySql(
        accessControlDbConnection,
        ServerVersion.Parse("8.1.0-mysql")
    );
});
builder.Services.AddHostedService<TicketEventsConsumer>();
builder.Services.AddScoped<TicketStatusRepository>();
builder.Services.AddScoped<ScanLogRepository>();
builder.Services.AddScoped<GateService>();
builder.Services.AddSingleton<AccessEventSender>();


builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWebApp",
        policy =>
        {
            policy
                .WithOrigins(
                    "http://localhost:5008",
                    "https://localhost:5008"
                )
                .AllowAnyHeader()
                .AllowAnyMethod();
        });
});
var app = builder.Build();
app.UseCors("AllowWebApp");

using (var scope = app.Services.CreateScope())
{
    var options = scope.ServiceProvider
        .GetRequiredService<IOptions<RabbitMqOptions>>()
        .Value;

    var provider = scope.ServiceProvider.GetRequiredService<IRabbitMqConnectionProvider>();
    await RabbitMqBootstrapper.InitializeAsync(options, provider);
    
    await using var dbContext = scope.ServiceProvider.GetService<Context>();
    var connected = false;
    while (!connected)
    {
        if (!dbContext!.Database.CanConnect())
        {
            await Task.Delay(1000);
            continue;
        }

        if (useMigrations)
        {
            dbContext.Database.Migrate();
        }
        else
        {
            dbContext.Database.EnsureCreated();
        }
        connected = true;
    }
}


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();
app.MapGet("/health", () => Results.Ok("OK"));

app.Run();
