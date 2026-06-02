using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Threading.Tasks;
using AirPlayUI.Interop;

namespace AirPlayUI
{
    public sealed partial class MainWindow : Window
    {
        private readonly AirPlayCoreManager _coreManager;
        private bool _isRunning;

        public MainWindow()
        {
            InitializeComponent();

            // AirPlayCore Manager'ı başlat
            _coreManager = new AirPlayCoreManager();
            _coreManager.StatusChanged += OnStatusChanged;
            _coreManager.LogMessageReceived += OnLogMessageReceived;

            // UI başlangıç durumu
            UpdateUIState(false);

            // Log mesajı
            AppendLog($"AirPlay Receiver v{_coreManager.GetVersion()} başlatıldı");
            AppendLog($"Desteklenen Codec'ler: {_coreManager.GetSupportedCodecs()}");

            // Ağ bağdaştırıcılarını ve ses cihazlarını doldur (şimdilik placeholder)
            PopulateNetworkAdapters();
            PopulateAudioDevices();
        }

        private void PopulateNetworkAdapters()
        {
            // ADIM 2'de gerçek network adapter listesi doldurulacak
            // Şimdilik örnek veri
            NetworkAdapterComboBox.Items.Clear();
            NetworkAdapterComboBox.Items.Add(new ComboBoxItem 
            { 
                Content = "Otomatik (Tüm Bağdaştırıcılar)", 
                Tag = "0.0.0.0" 
            });
            NetworkAdapterComboBox.Items.Add(new ComboBoxItem 
            { 
                Content = "192.168.1.x (Ethernet)", 
                Tag = "192.168.1.100" 
            });
            NetworkAdapterComboBox.Items.Add(new ComboBoxItem 
            { 
                Content = "192.168.1.x (Wi-Fi)", 
                Tag = "192.168.1.101" 
            });
            NetworkAdapterComboBox.SelectedIndex = 0;
        }

        private void PopulateAudioDevices()
        {
            // İlerleyen adımlarda gerçek ses cihazları doldurulacak
            AudioOutputComboBox.Items.Clear();
            AudioOutputComboBox.Items.Add(new ComboBoxItem 
            { 
                Content = "Varsayılan Cihaz", 
                Tag = "default" 
            });
            AudioOutputComboBox.Items.Add(new ComboBoxItem 
            { 
                Content = "Hoparlörler (Realtek Audio)", 
                Tag = "speakers" 
            });
            AudioOutputComboBox.SelectedIndex = 0;
        }

        private async void StartButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Ayarları topla
                var settings = CollectSettings();

                AppendLog("Motor başlatılıyor...");
                
                // Engine'i başlat
                int result = _coreManager.Start(settings);

                if (result == 0)
                {
                    AppendLog("Motor başarıyla başlatıldı");
                    UpdateUIState(true);
                }
                else
                {
                    AppendLog($"Hata: Motor başlatılamadı (Kod: {result})", LogLevel.Error);
                }
            }
            catch (Exception ex)
            {
                AppendLog($"Başlatma hatası: {ex.Message}", LogLevel.Error);
            }
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                AppendLog("Motor durduruluyor...");
                _coreManager.Stop();
                AppendLog("Motor durduruldu");
                UpdateUIState(false);
            }
            catch (Exception ex)
            {
                AppendLog($"Durdurma hatası: {ex.Message}", LogLevel.Error);
            }
        }

        private EngineSettings CollectSettings()
        {
            // GPU Tipi
            var gpuType = GPUSearchType.GPU_AUTO;
            if (GPUTypeComboBox.SelectedItem is ComboBoxItem gpuItem && 
                gpuItem.Tag != null)
            {
                gpuType = (GPUSearchType)int.Parse(gpuItem.Tag.ToString()!);
            }

            // FPS
            int maxFPS = 60;
            if (FPSComboBox.SelectedItem is ComboBoxItem fpsItem && 
                fpsItem.Tag != null)
            {
                maxFPS = int.Parse(fpsItem.Tag.ToString()!);
            }

            // Çözünürlük
            int maxWidth = 1920;
            int maxHeight = 1080;
            if (ResolutionComboBox.SelectedItem is ComboBoxItem resItem && 
                resItem.Tag != null)
            {
                var resolution = resItem.Tag.ToString()!.Split('x');
                maxWidth = int.Parse(resolution[0]);
                maxHeight = int.Parse(resolution[1]);
            }

            // Ağ Bağdaştırıcısı IP
            string networkIP = "0.0.0.0";
            if (NetworkAdapterComboBox.SelectedItem is ComboBoxItem netItem && 
                netItem.Tag != null)
            {
                networkIP = netItem.Tag.ToString()!;
            }

            // Ses Cihazı
            string audioDevice = "default";
            if (AudioOutputComboBox.SelectedItem is ComboBoxItem audioItem && 
                audioItem.Tag != null)
            {
                audioDevice = audioItem.Tag.ToString()!;
            }

            return new EngineSettings
            {
                ServerName = ServerNameTextBox.Text,
                GPUType = gpuType,
                MaxFPS = maxFPS,
                MaxWidth = maxWidth,
                MaxHeight = maxHeight,
                NetworkAdapterIP = networkIP,
                AudioOutputDevice = audioDevice,
                EnableHardwareDecoding = HardwareDecodingToggle.IsOn,
                FullscreenMode = FullscreenModeToggle.IsOn
            };
        }

        private void UpdateUIState(bool isRunning)
        {
            _isRunning = isRunning;
            StartButton.IsEnabled = !isRunning;
            StopButton.IsEnabled = isRunning;
            StatusTextBlock.Text = isRunning ? "Çalışıyor" : "Duruyor";
            StatusTextBlock.Foreground = isRunning ? 
                new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Green) :
                new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Gray);
        }

        private void OnStatusChanged(object? sender, ConnectionStatus status)
        {
            // UI thread'de güncelle
            _ = DispatcherQueue.TryEnqueue(() =>
            {
                StatusTextBlock.Text = status.IsRunning ? "Çalışıyor" : "Duruyor";
                
                if (status.IsConnected)
                {
                    ConnectedDeviceTextBlock.Text = status.ClientIPAddress ?? "Bilinmiyor";
                    FPSTextBlock.Text = status.CurrentFPS > 0 ? $"{status.CurrentFPS}" : "--";
                    
                    if (status.CurrentWidth > 0 && status.CurrentHeight > 0)
                    {
                        ResolutionTextBlock.Text = $"{status.CurrentWidth}x{status.CurrentHeight}";
                    }
                }
                else
                {
                    ConnectedDeviceTextBlock.Text = "Yok";
                    FPSTextBlock.Text = "--";
                    ResolutionTextBlock.Text = "--";
                }
            });
        }

        private void OnLogMessageReceived(object? sender, LogMessageEventArgs e)
        {
            // UI thread'de log'u ekle
            _ = DispatcherQueue.TryEnqueue(() =>
            {
                AppendLog(e.Message, e.Level);
            });
        }

        private void AppendLog(string message, LogLevel level = LogLevel.Info)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            var prefix = level switch
            {
                LogLevel.Error => "[ERROR]",
                LogLevel.Warning => "[WARN]",
                _ => "[INFO]"
            };

            LogTextBox.Text += $"{timestamp} {prefix} {message}\n";
            
            // Otomatik scroll
            // Not: WinUI 3'te ScrollViewer kontrolü farklı olabilir
        }

        protected override void OnClosed(object args)
        {
            base.OnClosed(args);
            
            // Motor çalışıyorsa durdur
            if (_isRunning)
            {
                _coreManager.Stop();
            }

            _coreManager.Dispose();
        }
    }
}
