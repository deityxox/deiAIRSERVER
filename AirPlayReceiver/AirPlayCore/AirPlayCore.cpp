#include "AirPlayCore.h"
#include "AirPlayEngine.h"
#include <windows.h>
#include <cstring>

// ============================================================================
// STATİK VERİLER VE YARDIMCI FONKSİYONLAR
// ============================================================================

static const wchar_t* LIBRARY_VERSION = L"1.0.0";
static const wchar_t* SUPPORTED_CODECS = L"H.264, HEVC (Coming Soon)";

// Global string buffer'lar (DLL export için)
static std::wstring g_lastErrorMessage;
static std::mutex g_errorMutex;

// ============================================================================
// AirPlayEngine Sınıf Implementasyonu (İskelet)
// ============================================================================

AirPlayEngine& AirPlayEngine::GetInstance() {
    static AirPlayEngine instance;
    return instance;
}

AirPlayEngine::AirPlayEngine() {
    // Varsayılan ayarları sıfırla
    memset(&m_settings, 0, sizeof(EngineSettings));
    m_settings.MaxFPS = 60;
    m_settings.MaxWidth = 1920;
    m_settings.MaxHeight = 1080;
    m_settings.EnableHardwareDecoding = true;
    m_settings.FullscreenMode = false;
    m_settings.GPUType = GPU_AUTO;
}

AirPlayEngine::~AirPlayEngine() {
    Shutdown();
}

int AirPlayEngine::Initialize(const EngineSettings* settings) {
    if (m_isRunning.load()) {
        LogMessage(L"Engine is already running", 1);
        return -1;
    }

    if (!settings) {
        LogMessage(L"Invalid settings pointer", 2);
        return -1;
    }

    std::lock_guard<std::mutex> lock(m_settingsMutex);

    // Ayarları kopyala
    m_settings = *settings;
    
    if (settings->ServerName) {
        m_serverName = settings->ServerName;
    } else {
        m_serverName = L"AirPlayReceiver";
    }

    if (settings->NetworkAdapterIP) {
        m_networkAdapterIP = settings->NetworkAdapterIP;
    }

    if (settings->AudioOutputDevice) {
        m_audioOutputDevice = settings->AudioOutputDevice;
    }

    // Şimdilik sadece loglama yapıyoruz - gerçek implementasyon ADIM 2-5'te gelecek
    LogMessage(L"=== AirPlayCore Engine Initializing ===", 0);
    LogMessage(L"Server Name: " + m_serverName, 0);
    LogMessage(L"GPU Type: " + std::to_wstring(m_settings.GPUType), 0);
    LogMessage(L"Max FPS: " + std::to_wstring(m_settings.MaxFPS), 0);
    LogMessage(L"Max Resolution: " + std::to_wstring(m_settings.MaxWidth) + L"x" + 
               std::to_wstring(m_settings.MaxHeight), 0);
    LogMessage(L"Hardware Decoding: " + std::wstring(m_settings.EnableHardwareDecoding ? L"Enabled" : L"Disabled"), 0);
    LogMessage(L"Fullscreen Mode: " + std::wstring(m_settings.FullscreenMode ? L"Enabled" : L"Disabled"), 0);

    // Network thread'i başlat (şimdilik boş döngü)
    m_stopNetworkThread = false;
    StartNetworkThread();

    m_isRunning = true;
    
    // Durum callback'ini çağır
    UpdateConnectionStatus();

    LogMessage(L"Engine initialized successfully", 0);
    return 0;
}

void AirPlayEngine::Shutdown() {
    if (!m_isRunning.load()) {
        return;
    }

    LogMessage(L"Shutting down engine...", 0);

    // Network thread'i durdur
    StopNetworkThread();

    m_isRunning = false;
    m_isConnected = false;
    m_currentFPS = 0;
    m_currentWidth = 0;
    m_currentHeight = 0;

    // Son durum callback'ini çağır
    UpdateConnectionStatus();

    LogMessage(L"Engine shutdown complete", 0);
}

bool AirPlayEngine::IsRunning() const {
    return m_isRunning.load();
}

ConnectionStatus AirPlayEngine::GetStatus() const {
    ConnectionStatus status{};
    status.IsRunning = m_isRunning.load();
    status.IsConnected = m_isConnected.load();
    status.CurrentFPS = m_currentFPS.load();
    status.CurrentWidth = m_currentWidth.load();
    status.CurrentHeight = m_currentHeight.load();
    
    // String'leri döndür (Dikkat: Bu geçici bir çözüm, daha iyisi gerekli)
    status.ClientIPAddress = m_clientIPAddress.c_str();
    status.ErrorMessage = m_errorMessage.c_str();

    return status;
}

void AirPlayEngine::RegisterStatusCallback(StatusChangedCallback callback) {
    std::lock_guard<std::mutex> lock(m_callbackMutex);
    m_statusCallback = callback;
}

void AirPlayEngine::RegisterLogCallback(LogMessageCallback callback) {
    std::lock_guard<std::mutex> lock(m_callbackMutex);
    m_logCallback = callback;
}

void AirPlayEngine::UpdateServerName(const std::wstring& serverName) {
    std::lock_guard<std::mutex> lock(m_settingsMutex);
    m_serverName = serverName;
    LogMessage(L"Server name updated: " + serverName, 0);
}

void AirPlayEngine::UpdateMaxFPS(int maxFPS) {
    std::lock_guard<std::mutex> lock(m_settingsMutex);
    m_settings.MaxFPS = maxFPS;
    LogMessage(L"Max FPS updated: " + std::to_wstring(maxFPS), 0);
}

void AirPlayEngine::UpdateMaxResolution(int width, int height) {
    std::lock_guard<std::mutex> lock(m_settingsMutex);
    m_settings.MaxWidth = width;
    m_settings.MaxHeight = height;
    LogMessage(L"Max resolution updated: " + std::to_wstring(width) + L"x" + std::to_wstring(height), 0);
}

void AirPlayEngine::UpdateFullscreenMode(bool fullscreen) {
    std::lock_guard<std::mutex> lock(m_settingsMutex);
    m_settings.FullscreenMode = fullscreen;
    LogMessage(L"Fullscreen mode: " + std::wstring(fullscreen ? L"Enabled" : L"Disabled"), 0);
}

const wchar_t* AirPlayEngine::GetLibraryVersion() {
    return LIBRARY_VERSION;
}

const wchar_t* AirPlayEngine::GetSupportedCodecs() {
    return SUPPORTED_CODECS;
}

void AirPlayEngine::LogMessage(const std::wstring& message, int level) {
    // Callback'e gönder
    {
        std::lock_guard<std::mutex> lock(m_callbackMutex);
        if (m_logCallback) {
            m_logCallback(message.c_str(), level);
        }
    }

    // Debug output'a da yaz (geliştirme için)
#ifdef _DEBUG
    OutputDebugStringW((L"[AirPlayCore] " + message + L"\n").c_str());
#endif
}

void AirPlayEngine::UpdateConnectionStatus() {
    std::lock_guard<std::mutex> lock(m_callbackMutex);
    if (m_statusCallback) {
        ConnectionStatus status = GetStatus();
        m_statusCallback(status);
    }
}

void AirPlayEngine::StartNetworkThread() {
    if (m_networkThread.joinable()) {
        m_networkThread.join();
    }
    m_networkThread = std::thread(&AirPlayEngine::NetworkThreadFunc, this);
}

void AirPlayEngine::StopNetworkThread() {
    m_stopNetworkThread = true;
    if (m_networkThread.joinable()) {
        m_networkThread.join();
    }
}

void AirPlayEngine::NetworkThreadFunc() {
    // ADIM 2-3'te burası doldurulacak:
    // - mDNS/Bonjour yayını
    // - RTSP sunucusu dinleme
    // - Soket yönetimi
    
    LogMessage(L"Network thread started (placeholder)", 0);
    
    while (!m_stopNetworkThread.load()) {
        // Şimdilik sadece bekle - gerçek implementasyon gelecek
        std::this_thread::sleep_for(std::chrono::milliseconds(100));
    }
    
    LogMessage(L"Network thread stopped", 0);
}

// ============================================================================
// EXPORT EDİLEN C FONKSİYONLARI (P/Invoke Köprüsü)
// ============================================================================

AIRPLAY_API int __stdcall StartEngine(const EngineSettings* settings) {
    return AirPlayEngine::GetInstance().Initialize(settings);
}

AIRPLAY_API void __stdcall StopEngine() {
    AirPlayEngine::GetInstance().Shutdown();
}

AIRPLAY_API bool __stdcall IsEngineRunning() {
    return AirPlayEngine::GetInstance().IsRunning();
}

AIRPLAY_API ConnectionStatus __stdcall GetConnectionStatus() {
    return AirPlayEngine::GetInstance().GetStatus();
}

AIRPLAY_API void __stdcall RegisterStatusCallback(StatusChangedCallback callback) {
    AirPlayEngine::GetInstance().RegisterStatusCallback(callback);
}

AIRPLAY_API void __stdcall RegisterLogCallback(LogMessageCallback callback) {
    AirPlayEngine::GetInstance().RegisterLogCallback(callback);
}

AIRPLAY_API void __stdcall SetServerName(const wchar_t* serverName) {
    if (serverName) {
        AirPlayEngine::GetInstance().UpdateServerName(serverName);
    }
}

AIRPLAY_API void __stdcall SetMaxFPS(int maxFPS) {
    AirPlayEngine::GetInstance().UpdateMaxFPS(maxFPS);
}

AIRPLAY_API void __stdcall SetMaxResolution(int width, int height) {
    AirPlayEngine::GetInstance().UpdateMaxResolution(width, height);
}

AIRPLAY_API void __stdcall SetFullscreenMode(bool fullscreen) {
    AirPlayEngine::GetInstance().UpdateFullscreenMode(fullscreen);
}

AIRPLAY_API const wchar_t* __stdcall GetLibraryVersion() {
    return AirPlayEngine::GetLibraryVersion();
}

AIRPLAY_API const wchar_t* __stdcall GetSupportedCodecs() {
    return AirPlayEngine::GetSupportedCodecs();
}
