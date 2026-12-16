using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace riglink.Services;

public class TrayIconService : IHostedService
{
    private readonly IHostApplicationLifetime _lifetime;
    private readonly IServer _server;
    private Thread? _thread;

    public TrayIconService(IHostApplicationLifetime lifetime, IServer server)
    {
        _lifetime = lifetime;
        _server = server;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _thread = new Thread(RunTray);
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        return Task.CompletedTask;
    }

    private void RunTray()
    {
        using var menu = new ContextMenuStrip();
        using var icon = new NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!),
            Text = "RigLink",
            ContextMenuStrip = menu
        };

        menu.Items.Add("Open dashboard", null, (s, e) =>
            Process.Start(new ProcessStartInfo($"http://localhost:{GetPort()}")
            {
                UseShellExecute = true
            }));

        menu.Items.Add("Copy link", null, (s, e) =>
        {
            var ip = GetLanIp();
            var message = "No network connection";
            if (ip != null)
            {
                message = $"http://{ip}:{GetPort()}";
                Clipboard.SetText(message);
            }
            icon.ShowBalloonTip(3000, "RigLink", message, ToolTipIcon.Info);
        });

        menu.Items.Add("Exit", null, (s, e) => _lifetime.StopApplication());

        icon.Visible = true;
        Application.Run();
    }

    // المنفذ الذي يعمل عليه السيرفر فعلياً
    private int GetPort()
    {
        var address = _server.Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return BindingAddress.Parse(address).Port;
    }

    // عنوان كرت الشبكة المتصل بالراوتر
    private static string? GetLanIp() =>
        NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up
                && (n.NetworkInterfaceType == NetworkInterfaceType.Ethernet
                    || n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                && n.GetIPProperties().GatewayAddresses.Count > 0)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
            ?.Address.ToString();

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Application.Exit();
        _thread?.Join();
        return Task.CompletedTask;
    }
}