using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}

class MainForm : Form
{
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    readonly WebView2 web = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.Black };
    bool isFullScreen;
    FormWindowState previousState;

    public MainForm()
    {
        Text = "mod";
        BackColor = Color.Black;
        ClientSize = new Size(1200, 800);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(web);
        web.KeyDown += OnKey;
        Load += async (s, e) => await StartAsync();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int dark = 1;
        DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int));
    }

    async Task StartAsync()
    {
        try
        {
            string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "mod");
            var options = new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required");
            var environment = await CoreWebView2Environment.CreateAsync(null, data, options);
            await web.EnsureCoreWebView2Async(environment);
            web.CoreWebView2.ContainsFullScreenElementChanged +=
                (s, e) => SetFullScreen(web.CoreWebView2.ContainsFullScreenElement);
            web.CoreWebView2.Navigate("https://www.tiktok.com/");
        }
        catch (WebView2RuntimeNotFoundException)
        {
            MessageBox.Show("Установи Microsoft Edge WebView2 Runtime:\nhttps://developer.microsoft.com/microsoft-edge/webview2/", "mod");
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка: " + ex.Message, "mod");
            Close();
        }
    }

    void OnKey(object sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.F11) return;
        SetFullScreen(!isFullScreen);
        e.Handled = true;
    }

    void SetFullScreen(bool on)
    {
        if (on == isFullScreen) return;
        isFullScreen = on;
        if (on)
        {
            previousState = WindowState;
            WindowState = FormWindowState.Normal;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            WindowState = previousState;
        }
    }
}
