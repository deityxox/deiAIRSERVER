#pragma once

#include "AirPlayCore.h"
#include <string>
#include <atomic>
#include <mutex>
#include <thread>
#include <functional>

// ============================================================================
// AirPlayEngine Sınıfı - Motorun Ana Mantığı (Şimdilik İskelet)
// ============================================================================
// Bu sınıf, ilerleyen adımlarda şu sorumlulukları alacak:
// - mDNS/Bonjour yayını
// - RTSP sunucusu ve el sıkışma
// - H.264 paketlerinin alınması ve çözülmesi
// - DXVA2/Direct3D 11 ile GPU'ya render
// ============================================================================

class AirPlayEngine {
public:
    // Singleton pattern - tek bir motor instance'ı
    static AirPlayEngine& GetInstance();

    // Yaşam Döngüsü
    int Initialize(const EngineSettings* settings);
    void Shutdown();
    bool IsRunning() const;

    // Durum Bilgisi
    ConnectionStatus GetStatus() const;

    // Callback Kayıt
    void RegisterStatusCallback(StatusChangedCallback callback);
    void RegisterLogCallback(LogMessageCallback callback);

    // Çalışırken Ayar Değişiklikleri
    void UpdateServerName(const std::wstring& serverName);
    void UpdateMaxFPS(int maxFPS);
    void UpdateMaxResolution(int width, int height);
    void UpdateFullscreenMode(bool fullscreen);

    // Statik Bilgiler
    static const wchar_t* GetLibraryVersion();
    static const wchar_t* GetSupportedCodecs();

private:
    // Constructor/Destructor
    AirPlayEngine();
    ~AirPlayEngine();

    // Kopyalama engellendi (Singleton)
    AirPlayEngine(const AirPlayEngine&) = delete;
    AirPlayEngine& operator=(const AirPlayEngine&) = delete;

    // Dahili metodlar
    void LogMessage(const std::wstring& message, int level);
    void UpdateConnectionStatus();
    
    // Thread yönetimi (ileride RTSP döngüsü için)
    void StartNetworkThread();
    void StopNetworkThread();
    void NetworkThreadFunc();

    // Durum Üyeleri
    std::atomic<bool> m_isRunning{ false };
    std::atomic<bool> m_isConnected{ false };
    std::atomic<int> m_currentFPS{ 0 };
    std::atomic<int> m_currentWidth{ 0 };
    std::atomic<int> m_currentHeight{ 0 };

    mutable std::mutex m_settingsMutex;
    EngineSettings m_settings{};
    std::wstring m_serverName;
    std::wstring m_networkAdapterIP;
    std::wstring m_audioOutputDevice;
    std::wstring m_clientIPAddress;
    std::wstring m_errorMessage;

    // Callback'ler
    StatusChangedCallback m_statusCallback{ nullptr };
    LogMessageCallback m_logCallback{ nullptr };
    std::mutex m_callbackMutex;

    // Network thread
    std::thread m_networkThread;
    std::atomic<bool> m_stopNetworkThread{ false };
};
