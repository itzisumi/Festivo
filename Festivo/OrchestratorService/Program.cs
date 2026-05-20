using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OrchestratorService;
using OrchestratorService.Database.Context;
using OrchestratorService.Messaging;
using OrchestratorService.Services;
using Shared.RabbitMq;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName)
);
builder.Services.AddSingleton<IRabbitMqConnectionProvider, RabbitMqConnectionProvider>();

var orchestratorDbConnection =
    builder.Configuration.GetConnectionString("OrchestratorDb") ??
    "server=localhost;port=3306;database=OrchestratorServicedb;user id=Orchestrator;password=Orchestrator";

var ticketServiceBaseUrl =
    builder.Configuration["Services:TicketServiceBaseUrl"] ??
    "http://localhost:5007/";
var callbackServiceBaseUrl =
    builder.Configuration["Services:CallbackServiceBaseUrl"] ??
    "http://localhost:5002/";
var callbackServiceTimeoutSeconds =
    builder.Configuration.GetValue("Services:CallbackServiceTimeoutSeconds", 2);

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

builder.Services.AddDbContextFactory<Context>(options =>
{
    options.UseMySql(
        orchestratorDbConnection,
        ServerVersion.Parse("8.1.0-mysql"),
        mySqlOptions => mySqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorNumbersToAdd: null
        )
    );
});
builder.Services.AddSingleton<ISagaStore, DbSagaStore>();

builder.Services.AddHttpClient("TicketService", client =>
{
    client.BaseAddress = new Uri(ticketServiceBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(3);
});
builder.Services.AddHttpClient<CallbackServiceCaller>(client =>
{
    client.BaseAddress = new Uri(callbackServiceBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(callbackServiceTimeoutSeconds);
});
builder.Services.AddSingleton<SagaEventPublisher>();
builder.Services.AddHostedService<EntrySagaConsumer>();


var app = builder.Build();
app.UseCors("AllowWebApp");

using (var scope = app.Services.CreateScope())
{
    var options = scope.ServiceProvider
        .GetRequiredService<IOptions<RabbitMqOptions>>()
        .Value;

    var provider = scope.ServiceProvider.GetRequiredService<IRabbitMqConnectionProvider>();
    await RabbitMqBootstrapper.InitializeAsync(options, provider);
    var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<Context>>();

    const int maxDbRetries = 60;
    var dbInitialized = false;

    for (var attempt = 1; attempt <= maxDbRetries; attempt++)
    {
        try
        {
            await using var dbContext = await dbFactory.CreateDbContextAsync();
            await dbContext.Database.EnsureCreatedAsync();
            dbInitialized = true;
            break;
        }
        catch (Exception) when (attempt < maxDbRetries)
        {
            Console.WriteLine($"Database not ready, retrying ({attempt}/{maxDbRetries})...");
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
    }

    if (!dbInitialized)
    {
        throw new InvalidOperationException("Database initialization failed after retries.");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapGet("/health", () => Results.Ok("OK"));

app.Run();
