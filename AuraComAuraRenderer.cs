using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace AuraComNext;

/// <summary>
/// ?ㅻ씪而?InitPic ?꾩슦???대?吏 ?앹꽦.
/// <c>C:\AuraCom\Data</c> ?ㅼ륫 JPEG 諭낇겕?먯꽌 ?쇱꽌 COLOR+ADATA??留욌뒗
/// ?뚯깋 ?곷컲???ㅻ（??+ ?꾩슦??留??대?吏瑜??좏깮쨌??ν빀?덈떎.
/// </summary>
public static class AuraComAuraRenderer
{
    public const int Width = 320;
    public const int Height = 240;

    private static readonly object Lock = new();
    private static readonly Dictionary<int, List<BankSample>> BankByColor = new();
    private static bool _loaded;

    /// <summary>諭낇겕 ?ㅼ떆 濡쒕뱶 (COLOR/?대?吏 濡쒖쭅 蹂寃???.</summary>
    public static void ResetBank()
    {
        lock (Lock)
        {
            foreach (var kv in BankByColor)
            {
                foreach (var s in kv.Value)
                {
                    try { s.Image.Dispose(); } catch { }
                }
            }
            BankByColor.Clear();
            _loaded = false;
        }
    }

    private sealed class BankSample
    {
        public required Bitmap Image;
        public required string Path;
        public byte[]? AData;
        public bool IsPrimary;
        public double HueScore;
    }

    public static void SaveJpeg(string path, int colorCode, byte[] aData, long jpegQuality = 75L)
    {
        using var bmp = Render(colorCode, aData);
        AuraComIjlJpeg.Save(path, bmp, out _);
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
            src = LoadEmergencyAsset(code);
        if (src == null)
        {
            // 최후: 어떤 색 뱅크든 첫 유효 이미지 (완전 검정 방지)
            for (int c = 1; c <= 7 && src == null; c++)
                src = LoadEmergencyAsset(c);
        }
        if (src == null)
        {
            var blank = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
            using var g = Graphics.FromImage(blank);
            g.Clear(Color.Black);
            return blank;
        }

        var dst = CloneBitmap(src);
        SoftFixFaceHotspot(dst); // 얼굴 핫스팟만 (아우라 색은 건드리지 않음)
        ApplyADataIntensity(dst, aData);
        return dst;
    }

    /// <summary>
    /// 인증측정용: 일반 오라와 동일하되, 하얀 실루엣을 슬레이트 블루 톤으로 바꾼다.
    /// 얼굴 사진 합성은 하지 않는다.
    /// </summary>
    public static Bitmap RenderCertified(int colorCode, byte[] aData)
    {
        var bmp = Render(colorCode, aData);
        TintCertifiedSilhouette(bmp);
        return bmp;
    }

    /// <summary>
    /// 저채도 상반신 실루엣만 슬레이트 톤으로 재채색. 오라(고채도) 픽셀은 유지.
    /// </summary>
    public static void TintCertifiedSilhouette(Bitmap bmp)
    {
        // 슬레이트 블루 — 일반 측정 회색/흰색 실루엣과 구분
        const float tr = 118f, tg = 138f, tb = 168f;

        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
        try
        {
            int stride = Math.Abs(data.Stride);
            int h = bmp.Height;
            int w = bmp.Width;
            var buf = new byte[stride * h];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buf, 0, buf.Length);

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * stride + x * 3;
                float b = buf[i], g = buf[i + 1], r = buf[i + 2];
                float lum = 0.299f * r + 0.587f * g + 0.114f * b;
                float maxc = Math.Max(r, Math.Max(g, b));
                float minc = Math.Min(r, Math.Min(g, b));
                float sat = maxc <= 1e-3f ? 0f : (maxc - minc) / maxc;

                // 오라 색 유지
                if (sat >= 0.18f && lum >= 28f)
                    continue;
                // 밝은/중간 회색 실루엣만 톤 변경
                if (lum is < 50f or > 230f || sat >= 0.22f)
                    continue;

                // 밝기는 유지하고 색만 슬레이트로
                float keep = 0.35f;
                float tone = 0.65f;
                float scale = lum / 160f;
                float nr = tr * scale;
                float ng = tg * scale;
                float nb = tb * scale;
                buf[i] = (byte)Math.Clamp(b * keep + nb * tone, 0, 255);
                buf[i + 1] = (byte)Math.Clamp(g * keep + ng * tone, 0, 255);
                buf[i + 2] = (byte)Math.Clamp(r * keep + nr * tone, 0, 255);
            }

            System.Runtime.InteropServices.Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    /// <summary>hue 필터 없이 Assets 폴더에서 즉시 로드 (뱅크 비었을 때).</summary>
    private static Bitmap? LoadEmergencyAsset(int colorCode)
    {
        var name = AuraComColorFromAData.ColorName(colorCode);
        foreach (var path in EnumerateAssetBankFiles(name))
        {
            var bmp = TryLoad(path);
            if (bmp == null) continue;
            if (IsNearlyBlankBitmap(bmp))
            {
                bmp.Dispose();
                continue;
            }
            return bmp;
        }
        return null;
    }

    private static bool IsNearlyBlankBitmap(Bitmap bmp)
    {
        long sum = 0;
        int n = 0;
        for (int y = 0; y < bmp.Height; y += 8)
        for (int x = 0; x < bmp.Width; x += 8)
        {
            var c = bmp.GetPixel(x, y);
            sum += (long)(0.299 * c.R + 0.587 * c.G + 0.114 * c.B);
            n++;
        }
        return n == 0 || (sum / (double)n) <= 8.0;
    }

    /// <summary>
    /// ?ㅻ씪而?COM/?뚯뒪???쇱씠釉뚮윭由??몄뀡(J000108~J000118)?대㈃ true.
    /// AURIC????ν븳 TESTCOM01(J000106) ?깆? false ???щ젋?붋룻몴??援먯젙 ?덉슜.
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

    /// <summary>?고?????λ텇??諭낇겕???ｌ? ?딆쓬 ??AURIC ?щ젋?붽? 諭낇겕瑜??ㅼ뿼?쒗궎??臾몄젣 諛⑹?.</summary>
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

            // COLOR ?쇰꺼怨??쎌???留욎븘????(Orange?몃뜲 Blue JPEG 怨좊Ⅴ??臾몄젣 諛⑹?)
            // 媛숈? DB COLOR?쇰룄 InitPic JPEG ?ㅼ씠 ?욎뿬 ?덉쑝誘濡?hue ?곸쐞留??꾨낫
            double maxHue = list.Max(s => s.HueScore);
            double hueFloor = Math.Max(0.18, maxHue * 0.40);
            var pure = list.Where(s => s.HueScore >= hueFloor).ToList();
            if (pure.Count == 0)
                pure = list.OrderByDescending(s => s.HueScore)
                           .Take(Math.Max(1, (list.Count + 2) / 3))
                           .ToList();

            BankSample? best = null;
            double bestDist = double.MaxValue;
            if (aData is { Length: >= 50 })
            {
                foreach (var s in pure)
                {
                    if (s.AData is not { Length: >= 50 }) continue;
                    double d = AuraComColorFromAData.Distance(aData, s.AData);
                    // 嫄곕━ ?숈젏?대㈃ ?대떦 ???ㅼ씠 ??留욌뒗 履?                    d -= s.HueScore * 400.0;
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
    /// 誘멸컙쨌?대쭏???뚮갚/?쒖븞/?뚯깋 援щ찉???쇨뎬 ?ㅻ（???뚯깋?쇰줈 硫붿?.
    /// (?몃? ?ㅻ씪媛 ?쇨뎬??梨꾩슫 梨?誘멸컙留??뚯깋 援щ찉???꾪떚?⑺듃 ?쒓굅)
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

            // cheek/chin silhouette grey reference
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

            // ?대쭏쨌誘멸컙 (議곌툑 ?볤쾶)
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
    /// 諭낇겕 ?덉쭏: ?ㅻ씪 留곸쓽 ?대떦??+ 癒몃━ ?ㅻ（???뚯깋) ?좎?.
    /// 癒몃━媛 ?ㅻ씪?됱쑝濡?媛??李??섑뵆(?몃? ?쇨뎬+誘멸컙 援щ찉)? 媛뺥븯寃?媛먯젏.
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

        double ring = ringN == 0 ? -0.5 : (ringMatch - ringClash * 1.3) / ringN;
        // 留곸뿉 ?대떦 COLOR ?ㅼ씠 ?놁쑝硫??ㅻ（?ｋ쭔?쇰줈 ?듦낵?섏? 紐삵븯寃???        // (Blue JPEG媛 Orange 諭낇겕???욎씠???먯씤)
        if (ringN >= 6 && ringMatch == 0)
            ring = -1.0;

        double sil = headN == 0 ? 0 : (headGrey - headFlood * 1.6) / headN;
        double hotPen = headN == 0 ? 0 : faceHot / (double)headN;
        return ring * 0.65 + sil * 0.45 - hotPen * 0.35;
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

            // ?ㅻ씪而?湲곗?: AURADATA.COLOR (SessionDisplay ?대쫫 ?쇰꺼蹂대떎 ?곗꽑)
            var colorCodeOfFile = LoadAuraDataColorsFromDb();
            var colorNameOfFile = colorCodeOfFile.Count == 0
                ? LoadSessionDisplayColors()
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var adataOfFile = LoadAuraDataBytesFromDb();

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

                        bool match;
                        if (colorCodeOfFile.Count > 0)
                            match = colorCodeOfFile.TryGetValue(fn, out var cc) && cc == code;
                        else
                            match = colorNameOfFile.TryGetValue(fn, out var label) &&
                                    label.Equals(name, StringComparison.OrdinalIgnoreCase);
                        if (!match) continue;

                        // AURIC TESTCOM ?ㅼ뿼遺??쒖쇅
                        if (fn.StartsWith("J000106_", StringComparison.OrdinalIgnoreCase)) continue;
                        if (!seen.Add(path)) continue;

                        var bmp = TryLoad(path);
                        if (bmp == null) continue;
                        if (IsNearlyBlankBitmap(bmp))
                        {
                            bmp.Dispose();
                            continue;
                        }

                        byte[]? ad = null;
                        if (adataOfFile.TryGetValue(fn, out var dbAd))
                            ad = dbAd;
                        else
                            ad = TryLoadAData(path);

                        // hue 불일치(라벨과 색이 다른) JPEG는 뱅크에서 제외
                        double hue = ScoreHueMatch(bmp, code);
                        if (hue < 0.20)
                        {
                            bmp.Dispose();
                            continue;
                        }

                        list.Add(new BankSample
                        {
                            Image = bmp,
                            Path = path,
                            AData = ad,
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

                // Assets는 Data에 항목이 있어도 항상 병합 (웹캠 블랙·오염 Data 대비)
                {
                    foreach (var path in EnumerateAssetBankFiles(name))
                    {
                        if (!seen.Add(path)) continue;
                        var bmp = TryLoad(path);
                        if (bmp == null) continue;
                        if (IsNearlyBlankBitmap(bmp))
                        {
                            bmp.Dispose();
                            continue;
                        }
                        var file = Path.GetFileName(path);
                        double hue = ScoreHueMatch(bmp, code);
                        // Assets는 hue 문턱을 낮춤 — Indigo 등 약한 링도 허용
                        if (hue < 0.05) continue;
                        list.Add(new BankSample
                        {
                            Image = bmp,
                            Path = path,
                            AData = TryLoadAData(path),
                            IsPrimary = file.StartsWith("_primary", StringComparison.OrdinalIgnoreCase),
                            HueScore = Math.Max(hue, 0.15)
                        });
                    }
                    if (list.Count > 0 && !list.Any(s => s.IsPrimary))
                        list.OrderByDescending(s => s.HueScore).First().IsPrimary = true;
                }

                // 여전히 비면 hue 무시하고 Assets 강제 로드
                if (list.Count == 0)
                {
                    foreach (var path in EnumerateAssetBankFiles(name))
                    {
                        if (!seen.Add(path)) continue;
                        var bmp = TryLoad(path);
                        if (bmp == null) continue;
                        if (IsNearlyBlankBitmap(bmp))
                        {
                            bmp.Dispose();
                            continue;
                        }
                        list.Add(new BankSample
                        {
                            Image = bmp,
                            Path = path,
                            AData = TryLoadAData(path),
                            IsPrimary = true,
                            HueScore = 1.0
                        });
                        break;
                    }
                }

                BankByColor[code] = list;
            }
        }
    }

    /// <summary>?ㅻ씪而댁씠 ?ㅼ젣 ?곕뒗 DB (VirtualStore ?곗꽑)?먯꽌 FILENAME?묬OLOR.</summary>
    private static Dictionary<string, int> LoadAuraDataColorsFromDb()
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var db in EnumerateAuraComDbPaths())
        {
            try
            {
                if (!File.Exists(db)) continue;
                using var cn = new System.Data.OleDb.OleDbConnection(
                    "Provider=Microsoft.Jet.OLEDB.4.0;Data Source=" + db + ";");
                cn.Open();
                using var cmd = cn.CreateCommand();
                cmd.CommandText = "SELECT FILENAME, COLOR FROM AURADATA WHERE FILENAME IS NOT NULL";
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    var fn = Convert.ToString(r["FILENAME"])?.Trim();
                    if (string.IsNullOrEmpty(fn)) continue;
                    map[fn] = Convert.ToInt32(r["COLOR"]);
                }
            }
            catch { /* Jet ?녾굅???좉? */ }
        }
        return map;
    }

    private static Dictionary<string, byte[]> LoadAuraDataBytesFromDb()
    {
        var map = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var db in EnumerateAuraComDbPaths())
        {
            try
            {
                if (!File.Exists(db)) continue;
                using var cn = new System.Data.OleDb.OleDbConnection(
                    "Provider=Microsoft.Jet.OLEDB.4.0;Data Source=" + db + ";");
                cn.Open();
                using var cmd = cn.CreateCommand();
                cmd.CommandText = "SELECT FILENAME, ADATA FROM AURADATA WHERE FILENAME IS NOT NULL AND ADATA IS NOT NULL";
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    var fn = Convert.ToString(r["FILENAME"])?.Trim();
                    if (string.IsNullOrEmpty(fn)) continue;
                    var raw = r["ADATA"];
                    byte[]? bytes = null;
                    if (raw is byte[] b && b.Length >= 50)
                        bytes = b.AsSpan(0, 50).ToArray();
                    else
                        bytes = AuraComColorFromAData.ParseADataHex(Convert.ToString(raw));
                    if (bytes != null)
                        map[fn] = bytes;
                }
            }
            catch { }
        }
        return map;
    }

    private static IEnumerable<string> EnumerateAuraComDbPaths()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        yield return Path.Combine(local, "VirtualStore", "Program Files (x86)", "BR System", "AuraCom 4.0", "AuraComDB.mdb");
        yield return @"C:\AuraCom\AuraComDB.mdb";
        yield return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AuraComDB.mdb");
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
}

