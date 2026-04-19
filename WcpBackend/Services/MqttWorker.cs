using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MQTTnet;
using MQTTnet.Client;
using WcpBackend.Data;
using WcpBackend.Models;

namespace WcpBackend.Services
{
    public class MqttWorker : BackgroundService
    {
        private readonly IMqttClient _mqttClient;
        private readonly IServiceScopeFactory _scopeFactory;
        private int _lastRainSession = -1; 
        
        // Perekam Jejak Error (Pemecah Masalah IIS)
        private void LogToFile(string message)
        {
            try {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "MQTT_Debug_Log.txt");
                File.AppendAllText(path, $"[{DateTime.Now:dd/MM/yyyy HH:mm:ss}] {message}\n");
            } catch { }
        }

        public MqttWorker(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
            var factory = new MqttFactory();
            _mqttClient = factory.CreateMqttClient();
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var options = new MqttClientOptionsBuilder()
                .WithTcpServer("10.184.33.238", 1883) 
                .WithClientId($"AspNetServer-{Guid.NewGuid()}")
                .Build();

            _mqttClient.ApplicationMessageReceivedAsync += async e =>
            {
                var topic = e.ApplicationMessage.Topic;
                var payload = e.ApplicationMessage.ConvertPayloadToString();
                
                if (topic == "TOP/SHE/WCP4/data")
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(payload);
                        var data = doc.RootElement;

                        // Pastikan save_log adalah angka 1
                        int saveLog = 0;
                        if (data.TryGetProperty("save_log", out var sl))
                        {
                            if (sl.ValueKind == JsonValueKind.Number) saveLog = sl.GetInt32();
                        }

                        if (saveLog == 1)
                        {
                            LogToFile("TRIGGER DETECTED: Memulai proses simpan ke SQL...");

                            int logId = data.GetProperty("log_id").GetInt32();

                            if (logId != _lastRainSession)
                            {
                                _lastRainSession = logId;
                                
                                int durasiMenit = data.GetProperty("durasi").GetInt32();
                                double totalHujan = data.GetProperty("total_hujan").GetDouble();
                                
                                DateTime now = DateTime.Now;
                                
                                using var scope = _scopeFactory.CreateScope();
                                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                                // Pencocokan 100% dengan skema SQL Server
                                var newLog = new RainLog
                                {
                                // Gunakan format yyyy-MM-dd (Standar baku SQL)
                                WaktuMulai = now.AddMinutes(-durasiMenit).ToString("yyyy-MM-dd HH:mm:ss"),
                                WaktuSelesai = now.ToString("yyyy-MM-dd HH:mm:ss"),
                                DurasiMenit = durasiMenit,
                                TotalHujan = Math.Round(totalHujan, 2)
                                };

                                try 
                                {
                                    db.RainLogs.Add(newLog);
                                    await db.SaveChangesAsync();
                                    LogToFile($"[SUCCESS] Data ID {logId} (Curah: {totalHujan}mm, Durasi: {durasiMenit}m) BERHASIL TERSIMPAN!");
                                    
                                    await BroadcastLogs();
                                }
                                catch (Exception dbEx) 
                                {
                                    LogToFile($"[DB ERROR FATAL] {dbEx.Message}");
                                    if (dbEx.InnerException != null) LogToFile($"[DB INNER ERROR] {dbEx.InnerException.Message}");
                                }
                            }
                            else
                            {
                                LogToFile($"[SKIP] Data ID {logId} diabaikan karena duplikat.");
                            }
                        }
                    }
                    catch (Exception ex) 
                    { 
                        // Menangkap JSON Error jika bentuknya hancur
                        if(payload.Contains("\"save_log\":1") || payload.Contains("\"save_log\": 1")) 
                        {
                            LogToFile($"[JSON PARSE ERROR] {ex.Message} | Payload: {payload}");
                        }
                    }
                }
            };

            _mqttClient.DisconnectedAsync += async e =>
            {
                LogToFile("[MQTT] Disconnected dari 10.184.33.238. Mencoba reconnect...");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                try { await _mqttClient.ConnectAsync(options, stoppingToken); } catch { }
            };

            try
            {
                await _mqttClient.ConnectAsync(options, stoppingToken);
                var factory = new MqttFactory();
                await _mqttClient.SubscribeAsync(factory.CreateSubscribeOptionsBuilder().WithTopicFilter(f => f.WithTopic("TOP/SHE/WCP4/data")).Build(), stoppingToken);
                LogToFile("[MQTT] System Startup. Konek ke 10.184.33.238 SUKSES.");
            }
            catch (Exception ex) { LogToFile($"[MQTT KONEKSI AWAL GAGAL] {ex.Message}"); }

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);
            }
        }

        private async Task BroadcastLogs()
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var logs = await db.RainLogs
                    .OrderByDescending(l => l.Id)
                    .Take(20)
                    .ToListAsync();

                var payload = JsonSerializer.Serialize(logs);
                var message = new MqttApplicationMessageBuilder()
                    .WithTopic("TOP/SHE/WCP4/table_log")
                    .WithPayload(payload)
                    .Build();

                await _mqttClient.PublishAsync(message);
                LogToFile("[BROADCAST] Update Tabel terkirim ke React Dashboard.");
            }
            catch (Exception ex) { LogToFile($"[BROADCAST ERROR] {ex.Message}"); }
        }
    }
}