using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using Markdig;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace MdLite;

public partial class MainWindow : Window
{
    private const string AppUrl = "https://app.local/index.html";

    // DisableHtml: raw HTML inside a .md file is shown as text, never executed.
    private readonly MarkdownPipeline _pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .UseYamlFrontMatter()
        .DisableHtml()
        .Build();

    // Editors often raise several events per save, so reload after a short pause.
    private readonly DispatcherTimer _reload = new() { Interval = TimeSpan.FromMilliseconds(300) };

    private FileSystemWatcher? _watcher;
    private string? _file;
    private string? _folder;
    private bool _ready;

    public MainWindow()
    {
        InitializeComponent();
        _reload.Tick += (_, _) => { _reload.Stop(); Render(); };
        Loaded += async (_, _) => await InitAsync();
        Closed += (_, _) => _watcher?.Dispose();
    }

    private async Task InitAsync()
    {
        try
        {
            var data = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData), "MdLite");
            var env = await CoreWebView2Environment.CreateAsync(userDataFolder: data);
            await Web.EnsureCoreWebView2Async(env);
        }
        catch (Exception ex)
        {
            MessageBox.Show("WebView2 could not start:\n" + ex.Message, "MdLite");
            Close();
            return;
        }

        var core = Web.CoreWebView2;
        core.SetVirtualHostNameToFolderMapping("app.local",
            Path.Combine(AppContext.BaseDirectory, "web"),
            CoreWebView2HostResourceAccessKind.Allow);

        core.NavigationStarting += (_, e) => e.Cancel = !e.Uri.StartsWith(AppUrl);
        core.NewWindowRequested += (_, e) => e.Handled = true;
        core.NavigationCompleted += (_, _) => { _ready = true; Render(); Web.Focus(); };
        core.WebMessageReceived += OnMessage;

        var args = Environment.GetCommandLineArgs();
        if (args.Length > 1 && File.Exists(args[1])) Open(args[1]);
        else core.Navigate(AppUrl);
    }

    private void Open(string path)
    {
        _file = Path.GetFullPath(path);
        var folder = Path.GetDirectoryName(_file)!;

        _watcher?.Dispose();
        _watcher = new FileSystemWatcher(folder, Path.GetFileName(_file))
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size
        };
        _watcher.Changed += OnFileChanged;
        _watcher.Created += OnFileChanged;
        _watcher.Renamed += OnFileChanged;
        _watcher.EnableRaisingEvents = true;

        Title = $"{Path.GetFileName(_file)} - MdLite";

        if (_ready && folder == _folder) { Render(); return; }

        // A new folder: remap it (for relative images) and reload the page.
        _folder = folder;
        _ready = false;
        Web.CoreWebView2.SetVirtualHostNameToFolderMapping("doc.local", folder,
            CoreWebView2HostResourceAccessKind.Allow);
        Web.CoreWebView2.Navigate(AppUrl + "?t=" + DateTime.Now.Ticks);
    }

    private void OnFileChanged(object sender, FileSystemEventArgs e) =>
        Dispatcher.BeginInvoke(() => { _reload.Stop(); _reload.Start(); });

    private void Render()
    {
        if (!_ready || _file is null) return;
        try
        {
            using var stream = new FileStream(_file, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            var source = new StreamReader(stream).ReadToEnd();
            Web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new
            {
                path = _file,
                source,
                html = Markdown.ToHtml(source, _pipeline)
            }));
        }
        catch (IOException) { _reload.Start(); } // still being written
        catch (UnauthorizedAccessException ex) { MessageBox.Show(ex.Message, "MdLite"); }
    }

    private void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!e.Source.StartsWith(AppUrl)) return;
        using var json = JsonDocument.Parse(e.WebMessageAsJson);
        var type = json.RootElement.GetProperty("type").GetString();

        if (type == "open")
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Markdown|*.md;*.markdown|Text|*.txt|All files|*.*"
            };
            if (dialog.ShowDialog(this) == true) Open(dialog.FileName);
        }
        else if (type == "drop")
        {
            if (e.AdditionalObjects.FirstOrDefault() is CoreWebView2File f) Open(f.Path);
        }
        else if (type == "link")
        {
            FollowLink(json.RootElement.GetProperty("href").GetString() ?? "");
        }
    }

    private void FollowLink(string href)
    {
        if (Uri.TryCreate(href, UriKind.Absolute, out var uri) &&
            uri.Scheme is "http" or "https" or "mailto")
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            return;
        }

        // Only other Markdown files are opened locally, never programs.
        if (_folder is null) return;
        var relative = Uri.UnescapeDataString(href.Split('#')[0]);
        var ext = Path.GetExtension(relative).ToLowerInvariant();
        if (ext is not (".md" or ".markdown")) return;
        var target = Path.Combine(_folder, relative);
        if (File.Exists(target)) Open(target);
    }
}
