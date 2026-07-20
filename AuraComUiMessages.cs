namespace AuraComNext;

/// <summary>
/// AURIC UI/오류 문구. 현재 기본은 한국어. 이후 AppUiLanguage로 다국어 전환.
/// 제품명은 모두 AURIC (AuraCom 표기 사용 안 함).
/// </summary>
public static class AuraComUiMessages
{
    // --- Measure / Photograph ---
    public static string OnPhotographing =>
        AppUiLanguage.T("촬영 중", "On Photographing");

    public static string OnSelfPhotographing =>
        AppUiLanguage.T("셀프 촬영 중", "On Self-Photographing");

    public static string PleaseWait =>
        AppUiLanguage.T("잠시만 기다려 주세요", "Please wait for a moment");

    public static string MeasureTitle =>
        AppUiLanguage.T("측정", "Measure");

    /// <summary>양손 미접촉 (5초 내 미접촉).</summary>
    public static string BothHandsRequired =>
        AppUiLanguage.T(
            "양손을 AURIC에 정확히 올린 뒤 다시 촬영해 주세요",
            "Please put your both hands on AURIC exactly and photograph again");

    public static string AppDialogTitle => "AURIC";

    public static string CheckCommCable =>
        AppUiLanguage.T(
            "AURIC과 통신 케이블 연결을 확인한 뒤 다시 촬영해 주세요",
            "Please check the link between AURIC and a Communications Cable and photograph again");

    public static string SetupPortAgain =>
        AppUiLanguage.T(
            "통신 포트를 다시 설정해 주세요.",
            "Please setup a communications port again.");

    public static string NoInputData =>
        AppUiLanguage.T(
            "입력된 데이터가 없습니다. 다시 촬영해 주세요",
            "No input of data. Take a photograph again");

    public static string NoTimerOperation =>
        AppUiLanguage.T("타이머 동작이 없습니다", "No operation of timer");

    // --- Photograph again ---
    public static string NotSaveAndPhotographAgain =>
        AppUiLanguage.T("회원등록 없이 다시 촬영하기", "Not save and then photograph again");

    public static string SaveAndPhotographAgain =>
        AppUiLanguage.T("회원등록 후 저장하고 진행하기", "Save and photograph again");

    public static string PhotographAgainCancel =>
        AppUiLanguage.T("취소하기", "Cancel");

    // --- New / Save ---
    public static string ToStartNewMeasurement =>
        AppUiLanguage.T("신규 측정을 시작합니다", "To start new measurement");

    public static string SaveUnpreserved =>
        AppUiLanguage.T(
            "저장되지 않은 측정 데이터가 있습니다. 저장하시겠습니까?",
            "Do you want to save any measured data unpreserved?");

    public static string ThereIsNoDataToSave =>
        AppUiLanguage.T("저장할 데이터가 없습니다.", "There is no data to save.");

    public static string ThereIsNoListToSave =>
        AppUiLanguage.T("저장할 목록이 없습니다.", "There is no list to save.");

    public static string SaveAsNoName =>
        AppUiLanguage.T("이름 없이 저장합니다", "Save as no name");

    public static string WillYouRemoveMeasured =>
        AppUiLanguage.T("측정 데이터를 삭제하시겠습니까?", "Will you remove the measured data?");

    // --- Delete ---
    public static string DeleteAuraData =>
        AppUiLanguage.T("아우라 데이터를 삭제하시겠습니까?", "Do you delete the Aura data?");

    public static string DeleteCustomerData =>
        AppUiLanguage.T("고객 데이터를 삭제하시겠습니까?", "Do you delete the data of customer?");

    // --- Exit / Print ---
    public static string ToExitProgram =>
        AppUiLanguage.T("프로그램을 종료합니다", "To exit this program");

    public static string NoDataToPrint =>
        AppUiLanguage.T("인쇄할 데이터가 없습니다.", "There is no data to print.");

    public static string MustSelectPrinter =>
        AppUiLanguage.T("프린터를 선택해야 합니다.", "You must select a printer.");

    public static string ForPrintSelectData =>
        AppUiLanguage.T("인쇄하려면 데이터를 선택해야 합니다.", "For print, you must select data.");

    // --- Navigator context menu (AuraCom 동일 순서) ---
    public static string NavDelete =>
        AppUiLanguage.T("삭제", "Delete");

    public static string NavMeasureMode =>
        AppUiLanguage.T("측정모드", "Measure Mode");

    public static string NavAdjustInformation =>
        AppUiLanguage.T("정보수정", "Adjust Information");

    public static string NavCpaAnalysis =>
        AppUiLanguage.T("CPA분석", "CPA Analysis");

    public static string NavShowAuraRecords =>
        AppUiLanguage.T("오라기록보기", "Show Aura Records");

    public static string NavRevivalOfAuraData =>
        AppUiLanguage.T("오라 Data 되살리기", "Revival Of Aura Data");

    public static string NavAddCustomer =>
        AppUiLanguage.T("고객추가", "Addition of customers");

    public static string NavRevivalOfCustomerData =>
        AppUiLanguage.T("고객 Data 되살리기", "Revival of customers' data");

    public static string NavigatorTitle =>
        AppUiLanguage.T("네비게이터", "Navigator");

    public static string DeletedOk =>
        AppUiLanguage.T("삭제되었습니다.", "Deleted.");

    public static string NoAuraDataToRevive =>
        AppUiLanguage.T("되살릴 AURA 데이터가 없습니다.", "There is no Aura data to revive.");

    public static string NoCustomerDataToRevive =>
        AppUiLanguage.T("되살릴 고객 데이터가 없습니다.", "There is no customer data to revive.");

    public static string RevivedOk =>
        AppUiLanguage.T("되살렸습니다.", "Revived.");

    public static string DeleteFailed =>
        AppUiLanguage.T("삭제 중 오류가 발생했습니다.", "An error occurred while deleting.");
}
