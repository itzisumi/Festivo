using Microsoft.Extensions.Options;
using ScheduleService;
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
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

var artistNames = new[]
{
    "Bobby Kane",
    "Jovani Esparza",
    "Amare Potts",
    "Nola Edwards",
    "Allen Hart",
    "Aliana Bennett",
    "Tess Banks",
    "Clinton Shepherd",
    "Theresa Irwin"
};

var stageNames = new[]
{
    "Tony Vale Stage",
    "Marc Phoenix Arena",
    "Maxwell Christy Dome",
    "Logan Cotton Hall",
    "Angel Tempest Stage",
    "Tom Rye Arena",
    "Gordon Wilde Hall",
    "Nick Craig Stage",
    "Allan Gale Arena"
};

app.MapGet("/api/schedule/enriched-info/{ticketCode}", (string ticketCode) =>
{
    if (string.IsNullOrWhiteSpace(ticketCode))
    {
        return Results.BadRequest(new { error = "ticketCode is required" });
    }

    var artist = artistNames[GetStableIndex(ticketCode, artistNames.Length)];
    var stage = stageNames[GetStableIndex(ticketCode + ":stage", stageNames.Length)];

    return Results.Ok(new EnrichedInfo(artist, stage));
});

app.MapGet("/health", () => Results.Ok("OK"));

app.Run();

static int GetStableIndex(string value, int max)
{
    unchecked
    {
        var hash = 17;
        foreach (var ch in value)
        {
            hash = hash * 31 + ch;
        }

        if (hash == int.MinValue)
        {
            hash = 0;
        }

        hash = Math.Abs(hash);
        return hash % max;
    }
}
