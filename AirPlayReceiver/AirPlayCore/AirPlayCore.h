#pragma once

#ifdef AIRPLAYCORE_EXPORTS
    #define AIRPLAY_API extern "C" __declspec(dllexport)
#else
    #define AIRPLAY_API extern "C" __declspec(dllimport)
#endif

#include <stdint.h>
#include <stdbool.h>

// ============================================================================
// YAPILAR VE SABITLER
// ============================================================================

// GPU Seçimi için Enum (C# tarafında da aynı sırada tanımlanmalı)
typedef enum {
    GPU_AUTO = 0,       // Otomatik seçim
    GPU_INTEL = 1,      // Intel iGPU
    GPU_NVIDIA = 2,     // NVIDIA dGPU
    GPU_AMD = 3         // AMD dGPU
} GPUSearchType;

// Motor Ayarları Yapısı
typedef struct {
    const wchar_t* ServerName;        // AirPlay sunucu adı (örn: "MyAirPlayReceiver")
    GPUSearchType GPUType;            // GPU seçim tipi
    int MaxFPS;                       // Maksimum FPS (30, 60, vb.)
    int MaxWidth;                     // Maksimum genişlik (1920, 1280, vb.)
    int MaxHeight;                    // Maksimum yükseklik (1080, 720, vb.)
    const wchar_t* NetworkAdapterIP;  // Ağ bağdaştırıcısı IP adresi
    const wchar_t* AudioOutputDevice; // Ses çıkış cihazı ID'si
    bool EnableHardwareDecoding;      // Donanım hızlandırma açık/kapalı
    bool FullscreenMode;              // Tam ekran modu
} EngineSettings;

// Bağlantı Durumu Bilgisi
typedef struct {
    bool IsRunning;                   // Motor çalışıyor mu?
    bool IsConnected;                 // iPhone bağlı mı?
    int CurrentFPS;                   // Anlık FPS değeri
    int CurrentWidth;                 // Mevcut çözünürlük genişlik
    int CurrentHeight;                // Mevcut çözünürlük yükseklik
    const wchar_t* ClientIPAddress;   // Bağlı istemci IP adresi
    const wchar_t* ErrorMessage;      // Hata mesajı (varsa)
} ConnectionStatus;

// Geri Çağırım (Callback) Fonksiyon Tipleri
// C# tarafından delegate olarak tanımlanıp C++'a geçirilecek
typedef void (__stdcall *StatusChangedCallback)(ConnectionStatus status);
typedef void (__stdcall *LogMessageCallback)(const wchar_t* message, int level);

// ============================================================================
// EXPORT EDİLEN FONKSİYONLAR (P/Invoke Köprüsü)
// ============================================================================

#ifdef __cplusplus
extern "C" {
#endif

// -----------------------------------------------------------------------------
// YAŞAM DÖNGÜSÜ YÖNETİMİ
// -----------------------------------------------------------------------------

// Motoru başlatır
// settings: Yapılandırma ayarları
// Returns: 0 = Başarılı, -1 = Hata
AIRPLAY_API int __stdcall StartEngine(const EngineSettings* settings);

// Motoru durdurur ve kaynakları temizler
AIRPLAY_API void __stdcall StopEngine();

// Motorun çalışıp çalışmadığını kontrol eder
AIRPLAY_API bool __stdcall IsEngineRunning();

// -----------------------------------------------------------------------------
// DURUM TAKİBİ
// -----------------------------------------------------------------------------

// Mevcut bağlantı durumunu alır
// Returns: ConnectionStatus yapısı
AIRPLAY_API ConnectionStatus __stdcall GetConnectionStatus();

// Durum değişikliği callback'i kaydeder
// callback: Durum değiştiğinde çağrılacak fonksiyon
AIRPLAY_API void __stdcall RegisterStatusCallback(StatusChangedCallback callback);

// Log mesajı callback'i kaydeder
// callback: Log mesajı geldiğinde çağrılacak fonksiyon
// level: 0=Info, 1=Warning, 2=Error
AIRPLAY_API void __stdcall RegisterLogCallback(LogMessageCallback callback);

// -----------------------------------------------------------------------------
// AYAR DEĞİŞİKLİKLERİ (Çalışırken)
// -----------------------------------------------------------------------------

// Sunucu adını değiştirir (yeniden başlatma gerektirebilir)
AIRPLAY_API void __stdcall SetServerName(const wchar_t* serverName);

// FPS sınırını değiştirir
AIRPLAY_API void __stdcall SetMaxFPS(int maxFPS);

// Çözünürlük sınırını değiştirir
AIRPLAY_API void __stdcall SetMaxResolution(int width, int height);

// Tam ekran modunu açar/kapar
AIRPLAY_API void __stdcall SetFullscreenMode(bool fullscreen);

// -----------------------------------------------------------------------------
// EK BİLGİLER
// -----------------------------------------------------------------------------

// Kütüphane versiyonunu alır
// Returns: Versiyon string'i (örn: L"1.0.0")
AIRPLAY_API const wchar_t* __stdcall GetLibraryVersion();

// Desteklenen codec'leri listeler
// Returns: Codec listesi string'i (örn: L"H.264, HEVC")
AIRPLAY_API const wchar_t* __stdcall GetSupportedCodecs();

#ifdef __cplusplus
}
#endif
