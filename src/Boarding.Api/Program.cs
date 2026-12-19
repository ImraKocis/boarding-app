using Boarding.Api;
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

// TODO F14: no exception handler - a bad clock file or locked database gives the reader a bare 500.
var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope()) {
    await DemoData.InitializeAsync(scope.ServiceProvider.GetRequiredService<BoardingDbContext>());
}
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
app.Run();

public partial class Program { }
