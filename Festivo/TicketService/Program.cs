using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shared.RabbitMq;
using TicketService.Database.DbContext;
using TicketService.Database.Repositories;
using TicketService.Messaging;
using TicketService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<EventPublisher>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var ticketDbConnection =
    builder.Configuration.GetConnectionString("TicketDb") ??
    "server=localhost;port=3306;database=TicketServicedb;user id=Ticket;password=Ticket";

builder.Services.AddDbContext<TicketService.Database.DbContext.Context>(options =>
{
    options.UseMySql(
        ticketDbConnection,
        ServerVersion.Parse("8.1.0-mysql")
    );
});
builder.Services.AddScoped<TicketRepository>();
builder.Services.AddScoped<OutboxRepository>();
builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName)
);
builder.Services.AddSingleton<IRabbitMqConnectionProvider, RabbitMqConnectionProvider>();
builder.Services.AddScoped<TicketService.Services.TicketService>();
builder.Services.AddHostedService<TicketServiceBackground>(sp=>new TicketServiceBackground(new OutboxRepository(new Context()),sp.GetService<EventPublisher>()));
var useMigrations = builder.Configuration.GetValue("Database:UseMigrations", true);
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
    
    await using var dbContext = scope.ServiceProvider.GetRequiredService<Context>();
    var migrated = false;
    while (!migrated)
    {
        try
        {
            if (useMigrations)
            {
                dbContext.Database.Migrate();
            }
            else
            {
                dbContext.Database.EnsureCreated();
            }
            migrated = true;
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(ex, "Database migration failed, retrying...");
            await Task.Delay(1000);
        }
    }
}

app.MapControllers();
app.MapGet("/health", () => Results.Ok("OK"));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


app.UseHttpsRedirection();
app.Run();
