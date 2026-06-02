# AirPlay Receiver - ADIM 1 Tamamlandı

## Proje Yapısı

```
AirPlayReceiver/
├── AirPlayReceiver.sln              # Visual Studio Solution
├── AirPlayCore/                     # C++ DLL (Motor)
│   ├── AirPlayCore.vcxproj          # C++ proje dosyası
│   ├── AirPlayCore.h                # DLL export header (P/Invoke arayüzü)
│   ├── AirPlayCore.cpp              # DLL export implementasyonu
│   ├── AirPlayEngine.h              # Motor sınıfı header
│   └── AirPlayEngine.cpp            # Motor sınıfı implementasyonu (iskelet)
└── AirPlayUI/                       # C# WinUI 3 (Arayüz)
    ├── AirPlayUI.csproj             # .NET 8 / WinUI 3 proje
    ├── app.manifest                 # Uygulama manifest
    ├── App.xaml                     # Uygulama XAML
    ├── App.xaml.cs                  # Uygulama kod-behind
    ├── Interop/
    │   └── AirPlayCoreInterop.cs    # P/Invoke tanımlamaları ve wrapper
    ├── Views/
    │   └── MainWindow.xaml          # Ana pencere XAML
    │   └── MainWindow.xaml.cs       # Ana pencere kod-behind
    └── Assets/                      # Uygulama varlıkları
```

## Oluşturulan Bileşenler

### 1. C++ DLL (AirPlayCore)

**AirPlayCore.h** - DLL Export Arayüzü:
- `EngineSettings` yapısı: Sunucu adı, GPU seçimi, FPS, çözünürlük, ağ IP, ses cihazı ayarları
- `ConnectionStatus` yapısı: Çalışma durumu, bağlantı durumu, FPS, çözünürlük bilgisi
- Callback delegate tipleri: `StatusChangedCallback`, `LogMessageCallback`
- Export fonksiyonlar:
  - `StartEngine()` - Motoru başlat
  - `StopEngine()` - Motoru durdur
  - `IsEngineRunning()` - Çalışma kontrolü
  - `GetConnectionStatus()` - Durum bilgisi al
  - `RegisterStatusCallback()` - Durum callback kaydet
  - `RegisterLogCallback()` - Log callback kaydet
  - `SetServerName()`, `SetMaxFPS()`, `SetMaxResolution()`, `SetFullscreenMode()` - Ayar değişiklikleri
  - `GetLibraryVersion()`, `GetSupportedCodecs()` - Bilgi fonksiyonları

**AirPlayEngine.h/cpp** - Motor Sınıfı:
- Singleton pattern ile tek instance garantisi
- Thread-safe ayar yönetimi (mutex korumalı)
- Callback yönetim sistemi
- Network thread altyapısı (ADIM 2-3 için hazır)
- Şimdilik placeholder implementasyon (loglama + boş döngü)

### 2. C# WinUI 3 (AirPlayUI)

**AirPlayCoreInterop.cs** - P/Invoke Katmanı:
- C++ yapılarının C# karşılıkları (`EngineSettings`, `ConnectionStatus`)
- Enum'lar (`GPUSearchType`, `LogLevel`)
- Delegate tanımlamaları (callback'ler için)
- `AirPlayCoreNative` sınıfı: Tüm DLL import'ları
- `AirPlayCoreManager` sınıfı: 
  - Yönetilen wrapper
  - Callback yönetimi (GC korumalı)
  - Event tabanlı bildirim sistemi
  - IDisposable pattern

**MainWindow.xaml** - Kullanıcı Arayüzü:
- Modern, minimalist WinUI 3 tasarımı
- Durum kartı: Sunucu durumu, bağlı cihaz, FPS, çözünürlük
- Ayarlar kartı:
  - Sunucu adı (TextBox)
  - GPU seçimi (ComboBox: Auto/Intel/NVIDIA/AMD)
  - FPS sınırı (30/60/120)
  - Çözünürlük sınırı (720p/1080p/2K/4K)
  - Ağ bağdaştırıcısı (placeholder)
  - Ses çıkış cihazı (placeholder)
  - Donanım hızlandırma toggle
  - Tam ekran mode toggle
- Log paneli (read-only TextBox)
- Başlat/Durdur butonları

**MainWindow.xaml.cs** - UI Mantığı:
- `AirPlayCoreManager` entegrasyonu
- Ayar toplama ve C++'ya gönderme
- Status_changed event handling (UI güncelleme)
- Log mesajı işleme
- UI state yönetimi

## P/Invoke Köprüsü Testi

C# tarafında şu şekilde test edilebilir:

```csharp
using AirPlayUI.Interop;

var manager = new AirPlayCoreManager();

// Callback kayıtları
manager.StatusChanged += (s, status) => {
    Console.WriteLine($"Durum: {status.IsRunning}, Bağlı: {status.IsConnected}");
};

manager.LogMessageReceived += (s, e) => {
    Console.WriteLine($"[{e.Level}] {e.Message}");
};

// Ayarları yapılandır
var settings = new EngineSettings
{
    ServerName = "MyAirPlayReceiver",
    GPUType = GPUSearchType.GPU_AUTO,
    MaxFPS = 60,
    MaxWidth = 1920,
    MaxHeight = 1080,
    EnableHardwareDecoding = true,
    FullscreenMode = false
};

// Motoru başlat
int result = manager.Start(settings);
Console.WriteLine($"Başlatma sonucu: {result}");

// Versiyon bilgisi
Console.WriteLine($"Versiyon: {manager.GetVersion()}");
Console.WriteLine($"Codec'ler: {manager.GetSupportedCodecs()}");

// Durdur
manager.Stop();
manager.Dispose();
```

## Sonraki Adımlar

### ADIM 2: mDNS/Bonjour Yayını
- C++ tarafında mDNS kütüphanesi entegrasyonu (örn: apple Bonjour SDK veya açık kaynak alternatif)
- AirPlay servisini `_airplay._tcp` ve `_raop._tcp` olarak anons etme
- Servis kayıt ve keşif yönetimi

### ADIM 3: RTSP El Sıkışması
- RTSP sunucusu soket dinleme (port 7000/7100)
- Apple AirPlay handshake protokolü implementasyonu
- AES şifreleme/çözme anahtar değişimi
- RTSP URL parsing ve session yönetimi

### ADIM 4: H.264 GPU Dekoding
- DXVA2 veya Direct3D 11 Video API entegrasyonu
- H.264 NAL unit parsing
- Hardware decoder oluşturma ve yapılandırma
- Zero-copy frame transfer

### ADIM 5: Direct3D Render Penceresi
- Bağımsız Win32 pencere oluşturma
- Direct3D 11 swap chain kurulumu
- GPU decode edilen frame'leri ekrana basma
- VSync ve frame timing yönetimi

### ADIM 6: Tam Entegrasyon
- C# arayüzünde gerçek network adapter listesi
- Gerçek ses cihazı listesi
- Dinamik ayar güncellemeleri
- Hata yönetimi ve kullanıcı bildirimleri

## Visual Studio'da Açma

1. Visual Studio 2022 (v143 toolset gerekli)
2. `.NET 8.0 SDK` yüklü olmalı
3. `Windows App SDK 1.4+` yüklü olmalı
4. `AirPlayReceiver.sln` dosyasını açın
5. Build -> Build Solution (x64, Debug/Release)
6. AirPlayUI'yi startup project olarak ayarlayın
7. Run (F5)

## Notlar

- C++ DLL x64 platformunda derlenmelidir (AirPlayCore.vcxproj'de yapılandırıldı)
- C# projesi AnyCPU ama Prefer 32-bit kapalı olmalı
- DLL path yönetimi için AirPlayUI'nin output dizinine AirPlayCore.dll kopyalanmalı
- Post-build event eklenebilir: `copy "$(TargetDir)AirPlayCore.dll" "$(SolutionDir)AirPlayUI\bin\$(Configuration)\net8.0-windows10.0.19041.0\"`
