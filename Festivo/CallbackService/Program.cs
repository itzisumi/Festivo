using CallbackService;
using Microsoft.Extensions.Options;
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

var scheduleServiceBaseUrl =
    builder.Configuration["Services:ScheduleServiceBaseUrl"] ??
    "http://localhost:5006/";
var scheduleServiceTimeoutSeconds =
    builder.Configuration.GetValue("Services:ScheduleServiceTimeoutSeconds", 2);

builder.Services.AddHttpClient("ScheduleService", client =>
{
    client.BaseAddress = new Uri(scheduleServiceBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(scheduleServiceTimeoutSeconds);
});
builder.Services.AddScoped<IEnrichedInfoFacade, EnrichedInfoFacade>();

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
}

app.MapGet("/api/enriched-info/{ticketCode}", async (
    string ticketCode,
    IEnrichedInfoFacade facade,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(ticketCode))
    {
        return Results.BadRequest(new { error = "ticketCode is required" });
    }

    var info = await facade.GetEnrichedInfoAsync(ticketCode, cancellationToken);
    return Results.Ok(info);
});


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapGet("/health", () => Results.Ok("OK"));

app.Run();
