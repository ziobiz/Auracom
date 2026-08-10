using System.IO.Ports;
using System.Management;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace AuraComNext;

/// <summary>
/// USB-UART(CH340/Prolific) · Bluetooth SPP(BT578 등) COM 포트 식별.
/// Windows BT는 보통 송신(Outgoing)·수신(Incoming) COM이 쌍으로 생기며,
/// 측정 앱은 <b>송신(Outgoing)</b> 포트 하나만 양방향으로 사용한다.
/// </summary>
public static class SerialPortCatalog
{
    public enum PortKind
    {
        Unknown,
        UsbUart,
        BluetoothSpp
    }

    public enum BtDirection
    {
        Unknown,
        Outgoing,
        Incoming
    }

    public sealed record PortEntry(
        string PortName,
        string DisplayName,
        PortKind Kind,
        BtDirection Direction,
        bool CanOpen);

    /// <summary>시스템 COM 목록 + Bluetooth 송신/수신 구분.</summary>
    public static IReadOnlyList<PortEntry> ListPorts()
    {
        var openable = new HashSet<string>(
            SerialPort.GetPortNames().Select(p => p.Trim().ToUpperInvariant()),
            StringComparer.OrdinalIgnoreCase);

        var map = new Dictionary<string, PortEntry>(StringComparer.OrdinalIgnoreCase);

        void Upsert(string port, string? desc, PortKind kind, BtDirection dir)
        {
            if (string.IsNullOrWhiteSpace(port)) return;
            port = ExtractComName(port);
            if (!port.StartsWith("COM", StringComparison.OrdinalIgnoreCase)) return;

            var canOpen = openable.Contains(port);
            var dirTag = dir switch
            {
                BtDirection.Outgoing => "송신(Outgoing)",
                BtDirection.Incoming => "수신(Incoming)",
                _ => null
            };
            var parts = new List<string> { port };
            if (!string.IsNullOrWhiteSpace(desc)) parts.Add(desc.Trim());
            if (dirTag != null) parts.Add(dirTag);
            if (!canOpen && kind == PortKind.BluetoothSpp)
                parts.Add("열 수 없음—재등록 필요");
            var display = string.Join(" — ", parts);

            if (map.TryGetValue(port, out var existing))
            {
                var betterKind = existing.Kind == PortKind.Unknown ? kind : existing.Kind;
                if (kind == PortKind.BluetoothSpp) betterKind = PortKind.BluetoothSpp;
                var betterDir = existing.Direction == BtDirection.Unknown ? dir : existing.Direction;
                if (dir != BtDirection.Unknown) betterDir = dir;
                var betterDisplay = display.Length >= existing.DisplayName.Length ? display : existing.DisplayName;
                map[port] = existing with
                {
                    DisplayName = betterDisplay,
                    Kind = betterKind,
                    Direction = betterDir,
                    CanOpen = canOpen || existing.CanOpen
                };
            }
            else
            {
                map[port] = new PortEntry(port, display, kind, dir, canOpen);
            }
        }

        foreach (var p in openable)
            Upsert(p, null, PortKind.Unknown, BtDirection.Unknown);

        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\SERIALCOMM");
            if (key != null)
            {
                foreach (var valueName in key.GetValueNames())
                {
                    var com = key.GetValue(valueName)?.ToString();
                    if (string.IsNullOrWhiteSpace(com)) continue;
                    var isBth = valueName.Contains("Bth", StringComparison.OrdinalIgnoreCase);
                    Upsert(com, isBth ? "Bluetooth SPP" : null,
                        isBth ? PortKind.BluetoothSpp : PortKind.Unknown,
                        BtDirection.Unknown);
                }
            }
        }
        catch { /* ignore */ }

        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Name, Description, PNPDeviceID FROM Win32_PnPEntity WHERE Name LIKE '%(COM%'");
            foreach (ManagementObject mo in searcher.Get())
            {
                var name = mo["Name"]?.ToString() ?? "";
                var desc = mo["Description"]?.ToString() ?? name;
                var pnp = mo["PNPDeviceID"]?.ToString() ?? "";
                var m = Regex.Match(name, @"\((COM\d+)\)", RegexOptions.IgnoreCase);
                if (!m.Success) continue;
                var com = m.Groups[1].Value.ToUpperInvariant();
                var kind = Classify(desc + " " + pnp + " " + name);
                var dir = DetectBtDirection(pnp);
                // 장치 주소/이름으로 설명 보강
                var shortDesc = desc;
                if (pnp.Contains("AAAA15040914", StringComparison.OrdinalIgnoreCase) ||
                    pnp.Contains("0914", StringComparison.OrdinalIgnoreCase))
                    shortDesc = "BT578_SPP";
                Upsert(com, shortDesc, kind, dir);
            }
        }
        catch { /* WMI 실패 시 GetPortNames만 */ }

        for (int i = 1; i <= 20; i++)
            Upsert($"COM{i}", null, PortKind.Unknown, BtDirection.Unknown);

        return map.Values
            .OrderBy(e => ParseComNumber(e.PortName))
            .ToList();
    }

    public static PortEntry? Find(string portName)
    {
        var raw = ExtractComName(portName);
        return ListPorts().FirstOrDefault(e =>
            string.Equals(e.PortName, raw, StringComparison.OrdinalIgnoreCase));
    }

    public static PortKind GetPortKind(string portName) =>
        Find(portName)?.Kind ?? PortKind.Unknown;

    public static bool IsBluetoothSerialPort(string portName) =>
        GetPortKind(portName) == PortKind.BluetoothSpp;

    /// <summary>USB-SERIAL CH340/CH341 — .NET SerialPort.Open이 SetCommState에서 자주 실패.</summary>
    public static bool IsCh340Family(string portName)
    {
        var entry = Find(portName);
        var blob = (entry?.DisplayName ?? "") + " " + ExtractComName(portName);
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Name, Description, PNPDeviceID FROM Win32_PnPEntity WHERE Name LIKE '%(COM%'");
            foreach (ManagementObject mo in searcher.Get())
            {
                var name = mo["Name"]?.ToString() ?? "";
                if (!name.Contains(ExtractComName(portName), StringComparison.OrdinalIgnoreCase))
                    continue;
                blob += " " + name + " " + (mo["Description"]?.ToString() ?? "") + " " +
                        (mo["PNPDeviceID"]?.ToString() ?? "");
            }
        }
        catch { /* ignore */ }

        return blob.Contains("CH340", StringComparison.OrdinalIgnoreCase) ||
               blob.Contains("CH341", StringComparison.OrdinalIgnoreCase) ||
               blob.Contains("1A86", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsBluetoothIncoming(string portName) =>
        Find(portName)?.Direction == BtDirection.Incoming;

    /// <summary>
    /// SerialPort.GetPortNames에 없으면 Open이 FileNotFound 난다.
    /// 장치관리자에만 보이는 좀비 BT COM 감지용.
    /// </summary>
    public static bool IsListedAsOpenable(string portName)
    {
        var raw = ExtractComName(portName);
        return SerialPort.GetPortNames().Any(p =>
            string.Equals(p, raw, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// 같은 COM 번호를 USB(CH340 등)와 Bluetooth가 동시에 쓰는 충돌 감지.
    /// 이 경우 Open이 FileNotFound 로 실패하는 경우가 많다.
    /// </summary>
    public static bool HasComPortConflict(string portName, out string detail)
    {
        detail = "";
        var raw = ExtractComName(portName);
        if (string.IsNullOrEmpty(raw)) return false;

        try
        {
            var hits = new List<string>();
            using var searcher2 = new ManagementObjectSearcher(
                "SELECT Name, Status FROM Win32_PnPEntity WHERE Name LIKE '%COM%'");
            foreach (ManagementObject mo in searcher2.Get())
            {
                var name = mo["Name"]?.ToString() ?? "";
                if (!Regex.IsMatch(name, @"\(" + Regex.Escape(raw) + @"\)", RegexOptions.IgnoreCase) &&
                    !Regex.IsMatch(name, @"\b" + Regex.Escape(raw) + @"\b", RegexOptions.IgnoreCase))
                    continue;
                var status = mo["Status"]?.ToString() ?? "";
                var line = $"{name} [{status}]";
                if (!hits.Contains(line)) hits.Add(line);
            }

            if (hits.Count == 0) return false;

            var hasBt = hits.Any(h =>
                h.Contains("Bluetooth", StringComparison.OrdinalIgnoreCase) ||
                h.Contains("직렬", StringComparison.Ordinal));
            var hasUsb = hits.Any(h =>
                h.Contains("CH340", StringComparison.OrdinalIgnoreCase) ||
                h.Contains("Prolific", StringComparison.OrdinalIgnoreCase) ||
                h.Contains("USB-SERIAL", StringComparison.OrdinalIgnoreCase) ||
                h.Contains("USB Serial", StringComparison.OrdinalIgnoreCase));

            if (hasBt && hasUsb || hits.Count >= 2 && hasUsb)
            {
                detail = string.Join("\n", hits);
                return true;
            }
        }
        catch { /* ignore */ }

        return false;
    }

    public static string ExtractComName(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var t = text.Trim();
        if (t.StartsWith(@"\\.\", StringComparison.OrdinalIgnoreCase))
            t = t.Substring(4);
        var m = Regex.Match(t, @"COM\d+", RegexOptions.IgnoreCase);
        return m.Success ? m.Value.ToUpperInvariant() : t.ToUpperInvariant();
    }

    /// <summary>
    /// PNPDeviceID 휴리스틱.
    /// Incoming: LOCALMFG&amp;0000 + 주소 0 / Outgoing: 원격 장치 주소 포함.
    /// </summary>
    private static BtDirection DetectBtDirection(string pnp)
    {
        if (string.IsNullOrEmpty(pnp) ||
            !pnp.Contains("BTHENUM", StringComparison.OrdinalIgnoreCase))
            return BtDirection.Unknown;

        // 수신(서버) 포트 전형 패턴
        if (pnp.Contains("LOCALMFG&0000", StringComparison.OrdinalIgnoreCase) ||
            pnp.Contains("000000000000", StringComparison.OrdinalIgnoreCase))
            return BtDirection.Incoming;

        // 송신(클라이언트) — 원격 MAC/주소 포함
        if (Regex.IsMatch(pnp, @"_[0-9A-F]{8,}_C", RegexOptions.IgnoreCase) ||
            pnp.Contains("LOCALMFG&0002", StringComparison.OrdinalIgnoreCase) ||
            pnp.Contains("LOCALMFG&0001", StringComparison.OrdinalIgnoreCase))
            return BtDirection.Outgoing;

        return BtDirection.Unknown;
    }

    private static PortKind Classify(string blob)
    {
        if (blob.Contains("Bluetooth", StringComparison.OrdinalIgnoreCase) ||
            blob.Contains("BTHENUM", StringComparison.OrdinalIgnoreCase) ||
            blob.Contains("BthModem", StringComparison.OrdinalIgnoreCase) ||
            blob.Contains("BT578", StringComparison.OrdinalIgnoreCase))
            return PortKind.BluetoothSpp;

        if (blob.Contains("CH340", StringComparison.OrdinalIgnoreCase) ||
            blob.Contains("CH341", StringComparison.OrdinalIgnoreCase) ||
            blob.Contains("1A86", StringComparison.OrdinalIgnoreCase) ||
            blob.Contains("Prolific", StringComparison.OrdinalIgnoreCase) ||
            blob.Contains("067B", StringComparison.OrdinalIgnoreCase) ||
            blob.Contains("USB-SERIAL", StringComparison.OrdinalIgnoreCase) ||
            blob.Contains("USB Serial", StringComparison.OrdinalIgnoreCase))
            return PortKind.UsbUart;

        return PortKind.Unknown;
    }

    private static int ParseComNumber(string port)
    {
        var m = Regex.Match(port, @"\d+");
        return m.Success && int.TryParse(m.Value, out var n) ? n : 999;
    }
}
