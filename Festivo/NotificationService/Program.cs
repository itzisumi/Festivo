using Microsoft.Extensions.Options;
using NotificationService.Hubs;
using NotificationService.Messaging;
using Shared.RabbitMq;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSignalR();

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName)
);
builder.Services.AddSingleton<IRabbitMqConnectionProvider, RabbitMqConnectionProvider>();

//builder.Services.AddSingleton<NotificationHub>();
builder.Services.AddHostedService<EventConsumer>();/*
    sp =>
     new EventConsumer(
        sp.GetRequiredService<IOptions<RabbitMqOptions>>(),
        sp.GetRequiredService<NotificationHub>()
        ));
*/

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
                .AllowAnyMethod()
                .AllowCredentials();
        });
});
var app = builder.Build();
app.UseCors("AllowWebApp");
app.MapHub<NotificationHub>("/hubs/notifications");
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
    app.UseSwagger();
    app.UseSwaggerUI();
}

/*app.UseEndpoints(endpoints =>
{
    endpoints.MapControllers();
    endpoints.MapHub<NotificationHub>("/hub");
}); */

//app.UseHttpsRedirection();

app.MapGet("/health", () => Results.Ok("OK"));

app.Run();
