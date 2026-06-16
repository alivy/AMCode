using AMApi.Data;
using AMApi.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var apiBaseUrl = builder.Configuration["DidSSO:ApiBaseUrl"]
    ?? throw new InvalidOperationException("DidSSO:ApiBaseUrl is required in configuration");
builder.Services.AddHttpClient("amapi", c => c.BaseAddress = new Uri(apiBaseUrl));

builder.Services.AddSingleton<AmApiClient>();

var dbPath = builder.Configuration["Database:Path"] ?? "DB/amapi.db";
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(dbPath))!);
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite($"Data Source={dbPath}"));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();

app.Run();

public partial class Program { }
