using System.Globalization;
using System.IO.Ports;
using System.Text;

namespace AuraSensorTestTool;

/// <summary>
/// AuraCom / AURIC 공통 센서 직렬 프로토콜 (실측 캡처 기준).
/// 9600 8N1, DTR+RTS → Rff\r → echo → 10줄 hex → AURA v1.0>>
/// </summary>
public static class AuraComSensorProtocol
{
    public const int BaudRate = 9600;
    public const string MeasureCommand = "Rff\r";
    public const string EndBanner = "AURA v1.0>>";
    public const string TimeoutMessage = "TIME-OUT";
    public const int SampleCount = 10;
    public const int ChannelCount = 5;
    public const int HexLineLength = 28;

    public sealed record Sample
    {
        public int Index { get; init; }
        public int[] Channels { get; init; } = new int[ChannelCount];
        public int ChecksumRaw { get; init; }
        public bool ChecksumOk { get; init; }
        public string RawLine { get; init; } = "";
    }

    public sealed record MeasureResult
    {
        public bool Success { get; init; }
        public bool IsTimeout { get; init; }
        public bool HasBanner { get; init; }
        public string? Error { get; init; }
        public List<Sample> Samples { get; init; } = new();
        public byte[] AData { get; init; } = Array.Empty<byte>();
        public string RawLog { get; init; } = "";
        public double Mean { get; init; }
        public int ColorIndex { get; init; }
        public string ColorName { get; init; } = "";
    }

    public static SerialPort CreatePort(string portName)
    {
        var port = new SerialPort(portName, BaudRate, Parity.None, 8, StopBits.One)
        {
            ReadTimeout = 15000,
            WriteTimeout = 3000,
            Handshake = Handshake.None,
            DtrEnable = true,
            RtsEnable = true,
            Encoding = Encoding.ASCII,
            NewLine = "\r\n"
        };
        return port;
    }

    public static MeasureResult Measure(string portName, Action<string>? onLog = null)
    {
        var log = new StringBuilder();
        void Log(string line)
        {
            log.AppendLine(line);
            onLog?.Invoke(line);
        }

        try
        {
            using var port = CreatePort(portName);
            port.Open();
            port.DiscardInBuffer();
            port.DiscardOutBuffer();

            Log($">> TX: {Escape(MeasureCommand)}");
            port.Write(MeasureCommand);

            var received = ReadUntilComplete(port, TimeSpan.FromSeconds(20), Log);
            return ParseReceived(received, log.ToString());
        }
        catch (TimeoutException)
        {
            return new MeasureResult
            {
                Success = false,
                Error = "응답 시간 초과 (20초). 포트·케이블·DTR/RTS를 확인하세요.",
                RawLog = log.ToString()
            };
        }
        catch (Exception ex)
        {
            return new MeasureResult
            {
                Success = false,
                Error = ex.Message,
                RawLog = log.ToString()
            };
        }
    }

    public static MeasureResult ParseFromLog(string rawLog)
    {
        return ParseReceived(rawLog, rawLog);
    }

    private static string ReadUntilComplete(SerialPort port, TimeSpan timeout, Action<string> log)
    {
        var sb = new StringBuilder();
        var deadline = DateTime.UtcNow + timeout;
        var bannerSeen = false;
        var timeoutSeen = false;
        var lineCount = 0;

        while (DateTime.UtcNow < deadline)
        {
            if (!port.IsOpen) break;
            try
            {
                var chunk = port.ReadExisting();
                if (string.IsNullOrEmpty(chunk))
                {
                    Thread.Sleep(50);
                    continue;
                }

                sb.Append(chunk);
                log($"<< RX: {Escape(chunk)}");

                var text = sb.ToString();
                if (text.Contains(TimeoutMessage, StringComparison.Ordinal))
                    timeoutSeen = true;
                if (text.Contains(EndBanner, StringComparison.Ordinal))
                    bannerSeen = true;

                lineCount = CountHexLines(text);
                if (timeoutSeen && bannerSeen) break;
                if (lineCount >= SampleCount && bannerSeen) break;
            }
            catch (TimeoutException)
            {
                Thread.Sleep(50);
            }
        }

        var final = sb.ToString();
        if (string.IsNullOrWhiteSpace(final))
            throw new TimeoutException("센서 응답 없음 (0바이트).");

        return final;
    }

    private static int CountHexLines(string text)
    {
        var count = 0;
        foreach (var line in SplitLines(text))
        {
            var t = line.Trim();
            if (t.Length == HexLineLength && IsHexLine(t))
                count++;
        }
        return count;
    }

    public static MeasureResult ParseReceived(string received, string rawLog)
    {
        var result = new MeasureResult { RawLog = rawLog };

        if (received.Contains(TimeoutMessage, StringComparison.Ordinal))
        {
            result = result with
            {
                IsTimeout = true,
                HasBanner = received.Contains(EndBanner, StringComparison.Ordinal),
                Success = false,
                Error = "TIME-OUT: 양손이 센서에 접촉되지 않았습니다."
            };
            return Finalize(result);
        }

        var samples = new List<Sample>();
        foreach (var line in SplitLines(received))
        {
            var t = line.Trim();
            if (t.Length != HexLineLength || !IsHexLine(t)) continue;
            if (TryParseSampleLine(t, out var sample))
                samples.Add(sample);
        }

        result = result with
        {
            Samples = samples,
            HasBanner = received.Contains(EndBanner, StringComparison.Ordinal)
        };

        if (samples.Count != SampleCount)
        {
            result = result with
            {
                Success = false,
                Error = $"hex 데이터 줄 수 불일치: {samples.Count}/{SampleCount}"
            };
            return Finalize(result);
        }

        if (samples.Any(s => !s.ChecksumOk))
        {
            result = result with
            {
                Success = false,
                Error = "체크섬 오류가 있는 줄이 있습니다."
            };
            return Finalize(result);
        }

        if (!result.HasBanner)
        {
            result = result with
            {
                Success = false,
                Error = $"종료 배너 '{EndBanner}' 없음"
            };
            return Finalize(result);
        }

        var adata = PackAData(samples);
        var mean = adata.Length > 0 ? adata.Average(b => (double)b) : 0;
        var (colorIndex, colorName) = AuraComColorFromAData.Estimate(mean);

        return Finalize(result with
        {
            Success = true,
            AData = adata,
            Mean = mean,
            ColorIndex = colorIndex,
            ColorName = colorName,
            Error = null
        });
    }

    public static byte[] PackAData(IReadOnlyList<Sample> samples)
    {
        var buf = new byte[SampleCount * ChannelCount];
        var i = 0;
        foreach (var s in samples.OrderBy(x => x.Index))
        {
            for (var ch = 0; ch < ChannelCount; ch++)
                buf[i++] = (byte)(s.Channels[ch] & 0xFF);
        }
        return buf;
    }

    public static bool TryParseSampleLine(string line, out Sample sample)
    {
        sample = new Sample { RawLine = line };
        if (line.Length != HexLineLength) return false;

        try
        {
            var idx = int.Parse(line[..4], NumberStyles.HexNumber);
            var channels = new int[ChannelCount];
            for (var c = 0; c < ChannelCount; c++)
                channels[c] = int.Parse(line.Substring(4 + c * 4, 4), NumberStyles.HexNumber);

            var cs = int.Parse(line[24..], NumberStyles.HexNumber);
            var sum = channels.Sum() & 0xFF;
            var ok = sum == (cs & 0xFF);

            sample = new Sample
            {
                Index = idx,
                Channels = channels,
                ChecksumRaw = cs,
                ChecksumOk = ok,
                RawLine = line
            };
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static MeasureResult Finalize(MeasureResult r) => r;

    private static IEnumerable<string> SplitLines(string text)
    {
        return text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
    }

    private static bool IsHexLine(string s)
    {
        if (s.Length != HexLineLength) return false;
        foreach (var c in s)
            if (!Uri.IsHexDigit(c)) return false;
        return true;
    }

    private static string Escape(string s) =>
        s.Replace("\r", "\\r").Replace("\n", "\\n");
}
