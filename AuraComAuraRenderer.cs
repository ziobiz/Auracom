using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace AuraComNext;

/// <summary>
/// 오라컴 홀리스틱뷰 — <c>C:\AuraCom\Data</c> 실측 JPEG를 그대로 사용.
/// <para>
/// 같은 COLOR 뱅크에서 ADATA 최근접을 고르되, 머리 실루엣이 오라색으로 덮인
/// 샘플(노란 얼굴+미간 구멍 등)은 제외합니다. 미간 회백 구멍만 실루엣 회색으로 메웁니다.
/// </para>
/// </summary>
public static class AuraComAuraRenderer
{
    public const int Width = 320;
    public const int Height = 240;

    private static readonly object Lock = new();
    private static readonly Dictionary<int, List<BankSample>> BankByColor = new();
    private static bool _loaded;

    private sealed class BankSample
    {
        public required Bitmap Image;
        public required string Path;
        public byte[]? AData;
        public bool IsPrimary;
        public double HueScore;
    }

    public static void SaveJpeg(string path, int colorCode, byte[] aData, long jpegQuality = 90L)
    {
        using var bmp = Render(colorCode, aData);
        SaveJpegBitmap(bmp, path, jpegQuality);
    }

    public static Bitmap Render(int colorCode, byte[] aData)
    {
        EnsureLoaded();
        int code = aData is { Length: >= 50 }
            ? AuraComColorFromAData.EstimateColor(aData)
            : Math.Clamp(colorCode, 1, 7);
        code = Math.Clamp(code, 1, 7);

        var src = PickBankImage(code, aData);
        if (src == null)
        {
            var blank = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
            using var g = Graphics.FromImage(blank);
            g.Clear(Color.Black);
            return blank;
        }

        var dst = CloneBitmap(src);
        SoftFixFaceHotspot(dst); // 미간 회백/시안 점만 (오라 색은 건드리지 않음)
        ApplyADataIntensity(dst, aData);
        return dst;
    }

    /// <summary>
    /// 오라컴 COM/테스트 라이브러리 세션(J000108~J000118)이면 true.
    /// AURIC이 저장한 TESTCOM01(J000106) 등은 false — 재렌더·표시 교정 허용.
    /// </summary>
    public static bool IsAuraComOriginalSession(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return false;
        var shortName = Path.GetFileName(fileName);
        if (shortName.StartsWith("J000106_", StringComparison.OrdinalIgnoreCase))
            return false;
        if (!IsLibraryCustomerPrefix(shortName))
            return false;
        foreach (var root in EnumerateAuraComDataRoots())
        {
            var p = Path.Combine(root, shortName);
            if (File.Exists(p)) return true;
        }
        return false;
    }

    private static bool IsLibraryCustomerPrefix(string fileName)
    {
        foreach (var prefix in new[]
                 {
                     "J000108_", "J000109_", "J000110_", "J000111_",
                     "J000112_", "J000113_", "J000114_", "J000115_",
                     "J000116_", "J000117_", "J000118_", "J000119_"
                 })
        {
            if (fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public static string? ResolveAuraComOriginalPath(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return null;
        var shortName = Path.GetFileName(fileName);
        foreach (var root in EnumerateAuraComDataRoots())
        {
            var p = Path.Combine(root, shortName);
            if (File.Exists(p)) return p;
        }
        return null;
    }

    /// <summary>런타임 저장분을 뱅크에 넣지 않음 — AURIC 재렌더가 뱅크를 오염시키던 문제 방지.</summary>
    public static void RegisterRuntimeSample(string fileName, int colorCode, byte[] aData, string jpegPath)
    {
        // no-op
    }

    private static Bitmap? PickBankImage(int colorCode, byte[] aData)
    {
        lock (Lock)
        {
            if (!BankByColor.TryGetValue(colorCode, out var list) || list.Count == 0)
                return null;

            // 색 순도·실루엣 상위권만 후보 (머리 전체가 오라색으로 찬 샘플 제외)
            double maxHue = list.Max(s => s.HueScore);
            double hueFloor = Math.Max(0.20, maxHue * 0.40);
            var pure = list.Where(s => s.HueScore >= hueFloor).ToList();
            if (pure.Count == 0) pure = list.OrderByDescending(s => s.HueScore).Take(Math.Max(1, list.Count / 2)).ToList();

            BankSample? best = null;
            double bestDist = double.MaxValue;
            if (aData is { Length: >= 50 })
            {
                foreach (var s in pure)
                {
                    if (s.AData is not { Length: >= 50 }) continue;
                    int sampleColor = AuraComColorFromAData.EstimateColor(s.AData);
                    if (sampleColor != colorCode) continue;
                    double d = AuraComColorFromAData.Distance(aData, s.AData);
                    // 약간의 순도 보너스 (거리 동점이면 더 초록/해당색인 쪽)
                    d -= s.HueScore * 800.0;
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = s;
                    }
                }
            }
            if (best != null) return best.Image;

            return pure.OrderByDescending(s => s.HueScore)
                       .ThenByDescending(s => s.IsPrimary)
                       .First().Image;
        }
    }

    /// <summary>
    /// 미간·이마의 회백/시안/회색 구멍을 얼굴 실루엣 회색으로 메움.
    /// (노란 오라가 얼굴을 채운 채 미간만 회색 구멍인 아티팩트 제거)
    /// </summary>
    private static void SoftFixFaceHotspot(Bitmap bmp)
    {
        var rect = new Rectangle(0, 0, Width, Height);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
        try
        {
            int stride = Math.Abs(data.Stride);
            var buf = new byte[stride * Height];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buf, 0, buf.Length);

            // 볼·턱 쪽 실루엣 회색 기준색
            float mr = 175, mg = 170, mb = 165;
            var refs = new List<(byte R, byte G, byte B)>(128);
            for (int y = 118; y <= 145; y++)
            for (int x = 140; x <= 180; x++)
            {
                float dx = (x - 160f) / 22f, dy = (y - 130f) / 18f;
                if (dx * dx + dy * dy > 1f) continue;
                int j = y * stride + x * 3;
                float b = buf[j], g = buf[j + 1], r = buf[j + 2];
                float lum = 0.299f * r + 0.587f * g + 0.114f * b;
                float maxc = Math.Max(r, Math.Max(g, b));
                float minc = Math.Min(r, Math.Min(g, b));
                float sat = maxc <= 1e-3f ? 0f : (maxc - minc) / maxc;
                if (lum is >= 55f and <= 185f && sat < 0.18f)
                    refs.Add(((byte)r, (byte)g, (byte)b));
            }
            if (refs.Count >= 6)
            {
                refs.Sort((a, b) => (a.R + a.G + a.B).CompareTo(b.R + b.G + b.B));
                var med = refs[refs.Count / 2];
                mr = med.R; mg = med.G; mb = med.B;
            }

            // 이마·미간 (조금 넓게)
            const float cx = 160f, cy = 108f, rx = 22f, ry = 24f;
            for (int y = (int)(cy - ry); y <= (int)(cy + ry); y++)
            {
                if ((uint)y >= Height) continue;
                for (int x = (int)(cx - rx); x <= (int)(cx + rx); x++)
                {
                    if ((uint)x >= Width) continue;
                    float ndx = (x - cx) / rx, ndy = (y - cy) / ry;
                    float d2 = ndx * ndx + ndy * ndy;
                    if (d2 > 1f) continue;

                    int i = y * stride + x * 3;
                    float b = buf[i], g = buf[i + 1], r = buf[i + 2];
                    float lum = 0.299f * r + 0.587f * g + 0.114f * b;
                    float maxc = Math.Max(r, Math.Max(g, b));
                    float minc = Math.Min(r, Math.Min(g, b));
                    float sat = maxc <= 1e-3f ? 0f : (maxc - minc) / maxc;

                    // 회백 구멍·시안 점·밝은 회색 타원
                    bool pale = lum > 160f && sat < 0.26f;
                    bool cyan = b > r + 22f && b > g + 5f && b > 130f && lum > 115f;
                    bool greyHole = lum is >= 150f and <= 210f && sat < 0.20f &&
                                    Math.Abs(r - g) < 28f && Math.Abs(g - b) < 28f;
                    if (!pale && !cyan && !greyHole) continue;

                    float amount = cyan ? 0.85f : 0.92f;
                    amount *= (0.65f + 0.35f * Math.Clamp(1f - d2, 0f, 1f));
                    buf[i] = (byte)Math.Clamp(b * (1 - amount) + mb * amount, 0, 255);
                    buf[i + 1] = (byte)Math.Clamp(g * (1 - amount) + mg * amount, 0, 255);
                    buf[i + 2] = (byte)Math.Clamp(r * (1 - amount) + mr * amount, 0, 255);
                }
            }

            System.Runtime.InteropServices.Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    /// <summary>
    /// 뱅크 품질: 오라 링의 해당색 + 머리 실루엣(회색) 유지.
    /// 머리가 오라색으로 가득 찬 샘플(노란 얼굴+미간 구멍)은 강하게 감점.
    /// </summary>
    private static double ScoreHueMatch(Bitmap bmp, int colorCode)
    {
        int ringMatch = 0, ringClash = 0, ringN = 0;
        int headGrey = 0, headFlood = 0, headN = 0, faceHot = 0;

        for (int y = 50; y < 160; y += 2)
        for (int x = 110; x < 210; x += 2)
        {
            float dx = (x - 160f) / 36f, dy = (y - 108f) / 42f;
            float d2 = dx * dx + dy * dy;
            var p = bmp.GetPixel(x, y);
            float lum = 0.299f * p.R + 0.587f * p.G + 0.114f * p.B;
            if (lum < 30f) continue;
            int mx = Math.Max(p.R, Math.Max(p.G, p.B));
            int mn = Math.Min(p.R, Math.Min(p.G, p.B));
            float sat = mx == 0 ? 0 : (mx - mn) / (float)mx;

            bool isMatch = IsColorMatch(p, colorCode);
            bool isClash = IsColorClash(p, colorCode);
            bool isGrey = lum is >= 50f and <= 195f && sat < 0.20f;

            if (d2 < 0.55f)
            {
                headN++;
                if (isGrey) headGrey++;
                if (isMatch && sat > 0.22f) headFlood++;
                if ((lum > 155f && sat < 0.26f) || (p.B > p.R + 20 && p.B > 125))
                    faceHot++;
            }
            else if (d2 is > 0.72f and < 1.85f)
            {
                if (sat < 0.12f) continue;
                ringN++;
                if (isMatch) ringMatch++;
                if (isClash) ringClash++;
            }
        }

        double ring = ringN == 0 ? 0 : (ringMatch - ringClash * 1.3) / ringN;
        double sil = headN == 0 ? 0 : (headGrey - headFlood * 1.6) / headN;
        double hotPen = headN == 0 ? 0 : faceHot / (double)headN;
        return ring * 0.55 + sil * 0.55 - hotPen * 0.35;
    }

    private static bool IsColorMatch(Color p, int colorCode) => colorCode switch
    {
        1 => p.R > p.G + 15 && p.R > p.B + 15,
        2 => p.R > p.B + 25 && p.G > p.B + 10 && p.R >= p.G - 10,
        3 => p.R > 140 && p.G > 130 && p.B < Math.Min(p.R, p.G) - 30,
        4 => p.G > p.R + 6 && p.G > p.B - 15,
        5 => p.B > p.R + 10 && (p.B > p.G - 20 || p.G > p.R + 5),
        6 => p.B > p.R - 5 && p.B > p.G + 5 && p.R < 160,
        7 => (p.R > p.G + 15 && p.B > p.G + 10) || (p.B > p.G + 20 && p.R > p.G),
        _ => false
    };

    private static bool IsColorClash(Color p, int colorCode) => colorCode switch
    {
        3 => (p.R > p.G + 25 && p.B > p.G + 15) || (p.G > p.R + 30 && p.B > p.R + 10), // Yellow vs magenta/cyan
        4 => (p.R > p.G + 20 && p.B > p.G + 15) ||
             (p.R > p.B + 40 && p.R > p.G + 25 && p.G < 160),
        5 => p.R > p.B + 30 && p.R > p.G + 20,
        1 => p.G > p.R + 25 && p.B > p.R + 10,
        _ => false
    };

    private static void ApplyADataIntensity(Bitmap bmp, byte[] aData)
    {
        if (aData is not { Length: >= 50 }) return;
        double energy = AuraComColorFromAData.Mean(aData);
        float gain = (float)Math.Clamp(0.92 + energy / 280.0, 0.88, 1.08);
        if (Math.Abs(gain - 1f) < 0.03f) return;

        var rect = new Rectangle(0, 0, Width, Height);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
        try
        {
            int stride = Math.Abs(data.Stride);
            var buf = new byte[stride * Height];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            for (int y = 0; y < Height; y++)
            {
                int o = y * stride;
                for (int x = 0; x < Width; x++)
                {
                    int i = o + x * 3;
                    if (buf[i] + buf[i + 1] + buf[i + 2] < 12) continue;
                    buf[i] = (byte)Math.Clamp(buf[i] * gain, 0, 255);
                    buf[i + 1] = (byte)Math.Clamp(buf[i + 1] * gain, 0, 255);
                    buf[i + 2] = (byte)Math.Clamp(buf[i + 2] * gain, 0, 255);
                }
            }
            System.Runtime.InteropServices.Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    private static void EnsureLoaded()
    {
        lock (Lock)
        {
            if (_loaded) return;
            _loaded = true;

            var colorOfFile = LoadSessionDisplayColors();

            for (int code = 1; code <= 7; code++)
            {
                var name = AuraComColorFromAData.ColorName(code);
                var list = new List<BankSample>();
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var root in EnumerateAuraComDataRoots())
                {
                    if (!Directory.Exists(root)) continue;
                    foreach (var path in Directory.EnumerateFiles(root))
                    {
                        var fn = Path.GetFileName(path);
                        if (fn.EndsWith(".adata", StringComparison.OrdinalIgnoreCase)) continue;
                        if (fn.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) continue;
                        if (!fn.StartsWith("J", StringComparison.OrdinalIgnoreCase)) continue;
                        if (fn.Contains('.')) continue;

                        if (!colorOfFile.TryGetValue(fn, out var label)) continue;
                        if (!label.Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
                        // AURIC 자체 저장분·오염된 재렌더는 뱅크 제외
                        if (fn.StartsWith("J000106_", StringComparison.OrdinalIgnoreCase)) continue;
                        if (!seen.Add(path)) continue;

                        var bmp = TryLoad(path);
                        if (bmp == null) continue;
                        double hue = ScoreHueMatch(bmp, code);
                        // 머리 실루엣이 무너진·색이 어긋난 샘플 제외
                        if (hue < 0.12) continue;

                        list.Add(new BankSample
                        {
                            Image = bmp,
                            Path = path,
                            AData = TryLoadAData(path),
                            IsPrimary = false,
                            HueScore = hue
                        });
                    }
                }

                if (list.Count > 0)
                {
                    var best = list.OrderByDescending(s => s.HueScore).First();
                    best.IsPrimary = true;
                }

                if (list.Count == 0)
                {
                    foreach (var path in EnumerateAssetBankFiles(name))
                    {
                        if (!seen.Add(path)) continue;
                        var bmp = TryLoad(path);
                        if (bmp == null) continue;
                        var file = Path.GetFileName(path);
                        double hue = ScoreHueMatch(bmp, code);
                        if (hue < 0.12) continue;
                        list.Add(new BankSample
                        {
                            Image = bmp,
                            Path = path,
                            AData = TryLoadAData(path),
                            IsPrimary = file.StartsWith("_primary", StringComparison.OrdinalIgnoreCase),
                            HueScore = hue
                        });
                    }
                    if (list.Count > 0 && !list.Any(s => s.IsPrimary))
                        list.OrderByDescending(s => s.HueScore).First().IsPrimary = true;
                }

                BankByColor[code] = list;
            }
        }
    }

    private static Dictionary<string, string> LoadSessionDisplayColors()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var root in EnumerateAuraComDataRoots())
        {
            var path = Path.Combine(root, "SessionDisplay.txt");
            if (!File.Exists(path)) continue;
            try
            {
                foreach (var line in File.ReadAllLines(path))
                {
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#')) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    var fn = line[..eq].Trim();
                    var rest = line[(eq + 1)..];
                    var parts = rest.Split('|');
                    var color = parts[^1].Trim();
                    if (fn.Length > 0 && color.Length > 0)
                        map[fn] = color;
                }
            }
            catch { /* ignore */ }
        }
        return map;
    }

    private static IEnumerable<string> EnumerateAuraComDataRoots()
    {
        yield return @"C:\AuraCom\Data";
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        yield return Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "Data"));
        yield return @"d:\Delopment\AuraCom 4.0 (1)\Data";
    }

    private static IEnumerable<string> EnumerateAssetBankFiles(string colorName)
    {
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var roots = new[]
        {
            Path.Combine(baseDir, "Assets", "aura_bank", colorName),
            Path.Combine(baseDir, "Assets", "colors"),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "Assets", "aura_bank", colorName)),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "Assets", "colors")),
            $@"d:\Delopment\AuraCom 4.0 (1)\AuraComNext\Assets\aura_bank\{colorName}",
            @"d:\Delopment\AuraCom 4.0 (1)\AuraComNext\Assets\colors",
        };

        foreach (var root in roots)
        {
            if (!Directory.Exists(root)) continue;
            if (root.EndsWith("colors", StringComparison.OrdinalIgnoreCase))
            {
                var one = Path.Combine(root, colorName + ".jpg");
                if (File.Exists(one)) yield return one;
                continue;
            }

            foreach (var f in Directory.EnumerateFiles(root))
            {
                var n = Path.GetFileName(f);
                if (n.EndsWith(".adata", StringComparison.OrdinalIgnoreCase)) continue;
                if (n.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) continue;
                if (n.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                    n.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                    n.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                    !n.Contains('.'))
                    yield return f;
            }
        }
    }

    private static byte[]? TryLoadAData(string imagePath)
    {
        try
        {
            var side = imagePath + ".adata";
            if (!File.Exists(side))
            {
                var name = Path.GetFileName(imagePath);
                if (name.StartsWith("_primary_", StringComparison.OrdinalIgnoreCase))
                    name = name["_primary_".Length..];
                var alt = Path.Combine(@"C:\AuraCom\Data", name + ".adata");
                if (File.Exists(alt)) side = alt;
                else return null;
            }
            var bytes = File.ReadAllBytes(side);
            if (bytes.Length >= 100 && bytes[0] is >= (byte)'0' and <= (byte)'f' or >= (byte)'A' and <= (byte)'F')
            {
                var hex = System.Text.Encoding.ASCII.GetString(bytes).Trim();
                if (hex.Length >= 100)
                {
                    var a = new byte[50];
                    for (int i = 0; i < 50; i++)
                        a[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
                    return a;
                }
            }
            return bytes.Length >= 50 ? bytes.AsSpan(0, 50).ToArray() : bytes;
        }
        catch { return null; }
    }

    private static Bitmap? TryLoad(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var img = Image.FromStream(fs);
            var bmp = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.Black);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(img, 0, 0, Width, Height);
            return bmp;
        }
        catch { return null; }
    }

    private static Bitmap CloneBitmap(Bitmap src)
    {
        var dst = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(dst);
        g.DrawImageUnscaled(src, 0, 0);
        return dst;
    }

    private static void SaveJpegBitmap(Bitmap bmp, string path, long quality)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        ImageCodecInfo? jpeg = null;
        foreach (var c in ImageCodecInfo.GetImageEncoders())
        {
            if (c.FormatID == ImageFormat.Jpeg.Guid) { jpeg = c; break; }
        }
        if (jpeg == null) { bmp.Save(path, ImageFormat.Jpeg); return; }
        using var ep = new EncoderParameters(1);
        ep.Param[0] = new EncoderParameter(Encoder.Quality, quality);
        bmp.Save(path, jpeg, ep);
    }
}
