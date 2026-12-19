using Boarding.Api;
using Boarding.Api.Controllers;
using Boarding.Application.Interfaces;
using Boarding.Application.Validations.Commands;
using Boarding.Application.Validations.Queries;
using Boarding.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var database = builder.Configuration.GetConnectionString("Boarding") ?? "Data Source=boarding.db";
builder.Services.AddDbContext<BoardingDbContext>(options => options.UseSqlite(database));
builder.Services.AddScoped<IBoardingDbContext>(services => services.GetRequiredService<BoardingDbContext>());
builder.Services.AddScoped<ValidateTicketCommandHandler>();
builder.Services.AddScoped<GetHistoryQueryHandler>();
builder.Services.AddSingleton<TimeProvider>(builder.Configuration["Demo:ClockFile"] is { Length: > 0 } path
    ? new DemoTimeProvider(path) : TimeProvider.System);
builder.Services.AddControllers();
// Only the support page may call the API from a browser; other web origins get no CORS approval.
// The page reads the next-page cursor from a custom header, so that header must be exposed to it.
var supportPageOrigins = builder.Configuration.GetSection("SupportPage:Origins").Get<string[]>() ?? [];
builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
    .WithOrigins(supportPageOrigins)
    .WithMethods("GET")
    .WithExposedHeaders(HistoryPageExtensions.NextBeforeHeader)));

// TODO F14: no exception handler - a bad clock file or locked database gives the reader a bare 500.
var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope()) {
    await DemoData.InitializeAsync(scope.ServiceProvider.GetRequiredService<BoardingDbContext>());
}
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors();
app.MapControllers();
app.Run();

public partial class Program { }
