using Prometheus;
using StackExchange.Redis;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// 🔹 Configura Redis
var redis = await ConnectionMultiplexer.ConnectAsync("redis:6379");
var db = redis.GetDatabase();

// 🔹 Cria métricas customizadas
var cacheHits = Metrics.CreateCounter("cache_hits_total", "Total de cache hits");
var cacheMisses = Metrics.CreateCounter("cache_misses_total", "Total de cache misses");

// 🔹 Endpoint principal
app.MapGet("/data/{key}", async (string key) =>
{
    var cached = await db.StringGetAsync(key);
    if (cached.HasValue)
    {
        cacheHits.Inc();
        return Results.Ok(new { source = "cache", value = cached.ToString() });
    }

    cacheMisses.Inc();
    // Simula consulta ao "banco"
    var value = $"valor-gerado-{DateTime.UtcNow:HHmmss}";
    await db.StringSetAsync(key, value, TimeSpan.FromMinutes(2));
    return Results.Ok(new { source = "db", value });
});

// 🔹 Expor métricas para o Prometheus
app.MapMetrics(); // cria /metrics

app.Run();
