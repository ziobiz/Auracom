using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace AuraComNext;

/// <summary>
/// 인증(확장)모드: 카메라/첨부 얼굴을 실루엣 구멍에만 넣고, 그 위에 오라 링을 유지.
/// 얼굴·오라 비트맵은 호출측에서 각각 저장한다.
/// </summary>
public static class AuraComFaceAuraComposite
{
    public const int Width = AuraComAuraRenderer.Width;
    public const int Height = AuraComAuraRenderer.Height;

    /// <summary>실루엣 머리·얼굴 타원 (오라 뱅크 가이드와 동일).</summary>
    public const float FaceCx = 160f;
    public const float FaceCy = 102f;
    public const float FaceRx = 38f;
    public const float FaceRy = 48f;

    /// <summary>
    /// 근접 촬영·첨부 사진을 실루엣 타원에 Cover(중앙 크롭)로 맞춘 320×240 레이어.
    /// 타원 밖은 검정. 전체 프레임을 캔버스에 늘리지 않는다.
    /// </summary>
    public static Bitmap FitFaceIntoSilhouetteHole(Bitmap source)
    {
        ArgumentNullException.ThrowIfNull(source);

        float holeX = FaceCx - FaceRx;
        float holeY = FaceCy - FaceRy;
        float holeW = FaceRx * 2f;
        float holeH = FaceRy * 2f;
        float holeAspect = holeW / holeH;

        var srcCrop = CenterCropForAspect(source.Width, source.Height, holeAspect);

        var dst = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(dst))
        {
            g.Clear(Color.Black);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using var path = new GraphicsPath();
            path.AddEllipse(holeX, holeY, holeW, holeH);
            g.SetClip(path);
            g.DrawImage(
                source,
                new RectangleF(holeX, holeY, holeW, holeH),
                srcCrop,
                GraphicsUnit.Pixel);
            g.ResetClip();
        }

        return dst;
    }

    /// <summary>
    /// 오라 뱅크 이미지의 회색 실루엣(저채도) 영역을 마스크로 쓰고,
    /// 그 안에만 얼굴을 채운 합성본을 만든다. 오라(고채도) 픽셀은 유지.
    /// </summary>
    public static Bitmap Composite(Bitmap faceCapture, Bitmap auraLayer)
    {
        using var face = FitFaceIntoSilhouetteHole(faceCapture);
        var aura = NormalizeSize(auraLayer);
        var dst = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);

        var faceData = face.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        var auraData = aura.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        var dstData = dst.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
        try
        {
            int stride = Math.Abs(auraData.Stride);
            var faceBuf = new byte[stride * Height];
            var auraBuf = new byte[stride * Height];
            var dstBuf = new byte[stride * Height];
            System.Runtime.InteropServices.Marshal.Copy(faceData.Scan0, faceBuf, 0, faceBuf.Length);
            System.Runtime.InteropServices.Marshal.Copy(auraData.Scan0, auraBuf, 0, auraBuf.Length);

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int i = y * stride + x * 3;
                    byte ab = auraBuf[i], ag = auraBuf[i + 1], ar = auraBuf[i + 2];
                    float lum = 0.299f * ar + 0.587f * ag + 0.114f * ab;
                    float maxc = Math.Max(ar, Math.Max(ag, ab));
                    float minc = Math.Min(ar, Math.Min(ag, ab));
                    float sat = maxc <= 1e-3f ? 0f : (maxc - minc) / maxc;

                    bool isAuraColor = sat >= 0.18f && lum >= 28f;
                    bool isSilhouette = !isAuraColor && lum is >= 45f and <= 210f && sat < 0.22f;

                    float ndx = (x - FaceCx) / FaceRx, ndy = (y - FaceCy) / FaceRy;
                    float d2 = ndx * ndx + ndy * ndy;
                    bool inFaceHole = d2 <= 1.05f && isSilhouette;

                    if (inFaceHole)
                    {
                        float edge = Math.Clamp((1.05f - d2) / 0.25f, 0f, 1f);
                        byte fb = faceBuf[i], fg = faceBuf[i + 1], fr = faceBuf[i + 2];
                        dstBuf[i] = (byte)(fb * edge + ab * (1 - edge));
                        dstBuf[i + 1] = (byte)(fg * edge + ag * (1 - edge));
                        dstBuf[i + 2] = (byte)(fr * edge + ar * (1 - edge));
                    }
                    else
                    {
                        dstBuf[i] = ab;
                        dstBuf[i + 1] = ag;
                        dstBuf[i + 2] = ar;
                    }
                }
            }

            System.Runtime.InteropServices.Marshal.Copy(dstBuf, 0, dstData.Scan0, dstBuf.Length);
        }
        finally
        {
            face.UnlockBits(faceData);
            aura.UnlockBits(auraData);
            dst.UnlockBits(dstData);
            if (!ReferenceEquals(aura, auraLayer)) aura.Dispose();
        }

        return dst;
    }

    /// <summary>실루엣 구멍에 맞춘 얼굴만 남긴 마스크 이미지 (관상 등 추후용).</summary>
    public static Bitmap ExtractFacePlate(Bitmap faceCapture, Bitmap auraGuide)
    {
        _ = auraGuide; // 마스크는 타원 Fit으로 충분
        return FitFaceIntoSilhouetteHole(faceCapture);
    }

    /// <summary>
    /// 소스에서 타원 비율에 맞는 중앙(약간 상단) 크롭 영역.
    /// 넓은 웹캠 프레임에서도 중앙 인물이 타원을 채우도록 확대한다.
    /// </summary>
    private static RectangleF CenterCropForAspect(int srcW, int srcH, float targetAspect)
    {
        float srcAspect = (float)srcW / Math.Max(1, srcH);
        if (srcAspect > targetAspect)
        {
            float cw = srcH * targetAspect;
            float cx0 = (srcW - cw) / 2f;
            return new RectangleF(cx0, 0, cw, srcH);
        }

        float ch = srcW / targetAspect;
        // 얼굴이 프레임 상단에 있는 경우가 많아 약간 위로
        float cy0 = Math.Max(0f, (srcH - ch) / 2f - ch * 0.08f);
        if (cy0 + ch > srcH)
            cy0 = Math.Max(0f, srcH - ch);
        return new RectangleF(0, cy0, srcW, ch);
    }

    private static Bitmap NormalizeSize(Bitmap src)
    {
        if (src.Width == Width && src.Height == Height &&
            src.PixelFormat == PixelFormat.Format24bppRgb)
            return src;

        var bmp = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Black);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(src, 0, 0, Width, Height);
        return bmp;
    }
}
