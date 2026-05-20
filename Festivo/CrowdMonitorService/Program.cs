using CrowdMonitorService.Domain;
using CrowdMonitorService.Messaging;
using Microsoft.Extensions.Options;
using Shared.RabbitMq;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<StageOccupancyStore>();
builder.Services.AddHostedService<AccessEventsConsumer>();
builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName)
);
builder.Services.AddSingleton<IRabbitMqConnectionProvider, RabbitMqConnectionProvider>();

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


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();
app.MapGet("/health", () => Results.Ok("OK"));

app.Run();
