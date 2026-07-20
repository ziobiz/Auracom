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
        // 오라컴 INI CaptureDrvIndex=-1 → 카메라 사용 안 함 (얼굴 카메라는 추후)
        if (idx < 0)
        {
            error = "카메라 미사용 (CaptureDrvIndex=-1)";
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
    /// 오라컴 InitPic 모드: C:\AuraCom\Data 실측 JPEG 뱅크에서 COLOR+ADATA에 맞는 아우라 이미지 생성.
    /// (회색 상반신 실루엣 + 센서 색 아우라 링 — 오라컴 Data와 동일 구조)
    /// </summary>
    public static Bitmap RenderAuraFromSensor(int colorCode, byte[] aData)
        => AuraComAuraRenderer.Render(colorCode, aData);

    /// <summary>센서 측정 결과를 오라컴 Data JPEG로 저장 (ijl15).</summary>
    public static bool SaveAuraSession(string path, int colorCode, byte[] aData, out string? error)
    {
        using var bmp = RenderAuraFromSensor(colorCode, aData);
        return AuraComIjlJpeg.Save(path, bmp, out error);
    }
}
