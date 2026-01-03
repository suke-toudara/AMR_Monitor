using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Controls;
using AMR_Monitor.Services;
using System.Threading.Tasks;

namespace AMR_Monitor.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly MqttService _mqttService;

    [ObservableProperty]
    private bool _isPaneOpen = true;

    [ObservableProperty]
    private double _scale = 1.0;

    [ObservableProperty]
    private Control? _currentPage;

    [ObservableProperty]
    private string _mqttStatus = "未接続";

    [ObservableProperty]
    private string _lastMessage = "";
    
    [RelayCommand]
    private void TogglePane()
    {
        IsPaneOpen = !IsPaneOpen;
    }

    [RelayCommand]
    private void NavigateToDashboard()
    {
        CurrentPage = new Views.DashboardView();
    }

    [RelayCommand]
    private void NavigateToStatusMonitor()
    {
        CurrentPage = new Views.StatusMonitorView();
    }

    [RelayCommand]
    private void NavigateToSettings()
    {
        CurrentPage = new Views.SettingsView();
    }

    [RelayCommand]
    private async Task ConnectMqttAsync()
    {
        try
        {
            await _mqttService.ConnectAsync();
            
            // 複数のトピックを購読
            await _mqttService.SubscribeMultipleAsync(
                "amr/status",
                "amr/battery",
                "amr/position",
                "amr/sensor"
            );
        }
        catch (System.Exception ex)
        {
            MqttStatus = $"接続エラー: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task DisconnectMqttAsync()
    {
        await _mqttService.DisconnectAsync();
    }

    public bool IsPaneClosed => !IsPaneOpen;

    partial void OnIsPaneOpenChanged(bool value)
    {
        OnPropertyChanged(nameof(IsPaneClosed));
    }

    public MainWindowViewModel()
    {
        // 初期ページをDashboardに設定
        CurrentPage = new Views.DashboardView();

        // MQTTサービスの初期化
        _mqttService = new MqttService();
        _mqttService.Configure("localhost", 1883, "AMR_Monitor");

        // イベントハンドラの設定
        _mqttService.ConnectionStatusChanged += (sender, isConnected) =>
        {
            MqttStatus = isConnected ? "接続中" : "切断";
        };

        _mqttService.MessageReceived += (sender, e) =>
        {
            LastMessage = $"[{e.Topic}] {e.Payload}";
            
            // トピックに応じた処理
            switch (e.Topic)
            {
                case "amr/status":
                    // ロボット状態の更新
                    break;
                case "amr/battery":
                    // バッテリー情報の更新
                    break;
                case "amr/position":
                    // 位置情報の更新
                    break;
                case "amr/sensor":
                    // センサー情報の更新
                    break;
            }
        };
    }
}
