using Oreel.Api.Hosting;
using Oreel.Api.ModuleRegistration;
using Oreel.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddOreelApi(builder.Configuration)
    .AddOreelModules(builder.Configuration);

var app = builder.Build();

// Schema changes only ever come from the modules' EF migrations.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.Services.MigrateModuleDatabasesAsync();
}

app.UseOreelApi();
app.MapOreelModules();

await app.RunAsync();

/// <summary>Entry point, exposed for WebApplicationFactory in integration tests.</summary>
public partial class Program;
