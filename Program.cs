using riglink.Options;
using riglink.Services;
using System.Net.NetworkInformation;
using System.Net.Sockets;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.Configure<DashboardOptions>(
    builder.Configuration.GetSection("Dashboard"));
builder.Services.AddSingleton<ISensorSource, SharedMemorySource>();
builder.Services.AddScoped<SnapshotService>();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddHostedService<RigLink.Services.TrayIconService>();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();

app.Lifetime.ApplicationStarted.Register(() =>
{
    var first = app.Urls.FirstOrDefault();
    if (first is null) return;
    var port = new Uri(first.Replace("0.0.0.0", "localhost")
                            .Replace("[::]", "localhost")).Port;

    var addresses = NetworkInterface.GetAllNetworkInterfaces()
        .Where(n => n.OperationalStatus == OperationalStatus.Up
                 && (n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211
                  || n.NetworkInterfaceType == NetworkInterfaceType.Ethernet))
        .SelectMany(n => n.GetIPProperties().UnicastAddresses)
        .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
        .Select(a => a.Address.ToString());

    foreach (var ip in addresses)
        Console.WriteLine($"RigLink on your network: http://{ip}:{port}/");
});

app.Run();
