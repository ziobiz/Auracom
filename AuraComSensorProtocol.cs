using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace AuraComNext;

/// <summary>
/// AURA 센서 직렬 프로토콜 (Free DMS / 오라컴 실측 캡처로 확정).
/// <para>
/// 9600 8N1, DTR+RTS → <c>Rff\r</c> → echo → 약 1.5s 후
/// ASCII hex 샘플 10줄(각 28자) + <c>AURA v1.0&gt;&gt;</c>
/// </para>
/// 샘플 줄: <c>IIII C0C0 C1C1 C2C2 C3C3 C4C4 CSUM</c> (각 4 hex)
/// checksum = (ch0+…+ch4) &amp; 0xFF (CSUM 하위 바이트)
/// ADATA 50B = 10샘플 × 5채널 하위 바이트 (sample-major)
/// </summary>
public static class AuraComSensorProtocol
{
    public const int BaudRate = 9600;
    public const string MeasureCommand = "Rff\r";
    public const string EndBanner = "AURA v1.0>>";
    public const int SampleCount = 10;
    public const int ChannelCount = 5;
    public const int HexLineLength = 28;

    public sealed class Sample
    {
        public int Index { get; init; }
        public ushort[] Channels { get; init; } = new ushort[ChannelCount];
        public ushort ChecksumField { get; init; }
        public bool ChecksumOk { get; init; }
    }

    public sealed class MeasureResult
    {
        public bool Success { get; init; }
        public string? Error { get; init; }
        public Sample[] Samples { get; init; } = Array.Empty<Sample>();
        /// <summary>50바이트 ADATA (오라컴 AURADATA.ADATA와 동일 패킹).</summary>
        public byte[] AData { get; init; } = Array.Empty<byte>();
        public string ADataHex => Convert.ToHexString(AData);
        public double Mean => AData.Length == 0 ? 0 : AData.Average(b => (double)b);
        /// <summary>ADATA 평균 기반 COLOR 1~7 (<see cref="AuraComColorFromAData"/>).</summary>
        public int EstimatedColor => AuraComColorFromAData.EstimateColor(AData);
        public string? Banner { get; init; }
        public string? Echo { get; init; }
        /// <summary>센서가 보낸 비샘플 문구 (예: TIME-OUT).</summary>
        public string? DeviceMessage { get; init; }
        /// <summary>양손 미접촉(센서 TIME-OUT / NO_CONTACT). LINK_SILENCE와 혼동 금지.</summary>
        public bool IsHandContactFailure =>
            DeviceMessage != null && (
                DeviceMessage.Contains("TIME-OUT", StringComparison.OrdinalIgnoreCase) ||
                DeviceMessage.Contains("TIMEOUT", StringComparison.OrdinalIgnoreCase) ||
                DeviceMessage.Contains("NO_CONTACT", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// System.IO.Ports는 포트명을 검증하므로 <c>COMn</c> 평문만 사용한다.
    /// (<c>\\.\COMn</c> 은 ArgumentException을 유발하는 경우가 많음)
    /// </summary>
    public static string NormalizePortName(string portName)
    {
        var p = SerialPortCatalog.ExtractComName(portName);
        if (p.StartsWith(@"\\.\", StringComparison.OrdinalIgnoreCase))
            p = p.Substring(4);
        return p.ToUpperInvariant();
    }

    /// <summary>
    /// 센서 포트 Open.
    /// USB-UART: DTR/RTS는 Open 이후 (CH340 완화).
    /// CH340: .NET SerialPort가 실패하면 Win32 CreateFile 폴백.
    /// Bluetooth SPP(BT578 등): DTR/RTS 사용 안 함, 긴 settle·재시도 (RFCOMM).
    /// </summary>
    public static SensorSerialPort OpenSensorPort(
        string portName,
        int readTimeoutMs = 500,
        int writeTimeoutMs = 2000,
        int settleMs = 200)
    {
        return SensorSerialPort.Open(portName, readTimeoutMs, writeTimeoutMs, settleMs);
    }

    /// <summary>포트가 열려 있는지·센서에 접근 가능한지 확인.</summary>
    public static bool TryCheckPortConnected(string portName, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(portName))
        {
            error = AuraComUiMessages.SetupPortAgain;
            return false;
        }

        var raw = SerialPortCatalog.ExtractComName(portName);
        if (SerialPortCatalog.HasComPortConflict(raw, out var conflictDetail))
        {
            error = AuraComUiMessages.CheckCommCableComConflict + "\n\n" + conflictDetail;
            return false;
        }

        if (!SerialPortCatalog.IsListedAsOpenable(raw))
        {
            var entry = SerialPortCatalog.Find(raw);
            error = entry?.Kind == SerialPortCatalog.PortKind.BluetoothSpp
                ? AuraComUiMessages.CheckCommCableBluetoothZombie
                : AuraComUiMessages.CheckCommCable;
            return false;
        }

        if (SerialPortCatalog.IsBluetoothIncoming(raw))
        {
            error = AuraComUiMessages.CheckCommCableBluetoothIncoming;
            return false;
        }

        // BT SPP Outgoing: Open→즉시 Close 하면 RFCOMM이 깨질 수 있어 목록 확인만
        if (SerialPortCatalog.IsBluetoothSerialPort(raw))
            return true;

        try
        {
            using var port = OpenSensorPort(raw, readTimeoutMs: 300, writeTimeoutMs: 500, settleMs: 80);
            port.Close();
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            error = AuraComUiMessages.CheckCommCableBusy;
            return false;
        }
        catch (Exception ex)
        {
            error = FormatPortOpenError(ex, raw);
            return false;
        }
    }

    /// <summary>CH340 / Bluetooth SPP Open 실패 시 상세 메시지.</summary>
    public static string FormatPortOpenError(Exception ex, string? portName = null)
    {
        var msg = ex.Message ?? "";
        var isBt = !string.IsNullOrWhiteSpace(portName) && SerialPortCatalog.IsBluetoothSerialPort(portName);
        var isCh340 = !string.IsNullOrWhiteSpace(portName) && SerialPortCatalog.IsCh340Family(portName);

        if (ex is FileNotFoundException ||
            msg.Contains("Could not find file", StringComparison.OrdinalIgnoreCase) ||
            msg.Contains("파일을 찾을 수 없", StringComparison.Ordinal))
        {
            return AuraComUiMessages.CheckCommCableBluetoothZombie;
        }

        if (isBt ||
            msg.Contains("Bluetooth", StringComparison.OrdinalIgnoreCase) ||
            msg.Contains("RFCOMM", StringComparison.OrdinalIgnoreCase) ||
            msg.Contains("BthModem", StringComparison.OrdinalIgnoreCase))
        {
            return AuraComUiMessages.CheckCommCableBluetoothHint + "\n(" + msg + ")";
        }

        if (isCh340 ||
            SensorSerialPort.IsDeviceNotFunctioning(ex) ||
            msg.Contains("CH340", StringComparison.OrdinalIgnoreCase) ||
            msg.Contains("기능을 하지", StringComparison.Ordinal) ||
            msg.Contains("작동하지", StringComparison.Ordinal) ||
            msg.Contains("not functioning", StringComparison.OrdinalIgnoreCase) ||
            msg.Contains("SetCommState", StringComparison.OrdinalIgnoreCase) ||
            msg.Contains("com-state", StringComparison.OrdinalIgnoreCase))
        {
            return AuraComUiMessages.CheckCommCableCh340Hint + "\n(" + msg + ")";
        }

        return AuraComUiMessages.CheckCommCable + "\n(" + msg + ")";
    }

    public const int HandContactTimeoutMs = 5000;
    /// <summary>진단용 하한(참고). 측정 경로에서는 약신호도 버리지 않고 합산한다.</summary>
    public const int MinSampleChannelSum = 80;
    /// <summary>진단용: 채널 값이 이 값 이하면 '죽은' 채널로 봄.</summary>
    public const int DeadChannelThreshold = 3;
    /// <summary>진단용: 죽은 채널 개수 기준.</summary>
    public const int MaxDeadChannelsPerSample = 2;

    /// <summary>
    /// COM 포트를 열어 1회 측정. 호출 전에 오라컴 등 다른 앱이 포트를 닫아 두어야 한다.
    /// 시작은 양손 접지 필요(센서 <c>TIME-OUT</c> / 첫 샘플 <paramref name="handContactTimeoutMs"/> 이내).
    /// 시작 후 수신 샘플(약신호·한손·체크섬 이상 포함)은 버리지 않고 모두 ADATA에 넣고
    /// 50바이트 합산 평균으로 COLOR를 산출한다 (오라컴과 동일).
    /// </summary>
    public static MeasureResult Measure(
        string portName,
        int handContactTimeoutMs = HandContactTimeoutMs,
        int measureTimeoutMs = 15000,
        CancellationToken ct = default,
        Action<Sample, int>? onSample = null,
        Action<string>? onStatus = null)
    {
        try
        {
            onStatus?.Invoke("포트 여는 중…");
            var isBt = SerialPortCatalog.IsBluetoothSerialPort(portName);
            if (isBt)
            {
                if (handContactTimeoutMs < 8000) handContactTimeoutMs = 8000;
                if (measureTimeoutMs < 25000) measureTimeoutMs = 25000;
                onStatus?.Invoke("Bluetooth 연결 중…");
            }

            using var port = OpenSensorPort(
                portName,
                readTimeoutMs: isBt ? 2000 : 500,
                writeTimeoutMs: isBt ? 5000 : 2000,
                settleMs: isBt ? 800 : 150);
            if (port.Backend == "Win32")
                onStatus?.Invoke("CH340 Win32 포트 연결됨…");
            port.DiscardInBuffer();
            port.DiscardOutBuffer();

            onStatus?.Invoke(AuraComUiMessages.OnPhotographing);
            var cmd = Encoding.ASCII.GetBytes(MeasureCommand);
            port.Write(cmd, 0, cmd.Length);

            var contactDeadline = DateTime.UtcNow.AddMilliseconds(handContactTimeoutMs);
            var samples = new List<Sample>(SampleCount);
            string? echo = null;
            string? banner = null;
            string? deviceMessage = null;
            var lineBuf = new StringBuilder();
            bool measuring = false;
            var measureDeadline = contactDeadline;
            int bytesRead = 0;
            bool commandResent = false;
            var retryAt = DateTime.UtcNow.AddMilliseconds(isBt ? 1500 : 800);

            while (DateTime.UtcNow < (measuring ? measureDeadline : contactDeadline)
                   && samples.Count < SampleCount
                   && banner == null
                   && deviceMessage == null)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    int b = port.ReadByte();
                    if (b < 0) continue;
                    bytesRead++;
                    char c = (char)b;
                    if (c == '\r') continue;
                    if (c == '\n')
                    {
                        int before = samples.Count;
                        string? echoBefore = echo;
                        var line = lineBuf.ToString().Trim();
                        lineBuf.Clear();

                        var parsed = new List<Sample>();
                        string? echoTmp = echo, bannerTmp = banner, msgTmp = deviceMessage;
                        ProcessLine(line, ref echoTmp, ref bannerTmp, ref msgTmp, parsed);
                        echo = echoTmp; banner = bannerTmp; deviceMessage = msgTmp;

                        // 약신호·한손 샘플도 버리지 않음 — 모두 합산(ADATA) 대상
                        foreach (var s in parsed)
                        {
                            if (samples.Count >= SampleCount) break;
                            samples.Add(s);
                        }

                        if (echo != null && echoBefore == null)
                            onStatus?.Invoke(AuraComUiMessages.PleaseWait);
                        if (samples.Count > before)
                        {
                            if (!measuring)
                            {
                                measuring = true;
                                measureDeadline = DateTime.UtcNow.AddMilliseconds(measureTimeoutMs);
                                onStatus?.Invoke(AuraComUiMessages.OnPhotographing);
                            }
                            onSample?.Invoke(samples[^1], samples.Count);
                        }
                    }
                    else
                    {
                        lineBuf.Append(c);
                        if (lineBuf.Length >= EndBanner.Length &&
                            lineBuf.ToString().Contains("AURA", StringComparison.OrdinalIgnoreCase))
                        {
                            banner = lineBuf.ToString().Trim();
                            lineBuf.Clear();
                            break;
                        }
                        if (lineBuf.Length > 256) lineBuf.Clear();
                    }
                }
                catch (TimeoutException)
                {
                    // USB: echo가 전혀 없으면 Rff 1회 재전송
                    if (!commandResent && bytesRead == 0 && DateTime.UtcNow >= retryAt)
                    {
                        commandResent = true;
                        onStatus?.Invoke("센서 응답 없음 — 측정 명령 재전송…");
                        try { port.DiscardInBuffer(); } catch { /* ignore */ }
                        port.Write(cmd, 0, cmd.Length);
                    }
                }
            }

            if (lineBuf.Length > 0 && banner == null && deviceMessage == null)
            {
                var parsed = new List<Sample>();
                ProcessLine(lineBuf.ToString().Trim(), ref echo, ref banner, ref deviceMessage, parsed);
                foreach (var s in parsed)
                {
                    if (samples.Count < SampleCount) samples.Add(s);
                }
            }

            // 샘플 없음: 완전 무응답(링크/배선) vs 센서 TIME-OUT(양손 미접촉) 구분
            if (samples.Count == 0)
            {
                bool sensorSpoke =
                    bytesRead > 0 ||
                    !string.IsNullOrEmpty(echo) ||
                    !string.IsNullOrEmpty(deviceMessage) ||
                    !string.IsNullOrEmpty(banner);
                if (!sensorSpoke)
                {
                    return new MeasureResult
                    {
                        Success = false,
                        Error = AuraComUiMessages.CheckCommCableNoSensorReplyFor(portName),
                        Echo = echo,
                        Banner = banner,
                        DeviceMessage = "LINK_SILENCE"
                    };
                }

                return new MeasureResult
                {
                    Success = false,
                    Error = AuraComUiMessages.BothHandsRequired,
                    Echo = echo,
                    Banner = banner,
                    DeviceMessage = deviceMessage ?? "NO_CONTACT"
                };
            }

            if (banner == null && samples.Count >= SampleCount)
            {
                var extraDeadline = DateTime.UtcNow.AddMilliseconds(2000);
                while (DateTime.UtcNow < extraDeadline && banner == null)
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        int b = port.ReadByte();
                        if (b < 0) continue;
                        char c = (char)b;
                        if (c == '\r') continue;
                        if (c == '\n')
                        {
                            var line = lineBuf.ToString().Trim();
                            lineBuf.Clear();
                            if (line.Contains("AURA", StringComparison.OrdinalIgnoreCase))
                                banner = line;
                        }
                        else
                        {
                            lineBuf.Append(c);
                            if (lineBuf.ToString().Contains("AURA", StringComparison.OrdinalIgnoreCase))
                            {
                                banner = lineBuf.ToString().Trim();
                                break;
                            }
                            if (lineBuf.Length > 256) lineBuf.Clear();
                        }
                    }
                    catch (TimeoutException) { }
                }
            }

            // 10개 미만이어도 수신분 전부 합산. 빈 슬롯은 마지막 샘플로 채워 ADATA 50B 유지
            // (0으로 패딩하면 mean이 인위적으로 Red로 떨어짐)
            if (samples.Count < SampleCount)
            {
                var last = samples[^1];
                while (samples.Count < SampleCount)
                    samples.Add(last);
            }

            // 체크섬 불일치도 버리지 않음 — 약신호 포함 전 샘플을 ADATA에 합산
            var adata = PackAData(samples);
            return new MeasureResult
            {
                Success = true,
                Samples = samples.ToArray(),
                AData = adata,
                Echo = echo,
                Banner = banner ?? EndBanner,
                DeviceMessage = deviceMessage
            };
        }
        catch (UnauthorizedAccessException)
        {
            return new MeasureResult
            {
                Success = false,
                Error = AuraComUiMessages.CheckCommCable
            };
        }
        catch (OperationCanceledException)
        {
            return new MeasureResult { Success = false, Error = "취소됨." };
        }
        catch (Exception ex)
        {
            return new MeasureResult { Success = false, Error = FormatPortOpenError(ex, portName) };
        }
    }

    /// <summary>진단용. 측정 경로에서는 호출하지 않음 — 약신호도 합산한다.</summary>
    public static bool IsSampleEnergetic(Sample sample)
    {
        if (sample.Channels.Length < ChannelCount) return false;
        int sum = 0, dead = 0;
        for (int i = 0; i < ChannelCount; i++)
        {
            int v = sample.Channels[i] & 0xFF;
            sum += v;
            if (v <= DeadChannelThreshold) dead++;
        }
        if (dead >= MaxDeadChannelsPerSample) return false;
        if (sum < MinSampleChannelSum) return false;
        return true;
    }

    /// <summary>진단용. 측정 경로에서는 사용하지 않음.</summary>
    public static bool IsADataPlausible(byte[] aData, out string? error)
    {
        error = null;
        if (aData is not { Length: >= 50 })
        {
            error = "ADATA 길이 오류.";
            return false;
        }
        int zeros = 0, sum = 0;
        for (int i = 0; i < 50; i++)
        {
            sum += aData[i];
            if (aData[i] == 0) zeros++;
        }
        double mean = sum / 50.0;
        if (zeros >= 15)
        {
            error = $"신호 공백이 많습니다(zero={zeros}). 양손 접촉 후 다시 측정해 주세요.";
            return false;
        }
        if (mean < 12)
        {
            error = $"센서 평균이 너무 낮습니다(mean={mean:0.0}). 손 위치를 바꿔 다시 측정해 주세요.";
            return false;
        }
        return true;
    }

    private static void ProcessLine(
        string line,
        ref string? echo,
        ref string? banner,
        ref string? deviceMessage,
        List<Sample> samples)
    {
        if (line.Length == 0) return;

        if (echo == null && line.StartsWith("Rff", StringComparison.OrdinalIgnoreCase))
        {
            echo = line;
            return;
        }

        if (line.Contains("AURA", StringComparison.OrdinalIgnoreCase))
        {
            banner = line;
            return;
        }

        if (line.Contains("TIME-OUT", StringComparison.OrdinalIgnoreCase) ||
            line.Contains("TIMEOUT", StringComparison.OrdinalIgnoreCase) ||
            line.Contains("ERROR", StringComparison.OrdinalIgnoreCase))
        {
            deviceMessage = line;
            return;
        }

        if (TryParseSampleLine(line, out var sample))
            samples.Add(sample);
        else if (deviceMessage == null && line.Length < 40 && !IsAllHex(line))
            deviceMessage = line;
    }

    private static bool IsAllHex(string s)
    {
        foreach (var c in s)
            if (!Uri.IsHexDigit(c)) return false;
        return s.Length > 0;
    }

    public static bool TryParseSampleLine(string line, out Sample sample)
    {
        sample = new Sample();
        if (string.IsNullOrWhiteSpace(line)) return false;
        line = line.Trim();
        if (line.Length != HexLineLength) return false;
        for (int i = 0; i < line.Length; i++)
        {
            if (!Uri.IsHexDigit(line[i])) return false;
        }

        try
        {
            int idx = int.Parse(line.AsSpan(0, 4), NumberStyles.HexNumber);
            var ch = new ushort[ChannelCount];
            for (int i = 0; i < ChannelCount; i++)
                ch[i] = ushort.Parse(line.AsSpan(4 + i * 4, 4), NumberStyles.HexNumber);
            ushort csum = ushort.Parse(line.AsSpan(4 + ChannelCount * 4, 4), NumberStyles.HexNumber);
            int sum = 0;
            for (int i = 0; i < ChannelCount; i++) sum += ch[i];
            bool ok = (sum & 0xFF) == (csum & 0xFF);

            sample = new Sample
            {
                Index = idx,
                Channels = ch,
                ChecksumField = csum,
                ChecksumOk = ok
            };
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static byte[] PackAData(IReadOnlyList<Sample> samples)
    {
        var buf = new byte[SampleCount * ChannelCount];
        int n = Math.Min(samples.Count, SampleCount);
        for (int s = 0; s < n; s++)
        {
            var ch = samples[s].Channels;
            for (int c = 0; c < ChannelCount; c++)
                buf[s * ChannelCount + c] = (byte)(ch[c] & 0xFF);
        }
        return buf;
    }

    /// <summary>오라컴 COLOR — <see cref="AuraComColorFromAData"/>에 위임 (DB 실측 검증).</summary>
    public static int EstimateColorFromMean(double mean) =>
        AuraComColorFromAData.EstimateColorFromMean(mean);

    public static string ColorName(int color) => AuraComColorFromAData.ColorName(color);
}
