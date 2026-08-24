namespace AuraSensorTestTool;

public enum AppLang
{
    Ko,
    En,
    Zh
}

/// <summary>한국어 / English / 中文 UI 문자열.</summary>
public static class Loc
{
    public static AppLang Current { get; set; } = AppLang.Ko;

    public static string T(string key) =>
        Table.TryGetValue(key, out var row) && row.TryGetValue(Current, out var s) ? s : key;

    public static string Tf(string key, params object[] args) =>
        string.Format(T(key), args);

    private static readonly Dictionary<string, Dictionary<AppLang, string>> Table = new()
    {
        ["AppTitle"] = D("AURIC / AuraCom 센서 호환성 테스트 도구", "AURIC / AuraCom Sensor Compatibility Test Tool", "AURIC / AuraCom 传感器兼容性测试工具"),
        ["Lang"] = D("언어", "Language", "语言"),
        ["Refresh"] = D("새로고침", "Refresh", "刷新"),
        ["Measure"] = D("측정 (Rff)", "Measure (Rff)", "测量 (Rff)"),
        ["FullTest"] = D("전체 검수 실행", "Run Full Test", "运行完整检测"),
        ["SaveReport"] = D("리포트 저장", "Save Report", "保存报告"),
        ["ParseFile"] = D("로그 파일 파싱", "Parse Log File", "解析日志文件"),
        ["ColSample"] = D("샘플", "Sample", "采样"),
        ["ColChecksum"] = D("체크섬", "Checksum", "校验和"),
        ["ColResult"] = D("결과", "Result", "结果"),
        ["ColItem"] = D("항목", "Item", "项目"),
        ["ColDetail"] = D("상세", "Detail", "详情"),
        ["ColNote"] = D("AuraCom/AURIC", "AuraCom/AURIC", "AuraCom/AURIC"),
        ["SelectPort"] = D("COM 포트를 선택하세요.", "Please select a COM port.", "请选择 COM 端口。"),
        ["Info"] = D("안내", "Info", "提示"),
        ["FullTestGuide"] = D(
            "전체 검수를 실행합니다.\n\n1. 양손을 LEFT/RIGHT 손판에 올려 주세요.\n2. 확인 후 측정이 시작됩니다.\n\nTIME-OUT이 나오면 손을 올리고 다시 실행하세요.\n이 테스트를 통과하면 AuraCom·AURIC에서 동일하게 동작해야 합니다.",
            "Running full acceptance test.\n\n1. Place both hands on the LEFT/RIGHT plates.\n2. Click OK to start measurement.\n\nIf TIME-OUT appears, place hands and retry.\nPassing this test means the board must work the same in AuraCom and AURIC.",
            "将运行完整验收检测。\n\n1. 请将双手放在 LEFT/RIGHT 手板上。\n2. 确认后开始测量。\n\n若出现 TIME-OUT，请放上双手后重试。\n通过本测试后，该硬件应在 AuraCom 与 AURIC 中同样正常工作。"),
        ["FullTestTitle"] = D("검수 안내", "Test Guide", "检测说明"),
        ["BusyFull"] = D("전체 검수 실행 중...", "Running full test...", "正在运行完整检测..."),
        ["BusyMeasure"] = D("측정 중... (5~8초)", "Measuring... (5~8 sec)", "测量中...（5~8秒）"),
        ["ErrorPrefix"] = D("오류: {0}", "Error: {0}", "错误：{0}"),
        ["ErrorOccurred"] = D("오류 발생", "Error occurred", "发生错误"),
        ["PassOverall"] = D("종합 결과: PASS — AuraCom / AURIC 호환", "Overall: PASS — AuraCom / AURIC compatible", "综合结果：PASS — 兼容 AuraCom / AURIC"),
        ["FailOverall"] = D("종합 결과: FAIL — 항목을 확인하세요", "Overall: FAIL — Check failed items", "综合结果：FAIL — 请检查失败项"),
        ["PassStatus"] = D("검수 통과", "Test passed", "检测通过"),
        ["FailStatus"] = D("검수 실패", "Test failed", "检测失败"),
        ["MeasureDone"] = D("측정 완료", "Measurement complete", "测量完成"),
        ["MeasureFail"] = D("측정 실패", "Measurement failed", "测量失败"),
        ["MeasureOk"] = D("측정 OK — 평균 {0:F1}, COLOR {1} ({2})", "Measure OK — mean {0:F1}, COLOR {1} ({2})", "测量成功 — 平均值 {0:F1}，COLOR {1}（{2}）"),
        ["TimeoutRetry"] = D("TIME-OUT — 양손을 올리고 재측정", "TIME-OUT — Place both hands and retry", "TIME-OUT — 请放上双手后重试"),
        ["AdataLine"] = D("ADATA (50B): {0}", "ADATA (50B): {0}", "ADATA（50B）：{0}"),
        ["ColorLine"] = D("평균: {0:F2}  |  COLOR: {1} ({2})  |  AuraCom·AURIC 동일 규칙", "Mean: {0:F2}  |  COLOR: {1} ({2})  |  Same rule as AuraCom·AURIC", "平均值：{0:F2}  |  COLOR：{1}（{2}）  |  与 AuraCom·AURIC 相同规则"),
        ["NeedFullTest"] = D("먼저 '전체 검수 실행'을 수행하세요.", "Please run 'Full Test' first.", "请先运行「完整检测」。"),
        ["FilterText"] = D("텍스트|*.txt|모든 파일|*.*", "Text|*.txt|All files|*.*", "文本|*.txt|所有文件|*.*"),
        ["FilterLog"] = D("텍스트|*.txt;*.log|모든 파일|*.*", "Text|*.txt;*.log|All files|*.*", "文本|*.txt;*.log|所有文件|*.*"),
        ["RawLogHeader"] = D("--- 원시 로그 ---", "--- Raw Log ---", "--- 原始日志 ---"),
        ["Saved"] = D("저장됨:\n{0}", "Saved:\n{0}", "已保存：\n{0}"),
        ["Done"] = D("완료", "Done", "完成"),
        ["OfflineDone"] = D("오프라인 로그 파싱 완료", "Offline log parse complete", "离线日志解析完成"),
        ["ParseDone"] = D("파싱 완료", "Parse complete", "解析完成"),
        ["ReportTitle"] = D("=== AURIC / AuraCom 센서 호환성 검수 리포트 ===", "=== AURIC / AuraCom Sensor Compatibility Report ===", "=== AURIC / AuraCom 传感器兼容性检测报告 ==="),
        ["ReportTime"] = D("일시: {0}", "Time: {0}", "时间：{0}"),
        ["ReportPort"] = D("포트: {0}", "Port: {0}", "端口：{0}"),
        ["ReportOverall"] = D("종합: {0}", "Result: {0}", "综合：{0}"),
        ["ReportMean"] = D("평균: {0:F1}  COLOR: {1} ({2})", "Mean: {0:F1}  COLOR: {1} ({2})", "平均值：{0:F1}  COLOR：{1}（{2}）"),
        ["T1Title"] = D("COM 포트 개방 (9600 8N1, DTR/RTS ON)", "Open COM port (9600 8N1, DTR/RTS ON)", "打开 COM 端口（9600 8N1，DTR/RTS ON）"),
        ["T1Ok"] = D("{0} 정상 개방", "{0} opened OK", "{0} 打开成功"),
        ["T1Fail"] = D("포트 설정 실패", "Port setup failed", "端口设置失败"),
        ["T1Note"] = D("AuraCom·AURIC 모두 동일 포트 설정 필요", "Same port settings required for AuraCom and AURIC", "AuraCom 与 AURIC 均需相同端口设置"),
        ["T1NoteErr"] = D("USB 드라이버·케이블·포트 점유 확인", "Check USB driver, cable, and port occupation", "请检查 USB 驱动、线缆及端口占用"),
        ["T2Title"] = D("Rff 명령 에코", "Rff command echo", "Rff 命令回显"),
        ["T2Ok"] = D("Rff 에코 확인", "Rff echo confirmed", "已确认 Rff 回显"),
        ["T2Fail"] = D("에코 없음", "No echo", "无回显"),
        ["T2Note"] = D("AuraCom 측정 트리거와 동일", "Same as AuraCom measure trigger", "与 AuraCom 测量触发相同"),
        ["T3Title"] = D("양손 접촉 측정 (10줄 hex + 배너)", "Both-hands measure (10 hex lines + banner)", "双手接触测量（10行 hex + 横幅）"),
        ["T3TitleShort"] = D("양손 접촉 측정 (10줄 hex)", "Both-hands measure (10 hex lines)", "双手接触测量（10行 hex）"),
        ["T3Detail"] = D("{0}/{1}줄, 배너={2}", "{0}/{1} lines, banner={2}", "{0}/{1} 行，横幅={2}"),
        ["T3Timeout"] = D("이번 실행은 TIME-OUT — 양손을 올리고 다시 측정하세요", "This run got TIME-OUT — place both hands and retry", "本次为 TIME-OUT — 请放上双手后重试"),
        ["T3Note"] = D("AuraCom/AURIC이 수신하는 데이터와 동일", "Same data AuraCom/AURIC receive", "与 AuraCom/AURIC 接收的数据相同"),
        ["T3NoteSame"] = D("AuraCom/AURIC 측정 전제와 동일", "Same precondition as AuraCom/AURIC measure", "与 AuraCom/AURIC 测量前提相同"),
        ["T4Title"] = D("TIME-OUT (별도 테스트)", "TIME-OUT (separate test)", "TIME-OUT（单独测试）"),
        ["T4TitleHands"] = D("양손 미접촉 TIME-OUT", "No-hands TIME-OUT", "未双手接触 TIME-OUT"),
        ["T4Ok"] = D("TIME-OUT + AURA v1.0>> (양손 올리고 재측정 필요)", "TIME-OUT + AURA v1.0>> (retry with both hands)", "TIME-OUT + AURA v1.0>>（需双手后重测）"),
        ["T4BannerMissing"] = D("TIME-OUT 응답은 있으나 배너 없음", "TIME-OUT present but banner missing", "有 TIME-OUT 但缺少横幅"),
        ["T4Manual"] = D("손을 떼고 측정 시 TIME-OUT 확인 권장 (수동)", "Recommended: remove hands and confirm TIME-OUT (manual)", "建议：移开双手后确认 TIME-OUT（手动）"),
        ["T4Note"] = D("정상 측정(T3)은 양손 접촉 후 재실행", "For normal measure (T3), retry with both hands", "正常测量（T3）请双手接触后重试"),
        ["T4NoteVendor"] = D("개발사가 별도로 손 미접촉 측정 권장", "Vendor should also verify no-hands TIME-OUT", "建议开发商单独验证未接触 TIME-OUT"),
        ["T5Title"] = D("체크섬 검증", "Checksum verification", "校验和验证"),
        ["T5Ok"] = D("전체 {0}줄 OK", "All {0} lines OK", "全部 {0} 行 OK"),
        ["T5Fail"] = D("오류 {0}줄", "{0} line(s) failed", "{0} 行失败"),
        ["T5Note"] = D("AURIC 파서와 동일 규칙: sum(ch)&0xFF", "Same as AURIC parser: sum(ch)&0xFF", "与 AURIC 解析器相同：sum(ch)&0xFF"),
        ["T6Title"] = D("ADATA 50바이트", "ADATA 50 bytes", "ADATA 50 字节"),
        ["T6Fail"] = D("ADATA 생성 실패", "ADATA build failed", "ADATA 生成失败"),
        ["T6Note"] = D("AuraCom DB·AURIC 저장 형식과 동일", "Same as AuraCom DB / AURIC storage format", "与 AuraCom DB / AURIC 存储格式相同"),
        ["T7Title"] = D("AuraCom / AURIC 호환 (프로토콜+COLOR)", "AuraCom / AURIC compatible (protocol+COLOR)", "AuraCom / AURIC 兼容（协议+COLOR）"),
        ["T7Ok"] = D("평균 {0:F1} → COLOR {1} ({2})", "Mean {0:F1} → COLOR {1} ({2})", "平均值 {0:F1} → COLOR {1}（{2}）"),
        ["T7Incomplete"] = D("측정 미완료", "Measure incomplete", "测量未完成"),
        ["T7Note"] = D("이 결과가 AuraCom·AURIC에서 동일하게 표시되어야 함", "Same result must appear in AuraCom and AURIC", "该结果应在 AuraCom 与 AURIC 中相同显示"),
        ["T8Title"] = D("USB 전원 (9V 어댑터 불필요)", "USB power (no 9V adapter)", "USB 供电（无需 9V 适配器）"),
        ["T8Detail"] = D("USB 연결만으로 측정 시도됨 (신규 보드 요구사항)", "Measured via USB only (new board requirement)", "仅通过 USB 连接进行测量（新板要求）"),
        ["T8Note"] = D("기존 9V 보드는 RS-232 어댑터 사용", "Legacy 9V board uses RS-232 adapter", "旧 9V 板使用 RS-232 适配器"),
        ["Off1"] = D("로그 파싱", "Log parse", "日志解析"),
        ["Off1Detail"] = D("{0}줄 파싱", "{0} lines parsed", "已解析 {0} 行"),
        ["Off2"] = D("체크섬", "Checksum", "校验和"),
        ["Off2Detail"] = D("{0}줄 오류", "{0} line error(s)", "{0} 行错误"),
        ["Off3"] = D("ADATA/COLOR", "ADATA/COLOR", "ADATA/COLOR"),
        ["Off3Ok"] = D("평균 {0:F1} → {1}", "Mean {0:F1} → {1}", "平均值 {0:F1} → {1}"),
        ["Off3Fail"] = D("ADATA 실패", "ADATA failed", "ADATA 失败"),
        ["OfflinePort"] = D("(오프라인)", "(offline)", "（离线）"),
        ["BannerOk"] = D("OK", "OK", "OK"),
        ["BannerMissing"] = D("없음", "missing", "无"),
        ["None"] = D("없음", "none", "无"),
    };

    private static Dictionary<AppLang, string> D(string ko, string en, string zh) =>
        new() { [AppLang.Ko] = ko, [AppLang.En] = en, [AppLang.Zh] = zh };
}
