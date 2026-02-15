using System.IO;

namespace AuraComNext;

/// <summary>
/// 홈(첫) 화면 이미지: 프로그램 내 저장 폴더(HomeScreenImages)에 4장 슬롯으로 저장하고 선택합니다.
/// </summary>
public static class FirstScreenImageConfig
{
    private const int SlotCount = 4;

    /// <summary>HomeScreenImages 경로. exe와 같은 폴더에 두어 쓰기 권한 문제를 피합니다.</summary>
    public static string GetHomeScreenFolder()
    {
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var folder = Path.Combine(baseDir, "HomeScreenImages");
        try
        {
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);
        }
        catch { }
        return folder;
    }

    /// <summary>선택한 슬롯 번호를 저장하는 파일 경로. 이미지 폴더와 같은 위치에 두어 개발/실행 경로와 무관하게 유지.</summary>
    private static string GetConfigPath()
    {
        return Path.Combine(GetHomeScreenFolder(), "firstScreenSlot.txt");
    }

    /// <summary>슬롯(1~4)에 해당하는 저장 파일 경로. jpg 또는 png 중 존재하는 파일 반환.</summary>
    public static string GetSlotPath(int slot)
    {
        slot = Math.Clamp(slot, 1, SlotCount);
        var folder = GetHomeScreenFolder();
        var jpg = Path.Combine(folder, $"Picture{slot}.jpg");
        var png = Path.Combine(folder, $"Picture{slot}.png");
        if (File.Exists(jpg)) return jpg;
        if (File.Exists(png)) return png;
        return jpg;
    }

    /// <summary>기본 4장 슬롯을 채웁니다. 없으면 Image/initial.jpg를 복사합니다.</summary>
    public static void EnsureFolderAndDefaultSlots()
    {
        var folder = GetHomeScreenFolder();
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var defaultImage = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "Image", "initial.jpg"));
        for (int i = 1; i <= SlotCount; i++)
        {
            var slotPath = Path.Combine(folder, $"Picture{i}.jpg");
            if (!File.Exists(slotPath) && File.Exists(defaultImage))
            {
                try { File.Copy(defaultImage, slotPath); } catch { }
            }
        }
    }

    /// <summary>현재 첫 화면으로 사용 중인 슬롯(1~4). 없으면 1.</summary>
    public static int GetCurrentSlot()
    {
        try
        {
            var path = GetConfigPath();
            if (!File.Exists(path)) return 1;
            var s = File.ReadAllText(path).Trim();
            if (int.TryParse(s, out var slot) && slot >= 1 && slot <= SlotCount) return slot;
        }
        catch { }
        return 1;
    }

    public static void SetCurrentSlot(int slot)
    {
        try
        {
            slot = Math.Clamp(slot, 1, SlotCount);
            File.WriteAllText(GetConfigPath(), slot.ToString());
        }
        catch { }
    }

    /// <summary>첫 화면에 표시할 이미지 파일 경로. 프로그램 내 저장 폴더의 현재 슬롯 파일.</summary>
    public static string? GetPath()
    {
        EnsureFolderAndDefaultSlots();
        var path = GetSlotPath(GetCurrentSlot());
        return File.Exists(path) ? path : null;
    }

    /// <summary>선택한 파일(jpg, png만)을 지정 슬롯(1~4)에 복사해 저장합니다.</summary>
    /// <param name="errorMessage">실패 시 오류 메시지 (out)</param>
    public static bool SaveToSlot(int slot, string sourceFilePath, out string? errorMessage)
    {
        errorMessage = null;
        if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
        {
            errorMessage = "선택한 파일을 찾을 수 없습니다.";
            return false;
        }
        var ext = Path.GetExtension(sourceFilePath).ToLowerInvariant();
        if (ext != ".jpg" && ext != ".jpeg" && ext != ".png")
        {
            errorMessage = "JPG, PNG 파일만 사용할 수 있습니다.";
            return false;
        }
        slot = Math.Clamp(slot, 1, SlotCount);
        try
        {
            var folder = GetHomeScreenFolder();
            if (!Directory.Exists(folder))
            {
                try { Directory.CreateDirectory(folder); }
                catch (Exception ex)
                {
                    errorMessage = $"저장 폴더를 만들 수 없습니다: {ex.Message}";
                    return false;
                }
            }
            var destExt = (ext == ".png") ? ".png" : ".jpg";
            var dest = Path.Combine(folder, $"Picture{slot}{destExt}");
            foreach (var other in new[] { ".jpg", ".png" })
            {
                var otherPath = Path.Combine(folder, $"Picture{slot}{other}");
                if (otherPath != dest && File.Exists(otherPath))
                    try { File.Delete(otherPath); } catch { }
            }
            File.Copy(sourceFilePath, dest, overwrite: true);
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = $"저장 실패: {ex.Message}";
            return false;
        }
    }

    public static int SlotCountValue => SlotCount;
}
