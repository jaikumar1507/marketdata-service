using System;
using System.Buffers;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MarketData.Api.Models;

namespace MarketData.Api.Services;

public class Mt5TcpListener : BackgroundService
{
    private const int PORT = 9000;
    private const byte J = 0x4A; // 'J'
    private const byte F = 0x46; // 'F'

    private readonly ILogger<Mt5TcpListener> _logger;
    private readonly SymbolRegistry _registry;

    public Mt5TcpListener(
        ILogger<Mt5TcpListener> logger,
        SymbolRegistry registry)
    {
        _logger = logger;
        _registry = registry;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var listener = new TcpListener(IPAddress.Any, PORT);
        listener.Start();

        _logger.LogInformation("[TCP] MT5 Listener started on port {Port}", PORT);

        while (!stoppingToken.IsCancellationRequested)
        {
            var client = await listener.AcceptTcpClientAsync(stoppingToken);
            _logger.LogInformation("[TCP] Client connected: {EndPoint}", client.Client.RemoteEndPoint);
            _ = Task.Run(() => HandleClientAsync(client, stoppingToken));
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        var buffer = new List<byte>(64 * 1024);
        var stream = client.GetStream();
        var temp = new byte[8192];

        try
        {
            while (!ct.IsCancellationRequested && client.Connected)
            {
                int read = await stream.ReadAsync(temp, ct);
                if (read <= 0) break;

                buffer.AddRange(temp.AsSpan(0, read).ToArray());

                while (TryExtractFrame(buffer, out var msgType, out var payload))
                {
                    ProcessPayload(msgType, payload);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[TCP] Client disconnected");
        }
        finally
        {
            client.Close();
        }
    }

    // ================= FRAME PARSER =================
    private bool TryExtractFrame(List<byte> buffer, out byte msgType, out byte[] payload)
    {
        msgType = 0;
        payload = Array.Empty<byte>();

        if (buffer.Count < 11) return false;

        int start = buffer.IndexOf(J);
        if (start < 0 || start + 1 >= buffer.Count || buffer[start + 1] != F)
        {
            buffer.Clear();
            return false;
        }

        if (buffer.Count < start + 11) return false;

        msgType = buffer[start + 3];
        ushort length = BitConverter.ToUInt16(buffer.GetRange(start + 4, 2).ToArray(), 0);

        int frameSize = 11 + length;
        if (buffer.Count < start + frameSize) return false;

        payload = buffer.GetRange(start + 11, length).ToArray();
        buffer.RemoveRange(0, start + frameSize);
        return true;
    }

    // ================= PAYLOAD =================
    private void ProcessPayload(byte msgType, byte[] payload)
    {
        var span = new ReadOnlySpan<byte>(payload);
        int pos = 0;

        try
        {
            if (msgType == 0x03) // SYMBOL MAP
            {
                int id = 0;
                string name = "";

                while (pos < span.Length)
                {
                    byte tag = span[pos++];
                    ushort len = BitConverter.ToUInt16(span.Slice(pos, 2)); pos += 2;

                    if (tag == 10)
                        id = BitConverter.ToUInt16(span.Slice(pos, len));
                    else if (tag == 11)
                        name = System.Text.Encoding.UTF8.GetString(span.Slice(pos, len));

                    pos += len;

                    if (tag == 0)
                    {
                        _registry.Register(id, name);
                        _logger.LogInformation("[SYMBOL] {Id} -> {Name}", id, name);
                    }
                }
            }
            else if (msgType == 0x01) // TICK
            {
                int symbolId = 0;
                double bid = 0;
                double ask = 0;

                while (pos < span.Length)
                {
                    byte tag = span[pos++];
                    ushort len = BitConverter.ToUInt16(span.Slice(pos, 2)); pos += 2;

                    if (tag == 1)
                        symbolId = BitConverter.ToUInt16(span.Slice(pos, len));
                    else if (tag == 2)
                        bid = BitConverter.ToDouble(span.Slice(pos, len));
                    else if (tag == 3)
                        ask = BitConverter.ToDouble(span.Slice(pos, len));

                    pos += len;

                    if (tag == 0)
                    {
                        _registry.TryGet(symbolId, out var info);

                        TickChannel.Channel.Writer.TryWrite(new TickData
                        {
                            Symbol = info?.Name ?? $"#{symbolId}",
                            Bid = SafeDecimal(bid),
                            Ask = SafeDecimal(ask),
                            Timestamp = DateTime.UtcNow
                        });
                    }
                }
            }
        }
        catch
        {
            _logger.LogWarning("[TCP] Payload skipped (corrupted frame)");
        }
    }

    private static decimal SafeDecimal(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            return 0m;

        if (value > (double)decimal.MaxValue)
            return decimal.MaxValue;

        if (value < (double)decimal.MinValue)
            return decimal.MinValue;

        return (decimal)value;
    }
}
