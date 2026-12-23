using Boarding.Api;
using Boarding.Application;
using Boarding.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services
    .AddInfrastructure(builder.Configuration.GetConnectionString("Boarding") ?? "Data Source=boarding.db")
    .AddApplication(builder.Configuration.OperatorTimeZone())
    .AddClock(builder.Configuration)
    .AddSupportPageCors(builder.Configuration)
    .AddProblemDetails()
    .AddRequestLogging()
    .AddControllers();

var app = builder.Build();
await app.InitializeDemoDataAsync();
// Outermost, so it logs every request with the status the client really got, 500s included.
app.UseHttpLogging();
// Next, so it catches failures from everything below: logs them, replies with a JSON problem.
app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors();
app.MapControllers();
// 200 "Healthy" or 503 "Unhealthy", the cause only in the log.
app.MapHealthChecks("/health");
app.Run();

public partial class Program { }
