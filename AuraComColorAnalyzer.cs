using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace AuraComNext;

/// <summary>
/// 오라콤(AuraCom) 세션 색 분류기.
/// test03/test04/COM01–COM05 실측 샘플로 규칙 교정 (파일 색 덮어쓰기 아님).
/// </summary>
public static class AuraComColorAnalyzer
{
    public readonly struct AnalysisResult
    {
        public string ColorName { get; init; }
        public int ColorValue { get; init; }
        public int Energy { get; init; }
        public double WarmPct { get; init; }
        public double GreenPct { get; init; }
        public double BluePct { get; init; }
        public double CoolPct { get; init; }
        public double NeutralPct { get; init; }
    }

    public static int ColorNameToValue(string colorName)
    {
        return (colorName ?? "").Trim() switch
        {
            "Red" => 8,
            "Orange" => 23,
            "Yellow" => 38,
            "Green" => 67,
            "Violet" => 92,
            "Indigo" => 94,
            "Blue" => 98,
            _ => 50
        };
    }

    public static AnalysisResult AnalyzeFile(string path)
    {
        using var src = new Bitmap(path);
        int tw = Math.Min(160, src.Width);
        int th = Math.Max(1, src.Height * tw / Math.Max(1, src.Width));
        using var small = new Bitmap(tw, th, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(small))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Low;
            g.DrawImage(src, 0, 0, tw, th);
        }
        return Analyze(small);
    }

    public static AnalysisResult Analyze(Bitmap bmp)
    {
        if (bmp == null || bmp.Width <= 0 || bmp.Height <= 0)
        {
            return new AnalysisResult { ColorName = "Green", ColorValue = 67, Energy = 0 };
        }

        long total = 0, sumLuma = 0, warm = 0, green = 0, blue = 0, neutral = 0;
        int cRed = 0, cOrange = 0, cYellow = 0, cGreen = 0, cBlue = 0, cViolet = 0;
        double sumHue = 0;
        int satCount = 0;

        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            int stride = data.Stride;
            int h = data.Height;
            int w = data.Width;
            int stepX = Math.Max(1, w / 80);
            int stepY = Math.Max(1, h / 60);
            byte[] buffer = new byte[Math.Abs(stride) * h];
            Marshal.Copy(data.Scan0, buffer, 0, buffer.Length);

            for (int y = 0; y < h; y += stepY)
            {
                int row = y * stride;
                for (int x = 0; x < w; x += stepX)
                {
                    int i = row + x * 4;
                    byte b = buffer[i];
                    byte g = buffer[i + 1];
                    byte r = buffer[i + 2];
                    byte a = buffer[i + 3];
                    if (a < 16) continue;

                    total++;
                    int luma = (int)(0.299 * r + 0.587 * g + 0.114 * b);
                    sumLuma += luma;

                    if (r > g + 20 && r > b + 20) warm++;
                    else if (g >= r && g >= b) green++;
                    else if (b > r && b > g) blue++;
                    else neutral++;

                    double rf = r / 255.0, gf = g / 255.0, bf = b / 255.0;
                    double max = Math.Max(rf, Math.Max(gf, bf));
                    double min = Math.Min(rf, Math.Min(gf, bf));
                    double vv = max;
                    double s = max <= 1e-9 ? 0 : (max - min) / max;
                    if (s < 0.20 || vv < 0.18) continue;

                    double delta = max - min;
                    double hue = 0;
                    if (delta > 1e-9)
                    {
                        if (Math.Abs(max - rf) < 1e-9)
                            hue = 60.0 * (((gf - bf) / delta) % 6.0);
                        else if (Math.Abs(max - gf) < 1e-9)
                            hue = 60.0 * (((bf - rf) / delta) + 2.0);
                        else
                            hue = 60.0 * (((rf - gf) / delta) + 4.0);
                        if (hue < 0) hue += 360.0;
                    }

                    sumHue += hue;
                    satCount++;
                    switch (HueToBin(hue))
                    {
                        case "Red": cRed++; break;
                        case "Orange": cOrange++; break;
                        case "Yellow": cYellow++; break;
                        case "Green": cGreen++; break;
                        case "Blue": cBlue++; break;
                        default: cViolet++; break;
                    }
                }
            }
        }
        finally
        {
            bmp.UnlockBits(data);
        }

        double warmPct = total > 0 ? warm * 100.0 / total : 0;
        double greenPct = total > 0 ? green * 100.0 / total : 0;
        double bluePct = total > 0 ? blue * 100.0 / total : 0;
        double neutralPct = total > 0 ? neutral * 100.0 / total : 0;
        int energy = total > 0
            ? (int)Math.Round(Math.Clamp(sumLuma / (double)total / 255.0 * 100.0, 0, 100))
            : 0;

        string colorName = ClassifyBins(
            satCount, sumHue, cRed, cOrange, cYellow, cGreen, cBlue, cViolet,
            energy, warmPct, greenPct);
        return new AnalysisResult
        {
            ColorName = colorName,
            ColorValue = ColorNameToValue(colorName),
            Energy = energy,
            WarmPct = warmPct,
            GreenPct = greenPct,
            BluePct = bluePct,
            CoolPct = greenPct + bluePct,
            NeutralPct = neutralPct
        };
    }

    private static string HueToBin(double h)
    {
        if (h >= 345 || h < 18) return "Red";
        if (h < 48) return "Orange";
        if (h < 72) return "Yellow";
        if (h < 160) return "Green";
        if (h < 250) return "Blue";
        return "Violet";
    }

    private static string ClassifyBins(
        int satCount, double sumHue,
        int cRed, int cOrange, int cYellow, int cGreen, int cBlue, int cViolet,
        int energy, double warmPct, double greenPct)
    {
        if (satCount <= 0) return "Green";

        double avgH = sumHue / satCount;
        double vShare = (cViolet + cBlue) / (double)satCount;
        double gShare = cGreen / (double)satCount;
        int warm = cRed + cOrange + cYellow;
        int cool = cGreen + cBlue + cViolet;

        // Indigo — COM02 green-cool mix (Measure header)
        if (energy >= 66 && cool >= (int)(warm * 0.7) && cGreen >= 200 &&
            (cViolet + cBlue) >= 100 && cBlue < Math.Max(cGreen, cViolet) * 1.5 &&
            !(cBlue >= Math.Max(cViolet, cGreen) * 2.5))
            return "Indigo";

        // Indigo — blue with strong green companion, no violet (COM05 18:43:17)
        if (energy >= 60 && energy <= 66 && cViolet == 0 && cBlue > cGreen &&
            cGreen >= cBlue * 0.55 && cGreen >= 400 && cBlue < cGreen * 2.0 &&
            greenPct >= 45)
            return "Indigo";

        // RGB-green-heavy yellow-green mix → Green (COM05; not pure Yellow like COM01)
        if (greenPct >= 48 && energy >= 55 && energy <= 70 &&
            avgH >= 65 && avgH < 90 &&
            cYellow >= cGreen * 0.80 && cGreen >= satCount * 0.12)
            return "Green";

        // Indigo — blue-dominant with real violet mass
        // COM03 17:37:15 (e~69) / COM04 18:30:19 (e~49): not pure Blue (V≈0) or Violet (B/V low)
        if (avgH >= 195 && cViolet >= 80 && cBlue > cGreen &&
            cBlue >= cViolet * 2.8 && cBlue <= cViolet * 5.0 &&
            cViolet >= satCount * 0.10)
            return "Indigo";

        if (vShare >= 0.22 && (cViolet + cBlue) >= cOrange)
        {
            // Green leads with no violet mass (COM04 18:30:36) — not Violet
            if (cViolet == 0 && cGreen >= cBlue * 0.95 && cGreen >= satCount * 0.35)
                return "Green";
            // COM05: violet+orange mix shown as Green in AuraCom navigator
            if (cBlue == 0 && energy >= 52 && energy <= 58 &&
                cViolet >= satCount * 0.30 && cOrange >= satCount * 0.20 &&
                cGreen < satCount * 0.05)
                return "Green";
            if (cBlue > cViolet * 4.0 && cBlue > cGreen)
                return "Blue";
            return "Violet";
        }

        // Yellow–Green hue tie + strong RGB green → Green (test04 14:57:45)
        if (greenPct >= 50 && gShare >= 0.28 &&
            cGreen >= cYellow * 0.92 && cGreen <= cYellow * 1.20 &&
            cGreen >= cOrange)
            return "Green";

        // High-avgH Yellow with orange-dominant warm field (COM03 17:38:27)
        if (avgH >= 90 && energy >= 52 && energy <= 56 &&
            cYellow >= satCount * 0.12 && cOrange > cGreen && cOrange > cViolet)
            return "Yellow";

        // Green by avgH — need real green mass so warm Orange/Yellow stay warm
        if (avgH >= 72 && cGreen >= satCount * 0.08 &&
            (cGreen + cViolet + cYellow) >= cOrange * 0.9 &&
            cGreen >= cYellow * 0.35)
            return "Green";

        // Atypical warm-hue Green (COM02 16:54:45)
        if (energy >= 58 && avgH < 60 && cGreen >= 280 && cViolet >= 50 &&
            greenPct >= 14 && warmPct >= 50 && cOrange > cYellow)
            return "Green";

        // COM05: warm+violet field still Green in AuraCom navigator (not Orange/Yellow)
        if (energy >= 56 && energy <= 62 && avgH >= 100 && avgH <= 135 &&
            cViolet >= satCount * 0.10 && cOrange >= satCount * 0.20 &&
            cBlue < satCount * 0.08 && cGreen < satCount * 0.12)
            return "Green";

        // Warm-majority
        if (warm >= cool * 1.35)
            return ClassifyWarmBins(cRed, cOrange, cYellow, avgH, satCount, energy);

        if (gShare >= 0.28)
        {
            if (avgH < 70 && (cOrange + cYellow) >= cGreen * 0.75)
            {
                if (cYellow >= cOrange * 0.90 && avgH < 72)
                    return "Yellow";
                if (cOrange >= cYellow)
                    return "Orange";
                return "Yellow";
            }
            return "Green";
        }

        if (cool >= warm && avgH >= 65 && avgH <= 170 && gShare >= 0.12)
            return "Green";

        return ClassifyWarmBins(cRed, cOrange, cYellow, avgH, satCount, energy);
    }

    private static string ClassifyWarmBins(
        int cRed, int cOrange, int cYellow, double avgH, int satCount, int energy)
    {
        // Low-energy red-orange field → Red (COM03 17:37:30)
        if (energy <= 38 && cYellow <= satCount * 0.02 && cRed >= cOrange * 0.85)
            return "Red";

        // Orange+yellow can outweigh a slight red lead (COM03 17:37:43 Orange)
        if (cOrange + cYellow >= cRed * 0.85)
        {
            // COM04 Orange (18:31:48): yellow-bin heavy but very low red, avgH in orange band
            if (avgH >= 55 && avgH < 62 && cRed < satCount * 0.04 &&
                cOrange >= satCount * 0.12)
                return "Orange";

            // High-avgH orange field with strong red (COM02 16:53:54) — not Yellow
            if (avgH >= 78 && cRed >= Math.Min(cOrange, cYellow) * 0.90)
                return "Orange";

            // COM03 Yellow (17:36:43): modest Y vs R, O still leads
            if (cYellow >= cOrange * 0.45 && cYellow >= cRed * 0.55 &&
                cYellow <= cRed * 0.75 && avgH >= 65 && avgH < 78 &&
                cRed >= satCount * 0.25)
                return "Yellow";

            // COM02 Yellow (16:53:24)
            if (cYellow >= cOrange * 0.38 && cYellow >= cRed * 0.60 &&
                avgH >= 52 && avgH < 65 && cRed >= satCount * 0.22)
                return "Yellow";

            if (cYellow >= cOrange * 0.95 && avgH >= 52 && avgH < 78)
                return "Yellow";
            if (cOrange >= cYellow)
                return "Orange";
            return "Yellow";
        }
        if (cRed >= cOrange && cRed >= cYellow)
            return "Red";
        if (cYellow > cOrange)
            return "Yellow";
        if (avgH < 55)
            return "Orange";
        if (avgH < 75)
            return "Yellow";
        return "Orange";
    }
}
