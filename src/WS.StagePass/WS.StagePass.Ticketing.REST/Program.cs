var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

var app = builder.Build();

// Configure the HTTP request pipeline.

app.UseAuthorization();

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { service = "WS.StagePass.Ticketing", status = "ok" }));

app.Run();
