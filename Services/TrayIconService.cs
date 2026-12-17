using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;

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
        using var menu = new ContextMenuStrip { Renderer = new CleanMenuRenderer() };
        menu.Opened += (s, e) =>
        {
            int round = 3; // زوايا دائرية (ويندوز 11)
            DwmSetWindowAttribute(menu.Handle, 33, ref round, sizeof(int));
        };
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

        menu.Items.Add(new ToolStripSeparator());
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

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (s, e) => _lifetime.StopApplication());

        foreach (var item in menu.Items.OfType<ToolStripMenuItem>())
            item.Padding = new Padding(0, 6, 0, 6);

        menu.Padding = new Padding(0, 6, 0, 6);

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

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    private class CleanMenuRenderer : ToolStripProfessionalRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            => e.Graphics.Clear(Color.FromArgb(249, 249, 249));

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected) return;

            var r = new Rectangle(6, 1, e.Item.Width - 12, e.Item.Height - 2);
            int d = 6; // قطر الزاوية
            using var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();

            using var brush = new SolidBrush(Color.FromArgb(234, 234, 234));
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.FillPath(brush, path);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using var pen = new Pen(Color.FromArgb(225, 225, 225));
            int y = e.Item.Height / 2;
            e.Graphics.DrawLine(pen, 12, y, e.Item.Width - 12, y);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            var r = e.TextRectangle;
            e.TextRectangle = new Rectangle(r.X, 0, r.Width, e.Item.Height);
            e.TextFormat |= TextFormatFlags.VerticalCenter;
            base.OnRenderItemText(e);
        }
    }
}