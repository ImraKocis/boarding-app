using Boarding.Api;
using Boarding.Application;
using Boarding.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services
    .AddInfrastructure(builder.Configuration.GetConnectionString("Boarding") ?? "Data Source=boarding.db")
    .AddApplication(builder.Configuration.OperatorTimeZone())
    .AddClock(builder.Configuration)
    .AddSupportPageCors(builder.Configuration)
    .AddControllers();

// TODO F14: no exception handler - a bad clock file or locked database gives the reader a bare 500.
var app = builder.Build();
await app.InitializeDemoDataAsync();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors();
app.MapControllers();
app.Run();

public partial class Program { }
