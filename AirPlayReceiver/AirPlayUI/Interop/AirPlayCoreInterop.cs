using System;
using System.Runtime.InteropServices;
using System.Text;

namespace AirPlayUI.Interop
{
    // ============================================================================
    // C++ DLL'den Import Edilen Yapılar ve Fonksiyonlar (P/Invoke)
    // ============================================================================

    /// <summary>
    /// GPU Seçim Tipleri (C++ tarafındaki GPUSearchType enum'u ile eşleşmeli)
    /// </summary>
    public enum GPUSearchType
    {
        GPU_AUTO = 0,       // Otomatik seçim
        GPU_INTEL = 1,      // Intel iGPU
        GPU_NVIDIA = 2,     // NVIDIA dGPU
        GPU_AMD = 3         // AMD dGPU
    }

    /// <summary>
    /// Motor Ayarları Yapısı (C++ tarafındaki EngineSettings ile eşleşmeli)
    /// Dikkat: String'ler marshal edilirken özel dikkat gerekli
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct EngineSettings
    {
        [MarshalAs(UnmanagedType.LPWStr)]
        public string ServerName;

        public GPUSearchType GPUType;
        public int MaxFPS;
        public int MaxWidth;
        public int MaxHeight;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string NetworkAdapterIP;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string AudioOutputDevice;

        [MarshalAs(UnmanagedType.Bool)]
        public bool EnableHardwareDecoding;

        [MarshalAs(UnmanagedType.Bool)]
        public bool FullscreenMode;
    }

    /// <summary>
    /// Bağlantı Durumu Bilgisi (C++ tarafındaki ConnectionStatus ile eşleşmeli)
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct ConnectionStatus
    {
        [MarshalAs(UnmanagedType.Bool)]
        public bool IsRunning;

        [MarshalAs(UnmanagedType.Bool)]
        public bool IsConnected;

        public int CurrentFPS;
        public int CurrentWidth;
        public int CurrentHeight;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string ClientIPAddress;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string ErrorMessage;
    }

    /// <summary>
    /// Log Seviyeleri
    /// </summary>
    public enum LogLevel
    {
        Info = 0,
        Warning = 1,
        Error = 2
    }

    /// <summary>
    /// Durum Değişikliği Callback Delegate
    /// </summary>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    public delegate void StatusChangedCallback(ConnectionStatus status);

    /// <summary>
    /// Log Mesajı Callback Delegate
    /// </summary>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    public delegate void LogMessageCallback([MarshalAs(UnmanagedType.LPWStr)] string message, int level);

    /// <summary>
    /// AirPlayCore DLL P/Invoke Tanımlamaları
    /// </summary>
    public static class AirPlayCoreNative
    {
        private const string DllName = "AirPlayCore.dll";

        // ---------------------------------------------------------------------
        // YAŞAM DÖNGÜSÜ YÖNETİMİ
        // ---------------------------------------------------------------------

        /// <summary>
        /// Motoru başlatır
        /// </summary>
        /// <param name="settings">Yapılandırma ayarları</param>
        /// <returns>0 = Başarılı, -1 = Hata</returns>
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        public static extern int StartEngine(ref EngineSettings settings);

        /// <summary>
        /// Motoru durdurur ve kaynakları temizler
        /// </summary>
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void StopEngine();

        /// <summary>
        /// Motorun çalışıp çalışmadığını kontrol eder
        /// </summary>
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsEngineRunning();

        // ---------------------------------------------------------------------
        // DURUM TAKİBİ
        // ---------------------------------------------------------------------

        /// <summary>
        /// Mevcut bağlantı durumunu alır
        /// </summary>
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        public static extern ConnectionStatus GetConnectionStatus();

        /// <summary>
        /// Durum değişikliği callback'i kaydeder
        /// </summary>
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void RegisterStatusCallback(StatusChangedCallback callback);

        /// <summary>
        /// Log mesajı callback'i kaydeder
        /// </summary>
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        public static extern void RegisterLogCallback(LogMessageCallback callback);

        // ---------------------------------------------------------------------
        // AYAR DEĞİŞİKLİKLERİ (Çalışırken)
        // ---------------------------------------------------------------------

        /// <summary>
        /// Sunucu adını değiştirir
        /// </summary>
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        public static extern void SetServerName([MarshalAs(UnmanagedType.LPWStr)] string serverName);

        /// <summary>
        /// FPS sınırını değiştirir
        /// </summary>
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void SetMaxFPS(int maxFPS);

        /// <summary>
        /// Çözünürlük sınırını değiştirir
        /// </summary>
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void SetMaxResolution(int width, int height);

        /// <summary>
        /// Tam ekran modunu açar/kapar
        /// </summary>
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern void SetFullscreenMode([MarshalAs(UnmanagedType.Bool)] bool fullscreen);

        // ---------------------------------------------------------------------
        // EK BİLGİLER
        // ---------------------------------------------------------------------

        /// <summary>
        /// Kütüphane versiyonunu alır
        /// </summary>
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.LPWStr)]
        public static extern string GetLibraryVersion();

        /// <summary>
        /// Desteklenen codec'leri listeler
        /// </summary>
        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.LPWStr)]
        public static extern string GetSupportedCodecs();
    }

    /// <summary>
    /// AirPlayCore DLL için yönetilen wrapper sınıf
    /// Callback yönetimini ve thread safety'i sağlar
    /// </summary>
    public class AirPlayCoreManager : IDisposable
    {
        private bool _disposed;
        private readonly object _callbackLock = new();

        // Callback delegate'lerini GC tarafından toplanmaktan koru
        private StatusChangedCallback? _statusCallbackDelegate;
        private LogMessageCallback? _logCallbackDelegate;

        // Event'ler
        public event EventHandler<ConnectionStatus>? StatusChanged;
        public event EventHandler<LogMessageEventArgs>? LogMessageReceived;

        /// <summary>
        /// Motoru belirtilen ayarlarla başlatır
        /// </summary>
        public int Start(EngineSettings settings)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(AirPlayCoreManager));

            // Callback'leri kaydetmeden önce delegate'leri oluştur
            SetupCallbacks();

            return AirPlayCoreNative.StartEngine(ref settings);
        }

        /// <summary>
        /// Motoru durdurur
        /// </summary>
        public void Stop()
        {
            if (_disposed)
                return;

            AirPlayCoreNative.StopEngine();
        }

        /// <summary>
        /// Motorun çalışıp çalışmadığını kontrol eder
        /// </summary>
        public bool IsRunning => AirPlayCoreNative.IsEngineRunning();

        /// <summary>
        /// Mevcut bağlantı durumunu alır
        /// </summary>
        public ConnectionStatus GetStatus() => AirPlayCoreNative.GetConnectionStatus();

        /// <summary>
        /// Sunucu adını değiştirir
        /// </summary>
        public void UpdateServerName(string serverName) => 
            AirPlayCoreNative.SetServerName(serverName);

        /// <summary>
        /// FPS sınırını değiştirir
        /// </summary>
        public void UpdateMaxFPS(int maxFPS) => 
            AirPlayCoreNative.SetMaxFPS(maxFPS);

        /// <summary>
        /// Çözünürlük sınırını değiştirir
        /// </summary>
        public void UpdateMaxResolution(int width, int height) => 
            AirPlayCoreNative.SetMaxResolution(width, height);

        /// <summary>
        /// Tam ekran modunu değiştirir
        /// </summary>
        public void UpdateFullscreenMode(bool fullscreen) => 
            AirPlayCoreNative.SetFullscreenMode(fullscreen);

        /// <summary>
        /// Kütüphane versiyonunu alır
        /// </summary>
        public string GetVersion() => AirPlayCoreNative.GetLibraryVersion();

        /// <summary>
        /// Desteklenen codec'leri alır
        /// </summary>
        public string GetSupportedCodecs() => AirPlayCoreNative.GetSupportedCodecs();

        private void SetupCallbacks()
        {
            lock (_callbackLock)
            {
                // Delegate'leri oluştur ve referanslarını sakla
                _statusCallbackDelegate = OnStatusChangedInternal;
                _logCallbackDelegate = OnLogMessageInternal;

                // C++ tarafına kaydet
                AirPlayCoreNative.RegisterStatusCallback(_statusCallbackDelegate);
                AirPlayCoreNative.RegisterLogCallback(_logCallbackDelegate);
            }
        }

        private void OnStatusChangedInternal(ConnectionStatus status)
        {
            StatusChanged?.Invoke(this, status);
        }

        private void OnLogMessageInternal(string message, int level)
        {
            LogMessageReceived?.Invoke(this, new LogMessageEventArgs(message, (LogLevel)level));
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    // Yönetilen kaynakları temizle
                    if (IsRunning)
                    {
                        Stop();
                    }
                }

                _disposed = true;
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        ~AirPlayCoreManager()
        {
            Dispose(false);
        }
    }

    /// <summary>
    /// Log mesajı event argümanları
    /// </summary>
    public class LogMessageEventArgs : EventArgs
    {
        public string Message { get; }
        public LogLevel Level { get; }

        public LogMessageEventArgs(string message, LogLevel level)
        {
            Message = message;
            Level = level;
        }
    }
}
