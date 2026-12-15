// Meshranium IPC

using System;
using System.IO;
using System.IO.Pipes;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace PASPAS
{
    public static class MeshraniumIpc
    {
        public const int RelayPort = 47619;
        public const string PipeName = "meshranium.paspas";
        private const string RegKeyPath = @"Software\berkaygediz\PASPAS";
        private const string RegValueName = "MeshraniumEnabled";
        private static CancellationTokenSource _serverCts;
        private static volatile bool _running;

        public static bool IsRunning => _running;

        public static bool IsEnabled()
        {
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RegKeyPath);
                if (key != null)
                {
                    var val = key.GetValue(RegValueName);
                    if (val is int iv) return iv != 0;
                    if (val is string sv && bool.TryParse(sv, out var bv)) return bv;
                }
            }
            catch { }
            return IsNmhRegistered();
        }

        public static void SetEnabled(bool enabled)
        {
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RegKeyPath);
                key?.SetValue(RegValueName, enabled ? 1 : 0, Microsoft.Win32.RegistryValueKind.DWord);
            }
            catch { }
            if (enabled) StartPipeServer();
            else StopPipeServer();
        }

        public static async Task<bool> IsRelayListeningAsync()
        {
            try
            {
                using var client = new TcpClient();
                var connectTask = client.ConnectAsync("127.0.0.1", RelayPort);
                var timeoutTask = Task.Delay(2000);
                var completed = await Task.WhenAny(connectTask, timeoutTask);
                return completed == connectTask && client.Connected;
            }
            catch { return false; }
        }

        public static bool IsNmhRegistered()
        {
            try
            {
                var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Google\Chrome\NativeMessagingHosts\com.meshranium.connect");
                return key != null;
            }
            catch { return false; }
        }

        public static async Task<string> GetBridgeStatusAsync()
        {
            var relayOk = await IsRelayListeningAsync();
            var nmhOk = IsNmhRegistered();
            if (relayOk && nmhOk) return "ok";
            if (relayOk) return "relay_only";
            return "off";
        }

        private static object BuildPayload(string action)
        {
            return action switch
            {
                "import_table" => new
                {
                    source = new
                    {
                        type = "table",
                        title = "PASPAS Cleanup Report",
                        headers = new[] { "Area", "Value" },
                        rows = new[]
                        {
                            new[] { "PASPAS", "Test run" },
                            new[] { "Transport", "Meshranium" }
                        }
                    }
                },
                "summarize_llm" => new
                {
                    source = new
                    {
                        type = "text",
                        title = "PASPAS Cleanup Report",
                        content = "PASPAS test run. This is a non-destructive sample report from PASPAS."
                    }
                },
                _ => new
                {
                    source = new
                    {
                        type = "text",
                        title = "PASPAS Cleanup Report",
                        content = "PASPAS test run. This is a non-destructive sample report from PASPAS.",
                        format = "markdown"
                    }
                }
            };
        }

        public static async Task<bool> SendAsync(string app, string action)
        {
            if (!IsEnabled()) return false;
            try
            {
                var envelope = new
                {
                    v = 1,
                    id = Guid.NewGuid().ToString("N").Substring(0, 12),
                    origin = "desktop",
                    source = new { type = "app", id = "paspas", name = "PASPAS" },
                    app = app.ToLowerInvariant(),
                    action,
                    payload = BuildPayload(action)
                };
                using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(8) };
                var body = new System.Net.Http.StringContent(
                    JsonSerializer.Serialize(envelope), Encoding.UTF8, "application/json");
                using var response = await http.PostAsync(
                    $"http://127.0.0.1:{RelayPort}/route", body);
                if (!response.IsSuccessStatusCode) return false;
                var text = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(text);
                return doc.RootElement.TryGetProperty("status", out var status)
                    && status.GetString() == "ok";
            }
            catch
            {
                return false;
            }
        }

        public static void StartPipeServer()
        {
            if (_running) return;
            _serverCts = new CancellationTokenSource();
            var ct = _serverCts.Token;
            _running = true;
            Task.Run(async () =>
            {
                try
                {
                    while (!ct.IsCancellationRequested)
                    {
                        try
                        {
                            var pipe = new NamedPipeServerStream(
                                PipeName,
                                PipeDirection.InOut,
                                1,
                                PipeTransmissionMode.Byte,
                                PipeOptions.Asynchronous);
                            await pipe.WaitForConnectionAsync(ct);
                            await HandleRequest(pipe, ct);
                            pipe.Dispose();
                        }
                        catch (OperationCanceledException) { break; }
                        catch (Exception) { try { await Task.Delay(1000, ct); } catch (OperationCanceledException) { break; } }
                    }
                }
                finally
                {
                    _running = false;
                }
            }, ct);
        }

        public static void StopPipeServer()
        {
            _running = false;
            try { _serverCts?.Cancel(); } catch { }
            try
            {
                using var wake = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut);
                wake.Connect(120);
            }
            catch { }
        }

        private static async Task HandleRequest(
            NamedPipeServerStream pipe, CancellationToken ct)
        {
            try
            {
                var lenBuf = new byte[4];
                await pipe.ReadExactlyAsync(lenBuf, ct);
                var len = BitConverter.ToUInt32(lenBuf);
                if (len > 8 * 1024 * 1024) return;
                var buf = new byte[len];
                await pipe.ReadExactlyAsync(buf, ct);
                using var request = JsonDocument.Parse(buf);
                var root = request.RootElement;
                string reqId = root.TryGetProperty("id", out var idProp) ? idProp.GetString() ?? "" : "";
                string action = root.TryGetProperty("action", out var actProp) ? actProp.GetString() ?? "" : "";

                var payload = JsonSerializer.SerializeToUtf8Bytes(new
                {
                    v = 1,
                    id = string.IsNullOrEmpty(reqId) ? "probe" : reqId,
                    status = "ok",
                    app = "paspas",
                    data = new
                    {
                        ok = true,
                        demo = false,
                        action,
                        echo = "PASPAS is alive",
                        capabilities = new[] { "ping", "notify_cleanup", "test" }
                    }
                });
                var frame = new byte[4 + payload.Length];
                System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(frame, (uint)payload.Length);
                Buffer.BlockCopy(payload, 0, frame, 4, payload.Length);
                await pipe.WriteAsync(frame, ct);
                var drain = new byte[1];
                try { while (await pipe.ReadAsync(drain, ct) > 0) { } } catch { }
            }
            catch (OperationCanceledException) { }
            catch (Exception) { }
        }
    }
}
