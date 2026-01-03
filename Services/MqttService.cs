using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MQTTnet;

namespace AMR_Monitor.Services;

public class MqttService
{
    private IMqttClient? _mqttClient;
    private readonly MqttClientFactory _factory;
    private string _brokerAddress = "localhost";
    private int _brokerPort = 1883;
    private string _clientId = "AMR_Monitor_Client";

    public event EventHandler<MqttMessageReceivedEventArgs>? MessageReceived;
    public event EventHandler<bool>? ConnectionStatusChanged;

    public bool IsConnected => _mqttClient?.IsConnected ?? false;

    public MqttService()
    {
        _factory = new MqttClientFactory();
    }

    public void Configure(string brokerAddress, int port = 1883, string? clientId = null)
    {
        _brokerAddress = brokerAddress;
        _brokerPort = port;
        if (!string.IsNullOrEmpty(clientId))
        {
            _clientId = clientId;
        }
    }

    public async Task ConnectAsync()
    {
        try
        {
            _mqttClient = _factory.CreateMqttClient();

            var options = new MqttClientOptionsBuilder()
                .WithTcpServer(_brokerAddress, _brokerPort)
                .WithClientId(_clientId)
                .WithCleanSession()
                .Build();

            _mqttClient.ApplicationMessageReceivedAsync += OnMessageReceivedAsync;
            _mqttClient.DisconnectedAsync += OnDisconnectedAsync;

            var result = await _mqttClient.ConnectAsync(options, CancellationToken.None);
            
            if (result.ResultCode == MqttClientConnectResultCode.Success)
            {
                ConnectionStatusChanged?.Invoke(this, true);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"MQTT接続エラー: {ex.Message}");
            ConnectionStatusChanged?.Invoke(this, false);
        }
    }

    public async Task DisconnectAsync()
    {
        if (_mqttClient != null && _mqttClient.IsConnected)
        {
            await _mqttClient.DisconnectAsync();
            ConnectionStatusChanged?.Invoke(this, false);
        }
    }

    public async Task SubscribeAsync(string topic)
    {
        if (_mqttClient == null || !_mqttClient.IsConnected)
        {
            throw new InvalidOperationException("MQTTクライアントが接続されていません");
        }

        var subscribeOptions = _factory.CreateSubscribeOptionsBuilder()
            .WithTopicFilter(topic)
            .Build();

        await _mqttClient.SubscribeAsync(subscribeOptions, CancellationToken.None);
    }

    public async Task SubscribeMultipleAsync(params string[] topics)
    {
        if (_mqttClient == null || !_mqttClient.IsConnected)
        {
            throw new InvalidOperationException("MQTTクライアントが接続されていません");
        }

        foreach (var topic in topics)
        {
            await SubscribeAsync(topic);
        }
    }

    public async Task UnsubscribeAsync(string topic)
    {
        if (_mqttClient != null && _mqttClient.IsConnected)
        {
            var unsubscribeOptions = _factory.CreateUnsubscribeOptionsBuilder()
                .WithTopicFilter(topic)
                .Build();

            await _mqttClient.UnsubscribeAsync(unsubscribeOptions, CancellationToken.None);
        }
    }

    public async Task PublishAsync(string topic, string payload)
    {
        if (_mqttClient == null || !_mqttClient.IsConnected)
        {
            throw new InvalidOperationException("MQTTクライアントが接続されていません");
        }

        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(payload)
            .Build();

        await _mqttClient.PublishAsync(message, CancellationToken.None);
    }

    private Task OnMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs e)
    {
        var topic = e.ApplicationMessage.Topic;
        var payload = Encoding.UTF8.GetString(e.ApplicationMessage.Payload);

        MessageReceived?.Invoke(this, new MqttMessageReceivedEventArgs(topic, payload));
        return Task.CompletedTask;
    }

    private Task OnDisconnectedAsync(MqttClientDisconnectedEventArgs e)
    {
        ConnectionStatusChanged?.Invoke(this, false);
        return Task.CompletedTask;
    }
}

public class MqttMessageReceivedEventArgs : EventArgs
{
    public string Topic { get; }
    public string Payload { get; }

    public MqttMessageReceivedEventArgs(string topic, string payload)
    {
        Topic = topic;
        Payload = payload;
    }
}
