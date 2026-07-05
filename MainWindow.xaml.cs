using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;

namespace Viewer3D
{
    public partial class MainWindow : Window
    {
        private string currentFolderPath = "";
        
        private string SettingsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Viewer3D", "settings.json");

        private class AppSettings
        {
            public string CuraPath { get; set; } = @"C:\Program Files\UltiMaker Cura 5.13.0\UltiMaker-Cura.exe";
            public bool EnableTray { get; set; } = true;
            public bool AutoStart { get; set; } = false;
            public bool TrayStart { get; set; } = false;
            public string DefaultFolder { get; set; } = "";
        }
        
        private AppSettings settings = new AppSettings();

        public MainWindow()
        {
            LoadSettings();
            InitializeComponent();
            InitializeAsync();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            string[] args = Environment.GetCommandLineArgs();
            if (args.Contains("--tray"))
            {
                this.WindowState = WindowState.Minimized;
                this.Hide();
            }
        }

        private void LoadSettings()
        {
            if (File.Exists(SettingsPath))
            {
                try {
                    settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath)) ?? new AppSettings();
                } catch { }
            }
            currentFolderPath = settings.DefaultFolder;
        }

        private void SaveSettings(string curaPath, bool enableTray, bool autoStart, bool trayStart)
        {
            settings.CuraPath = curaPath;
            settings.EnableTray = enableTray;
            settings.AutoStart = autoStart;
            settings.TrayStart = trayStart;

            try {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
                File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings));
            } catch { }

            SetAutoStart(autoStart, trayStart);
        }

        private void SaveFolderSetting(string path)
        {
            settings.DefaultFolder = path;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
                File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings));
            } catch { }
        }

        private void SetAutoStart(bool enable, bool startInTray)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key != null)
                    {
                        string appName = "Viewer3D";
                        string appPath = Process.GetCurrentProcess().MainModule?.FileName ?? "";
                        string args = startInTray ? " --tray" : "";

                        if (enable)
                        {
                            key.SetValue(appName, $"\"{appPath}\"{args}");
                        }
                        else
                        {
                            key.DeleteValue(appName, false);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur autostart: {ex.Message}");
            }
        }

        async void InitializeAsync()
        {
            await webView.EnsureCoreWebView2Async(null);

            string appDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot");
            webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "local.app", appDir, CoreWebView2HostResourceAccessKind.Allow);

            webView.CoreWebView2.WebMessageReceived += CoreWebView2_WebMessageReceived;
            webView.Source = new Uri("http://local.app/index.html");
        }

        private void CoreWebView2_WebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string json = e.TryGetWebMessageAsString();
            if (string.IsNullOrEmpty(json)) return;

            var message = JsonSerializer.Deserialize<JsonElement>(json);

            if (message.TryGetProperty("command", out JsonElement cmdElement))
            {
                string command = cmdElement.GetString()!;
                switch (command)
                {
                    case "AppReady":
                        if (!string.IsNullOrEmpty(currentFolderPath))
                        {
                            SendFileList();
                        }
                        break;
                    case "SelectFolder":
                        SelectFolder();
                        break;
                    case "NavigateFolder":
                        if (message.TryGetProperty("path", out JsonElement navElement))
                        {
                            currentFolderPath = navElement.GetString()!;
                            SaveFolderSetting(currentFolderPath);
                            SendFileList();
                        }
                        break;
                    case "GetSettings":
                        var setMsg = new {
                            type = "SettingsData",
                            curaPath = settings.CuraPath,
                            enableTray = settings.EnableTray,
                            autoStart = settings.AutoStart,
                            trayStart = settings.TrayStart
                        };
                        webView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(setMsg));
                        break;
                    case "SaveSettings":
                        string newCuraPath = message.GetProperty("curaPath").GetString()!;
                        bool enableTray = message.GetProperty("enableTray").GetBoolean();
                        bool autoStart = message.GetProperty("autoStart").GetBoolean();
                        bool trayStart = message.GetProperty("trayStart").GetBoolean();
                        SaveSettings(newCuraPath, enableTray, autoStart, trayStart);
                        break;
                    case "OpenInCura":
                        if (message.TryGetProperty("path", out JsonElement pathElement))
                        {
                            OpenInCura(pathElement.GetString()!);
                        }
                        break;
                    case "LoadSTL":
                        if (message.TryGetProperty("path", out JsonElement stlPathEl))
                        {
                            LoadSTL(stlPathEl.GetString()!);
                        }
                        break;
                    case "Load3MF":
                        if (message.TryGetProperty("path", out JsonElement tmfPathEl))
                        {
                            Load3MF(tmfPathEl.GetString()!);
                        }
                        break;
                    case "LoadSVG":
                        if (message.TryGetProperty("path", out JsonElement svgPathEl))
                        {
                            LoadSVG(svgPathEl.GetString()!);
                        }
                        break;
                }
            }
        }

        private void LoadSTL(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    string base64 = Convert.ToBase64String(bytes);
                    var response = new {
                        type = "STLData",
                        data = base64
                    };
                    webView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(response));
                }
                else
                {
                    SendError("Le fichier STL n'existe pas ou est introuvable.");
                }
            }
            catch (Exception ex)
            {
                SendError(ex.Message);
            }
        }

        private void Load3MF(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    string base64 = Convert.ToBase64String(bytes);
                    var response = new {
                        type = "3MFData",
                        data = base64
                    };
                    webView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(response));
                }
                else
                {
                    SendError("Le fichier 3MF n'existe pas ou est introuvable.");
                }
            }
            catch (Exception ex)
            {
                SendError(ex.Message);
            }
        }

        private void LoadSVG(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    string base64 = Convert.ToBase64String(bytes);
                    var response = new {
                        type = "SVGData",
                        data = base64
                    };
                    webView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(response));
                }
                else
                {
                    SendError("Le fichier SVG n'existe pas ou est introuvable.");
                }
            }
            catch (Exception ex)
            {
                SendError(ex.Message);
            }
        }

        private void SendError(string msg)
        {
            var response = new { type = "Error", message = msg };
            webView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(response));
        }

        private void SelectFolder()
        {
            using (var dialog = new System.Windows.Forms.FolderBrowserDialog())
            {
                dialog.Description = "Sélectionnez le dossier contenant vos modèles 3D";
                dialog.SelectedPath = currentFolderPath;
                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    currentFolderPath = dialog.SelectedPath;
                    SaveFolderSetting(currentFolderPath);
                    SendFileList();
                }
            }
        }

        private void SendFileList()
        {
            if (string.IsNullOrEmpty(currentFolderPath) || !Directory.Exists(currentFolderPath)) return;

            var dirInfo = new DirectoryInfo(currentFolderPath);
            var items = new System.Collections.Generic.List<object>();

            if (dirInfo.Parent != null)
            {
                items.Add(new { name = "..", path = dirInfo.Parent.FullName, isDirectory = true, extension = "" });
            }

            foreach (var dir in Directory.GetDirectories(currentFolderPath))
            {
                items.Add(new { name = Path.GetFileName(dir), path = dir, isDirectory = true, extension = "" });
            }

            var files = Directory.GetFiles(currentFolderPath)
                .Where(f => f.EndsWith(".stl", StringComparison.OrdinalIgnoreCase) || 
                            f.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) ||
                            f.EndsWith(".3mf", StringComparison.OrdinalIgnoreCase))
                .Select(f => new 
                { 
                    name = Path.GetFileName(f), 
                    path = f, 
                    isDirectory = false,
                    extension = Path.GetExtension(f).ToLower() 
                });
            
            items.AddRange(files);

            var response = new
            {
                type = "FileList",
                folderPath = currentFolderPath,
                files = items
            };

            webView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(response));
        }

        private void OpenInCura(string filePath)
        {
            try
            {
                if (File.Exists(settings.CuraPath))
                {
                    Process.Start(settings.CuraPath, $"\"{filePath}\"");
                }
                else
                {
                    MessageBox.Show($"Cura introuvable au chemin : {settings.CuraPath}. Veuillez modifier les paramètres.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur lors de l'ouverture de Cura: {ex.Message}");
            }
        }

        private void Window_StateChanged(object sender, EventArgs e)
        {
            if (settings.EnableTray && this.WindowState == WindowState.Minimized)
            {
                this.Hide();
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (settings.EnableTray)
            {
                e.Cancel = true;
                this.Hide();
            }
            else
            {
                Application.Current.Shutdown();
            }
        }

        private void MyNotifyIcon_TrayMouseDoubleClick(object sender, RoutedEventArgs e)
        {
            this.Show();
            this.WindowState = WindowState.Normal;
        }

        private void MenuItem_Open_Click(object sender, RoutedEventArgs e)
        {
            this.Show();
            this.WindowState = WindowState.Normal;
        }

        private void MenuItem_Quit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}