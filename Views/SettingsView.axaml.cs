using System;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using AMR_Monitor.Services;

namespace AMR_Monitor.Views;

public partial class SettingsView : UserControl
{
    private MqttService? _mqttService;
    private RadioButton? _autoModeRadio;
    private RadioButton? _manualModeRadio;
    
    // 走行パラメータ
    private NumericUpDown? _maxVelocityInput;
    private NumericUpDown? _maxAccelerationInput;
    private NumericUpDown? _maxAngularVelocityInput;
    private NumericUpDown? _maxAngularAccelerationInput;
    
    // 経路追従パラメータ
    private NumericUpDown? _lookaheadDistanceInput;
    private NumericUpDown? _pathToleranceInput;
    private NumericUpDown? _goalDistanceInput;
    private NumericUpDown? _pidKpInput;
    
    private Button? _applySettingsButton;

    public SettingsView()
    {
        InitializeComponent();
        InitializeMqtt();
        InitializeControls();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
    
    private void InitializeMqtt()
    {
        _mqttService = new MqttService();
        _mqttService.Configure("localhost", 1883, "SettingsView_Client");
        
        // MQTT接続を試行
        Task.Run(async () =>
        {
            try
            {
                await _mqttService.ConnectAsync();
                Console.WriteLine("SettingsView: MQTT接続成功");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"SettingsView: MQTT接続エラー: {ex.Message}");
            }
        });
    }
    
    private void InitializeControls()
    {
        _autoModeRadio = this.FindControl<RadioButton>("AutoModeRadio");
        _manualModeRadio = this.FindControl<RadioButton>("ManualModeRadio");
        
        // 走行パラメータ
        _maxVelocityInput = this.FindControl<NumericUpDown>("MaxVelocityInput");
        _maxAccelerationInput = this.FindControl<NumericUpDown>("MaxAccelerationInput");
        _maxAngularVelocityInput = this.FindControl<NumericUpDown>("MaxAngularVelocityInput");
        _maxAngularAccelerationInput = this.FindControl<NumericUpDown>("MaxAngularAccelerationInput");
        
        // 経路追従パラメータ
        _lookaheadDistanceInput = this.FindControl<NumericUpDown>("LookaheadDistanceInput");
        _pathToleranceInput = this.FindControl<NumericUpDown>("PathToleranceInput");
        _goalDistanceInput = this.FindControl<NumericUpDown>("GoalDistanceInput");
        _pidKpInput = this.FindControl<NumericUpDown>("PidKpInput");
        
        _applySettingsButton = this.FindControl<Button>("ApplySettingsButton");
        
        if (_autoModeRadio != null)
        {
            _autoModeRadio.IsCheckedChanged += OnControlModeChanged;
        }
        
        if (_manualModeRadio != null)
        {
            _manualModeRadio.IsCheckedChanged += OnControlModeChanged;
        }
        
        if (_applySettingsButton != null)
        {
            _applySettingsButton.Click += OnApplySettingsClicked;
        }
    }
    
    private async void OnControlModeChanged(object? sender, RoutedEventArgs e)
    {
        if (_mqttService == null || !_mqttService.IsConnected)
        {
            Console.WriteLine("MQTT未接続のため、設定を送信できません");
            return;
        }
        
        string mode = _autoModeRadio?.IsChecked == true ? "auto" : "manual";
        
        var paramData = new
        {
            timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            control_mode = mode,
            changed_by = "SettingsView_UI"
        };
        
        string jsonPayload = JsonSerializer.Serialize(paramData);
        
        try
        {
            await _mqttService.PublishAsync("siranui/param", jsonPayload);
            Console.WriteLine($"設定を送信: {mode} モード");
            Console.WriteLine($"Payload: {jsonPayload}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"MQTT送信エラー: {ex.Message}");
        }
    }
    
    private async void OnApplySettingsClicked(object? sender, RoutedEventArgs e)
    {
        if (_mqttService == null || !_mqttService.IsConnected)
        {
            Console.WriteLine("MQTT未接続のため、設定を送信できません");
            return;
        }
        
        var paramData = new
        {
            timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            control_mode = _autoModeRadio?.IsChecked == true ? "auto" : "manual",
            
            // 走行パラメータ
            motion_params = new
            {
                max_velocity = (double)(_maxVelocityInput?.Value ?? 1.0m),
                max_acceleration = (double)(_maxAccelerationInput?.Value ?? 0.5m),
                max_angular_velocity = (double)(_maxAngularVelocityInput?.Value ?? 1.0m),
                max_angular_acceleration = (double)(_maxAngularAccelerationInput?.Value ?? 0.5m)
            },
            
            // 経路追従パラメータ
            path_following_params = new
            {
                lookahead_distance = (double)(_lookaheadDistanceInput?.Value ?? 0.5m),
                path_tolerance = (double)(_pathToleranceInput?.Value ?? 0.1m),
                goal_distance = (double)(_goalDistanceInput?.Value ?? 0.2m),
                pid_kp = (double)(_pidKpInput?.Value ?? 1.0m)
            },
            
            changed_by = "SettingsView_UI"
        };
        
        string jsonPayload = JsonSerializer.Serialize(paramData, new JsonSerializerOptions { WriteIndented = true });
        
        try
        {
            await _mqttService.PublishAsync("siranui/param", jsonPayload);
            Console.WriteLine("全パラメータを送信しました:");
            Console.WriteLine(jsonPayload);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"MQTT送信エラー: {ex.Message}");
        }
    }
}
