using System.Text.Json.Serialization;
using FolklorZiri.Api.Services;
using StackExchange.Redis;
var builder = WebApplication.CreateBuilder(args);

// Konekcija ka Redisu – jedna za celu aplikaciju (singleton)
var redisConn = builder.Configuration.GetConnectionString("Redis")!;
builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(redisConn));

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddScoped<FestivalService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();

// Test: da li aplikacija vidi Redis
app.MapGet("/api/health", async (IConnectionMultiplexer redis) =>
{
    var db = redis.GetDatabase();
    var vreme = await db.PingAsync();
    return Results.Ok(new { redis = "radi", pingMs = vreme.TotalMilliseconds });
});

app.Run();