using Oreel.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddOreelWorker(builder.Configuration);

var host = builder.Build();
host.Run();
