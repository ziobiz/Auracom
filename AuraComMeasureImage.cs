namespace AuraComNext;

/// <summary>
/// 오라컴 측정 이미지 파이프라인:
/// <list type="bullet">
/// <item>카메라 있음(CaptureDrvIndex≥0): VfW 캡처 → ijl15 저장</item>
/// <item>카메라 없음(InitPic=1): 센서 COLOR+ADATA로 오라컴 실측 JPEG 뱅크에서 선택 → ijl15 저장</item>
/// </list>
/// </summary>
public static class AuraComMeasureImage
{
    /// <summary>
    /// 측정 직후 홀리스틱 프레임 캡처.
    /// 오라컴 capturewnd와 같이 CaptureDrvIndex 드라이버에서 320×240을 가져옵니다.
    /// </summary>
    public static bool TryCapture(out Bitmap? frame, out string? error)
    {
        frame = null;
        error = null;
        var drivers = AuraComVideoCapture.ListDrivers();
        if (drivers.Count == 0)
        {
            error = "비디오 캡처 장치를 찾을 수 없습니다.\n오라컴과 동일한 카메라/캡처 드라이버가 필요합니다.";
            return false;
        }

        short idx = AuraComVideoCapture.LoadDriverIndex();
            if (idx < 0)
            {
                error = "카메라 미사용 (CaptureDrvIndex=-1). 설정→통신에서 카메라를 선택하세요.";
                return false;
            }
            if (idx >= drivers.Count)
                idx = 0;

        try
        {
            // STA + UI 메시지 펌프가 필요해 UI 스레드에서 호출해야 함
            frame = AuraComVideoCapture.GrabFrame(idx);
        }
        catch (Exception ex)
        {
            error = "캡처 실패: " + ex.Message;
            return false;
        }

        if (frame == null)
        {
            error =
                "비디오 캡처에 실패했습니다.\n" +
                $"드라이버[{idx}]: {drivers[idx].Name}\n" +
                "오라컴 설정의 CaptureDrvIndex와 같은 장치를 선택하세요.";
            return false;
        }

        return true;
    }

    public static bool SaveCapturedFrame(string path, Bitmap frame, out string? error)
        => AuraComIjlJpeg.Save(path, frame, out error);

    /// <summary>
    /// 거의 검정(웹캠 셔터/미연결 등)인지 — 평균 휘도 기준.
    /// </summary>
    public static bool IsNearlyBlank(Bitmap bmp, double maxAvgLuminance = 8.0)
    {
        if (bmp == null || bmp.Width <= 0 || bmp.Height <= 0) return true;
        long sum = 0;
        int n = 0;
        int stepX = Math.Max(1, bmp.Width / 40);
        int stepY = Math.Max(1, bmp.Height / 30);
        for (int y = 0; y < bmp.Height; y += stepY)
        for (int x = 0; x < bmp.Width; x += stepX)
        {
            var c = bmp.GetPixel(x, y);
            sum += (long)(0.299 * c.R + 0.587 * c.G + 0.114 * c.B);
            n++;
        }
        if (n == 0) return true;
        return (sum / (double)n) <= maxAvgLuminance;
    }

    /// <summary>
    /// 오라컴 InitPic 모드: C:\AuraCom\Data 실측 JPEG 뱅크에서 COLOR+ADATA에 맞는 아우라 이미지 생성.
    /// (회색 상반신 실루엣 + 센서 색 아우라 링 — 오라컴 Data와 동일 구조)
    /// </summary>
    public static Bitmap RenderAuraFromSensor(int colorCode, byte[] aData)
        => AuraComAuraRenderer.Render(colorCode, aData);

    /// <summary>
    /// 인증측정: 얼굴 사진(관상용)과 오라를 <b>합성하지 않고</b> 따로 둔다.
    /// 표시용 오라는 실루엣만 슬레이트 톤으로 바꾼다.
    /// </summary>
    public static bool TryBuildCertifiedComposite(
        int colorCode,
        byte[] aData,
        out Bitmap? composite,
        out Bitmap? facePlate,
        out Bitmap? auraOnly,
        out string? error,
        Bitmap? preCapturedFace = null)
    {
        composite = null;
        facePlate = null;
        auraOnly = null;
        error = null;

        Bitmap? faceOwned = null;
        Bitmap face;
        if (preCapturedFace != null)
        {
            face = preCapturedFace;
        }
        else
        {
            if (!TryCapture(out var grabbed, out var capErr) || grabbed == null)
            {
                error = capErr ?? "카메라 캡처 실패";
                return false;
            }
            faceOwned = grabbed;
            face = grabbed;
        }

        if (IsNearlyBlank(face))
        {
            faceOwned?.Dispose();
            error = "얼굴 사진이 비어 있습니다. 사진을 다시 선택·촬영하세요.";
            return false;
        }

        try
        {
            // 합성 없음 — 인증 오라(실루엣 톤) + 원본 얼굴 사진 분리
            auraOnly = AuraComAuraRenderer.RenderCertified(colorCode, aData);
            composite = (Bitmap)auraOnly.Clone();
            facePlate = CloneFacePhoto(face);
            return true;
        }
        catch (Exception ex)
        {
            facePlate?.Dispose();
            auraOnly?.Dispose();
            composite?.Dispose();
            facePlate = null;
            auraOnly = null;
            composite = null;
            error = ex.Message;
            return false;
        }
        finally
        {
            faceOwned?.Dispose();
        }
    }

    /// <summary>관상·저장용 — 원본 비율 유지, 과도하게 큰 사진만 축소.</summary>
    private static Bitmap CloneFacePhoto(Bitmap src)
    {
        const int maxEdge = 960;
        int w = src.Width;
        int h = src.Height;
        if (w <= 0 || h <= 0)
            return new Bitmap(1, 1, System.Drawing.Imaging.PixelFormat.Format24bppRgb);

        if (Math.Max(w, h) > maxEdge)
        {
            double scale = maxEdge / (double)Math.Max(w, h);
            w = Math.Max(1, (int)Math.Round(w * scale));
            h = Math.Max(1, (int)Math.Round(h * scale));
        }

        var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Black);
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.DrawImage(src, 0, 0, w, h);
        return bmp;
    }

    /// <summary>센서 측정 결과를 오라컴 Data JPEG로 저장 (ijl15).</summary>
    public static bool SaveAuraSession(string path, int colorCode, byte[] aData, out string? error)
    {
        using var bmp = RenderAuraFromSensor(colorCode, aData);
        return AuraComIjlJpeg.Save(path, bmp, out error);
    }
}
