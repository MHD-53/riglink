using riglink.Options;
using riglink.Services;

System.Windows.Forms.Application.SetHighDpiMode(System.Windows.Forms.HighDpiMode.PerMonitorV2);
System.Windows.Forms.Application.EnableVisualStyles();

// منع تشغيل نسختين
using var mutex = new Mutex(true, "RigLink", out bool isFirstInstance);
if (!isFirstInstance)
{
    System.Windows.Forms.MessageBox.Show(
        "RigLink is already running. Check the icon next to the clock.",
        "RigLink");
    return;
}

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.Configure<DashboardOptions>(
    builder.Configuration.GetSection("Dashboard"));
builder.Services.AddSingleton<ISensorSource, SharedMemorySource>();
builder.Services.AddScoped<SnapshotService>();
builder.Services.AddHostedService<TrayIconService>();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();

app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
        ctx.Context.Response.Headers.CacheControl = "no-cache"
});

app.MapControllers();

app.Run();