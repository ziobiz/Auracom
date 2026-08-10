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

    /// <summary>인증측정 — 카메라 미설정 시 사진 업로드 안내.</summary>
    public static string CertifiedNeedsPhotoNoCamera =>
        AppUiLanguage.T(
            "인증측정에는 얼굴 사진이 필요합니다.\n\n" +
            "설정에 카메라가 없습니다.\n" +
            "다음 화면에서 [사진 선택]으로 얼굴 사진을 올려 주세요.\n\n" +
            "사진을 올리지 않으면 일반측정으로 진행됩니다.",
            "Certified measurement requires a face photo.\n\n" +
            "No camera is configured.\n" +
            "On the next screen, use [Choose photo] to upload a face image.\n\n" +
            "Without a photo, measurement continues as Normal.");

    /// <summary>인증측정 — 얼굴 사진 없이 일반측정으로 전환.</summary>
    public static string CertifiedFallbackToNormal =>
        AppUiLanguage.T(
            "얼굴 사진이 없어 인증측정을 진행할 수 없습니다.\n" +
            "일반측정으로 변경하여 측정을 진행합니다.",
            "No face photo — certified measurement cannot continue.\n" +
            "Switching to Normal measurement.");

    /// <summary>
    /// COM Open·쓰기까지는 됐지만 센서에서 1바이트도 안 올 때.
    /// 포트 종류(USB/Bluetooth)에 맞는 안내를 반환.
    /// </summary>
    public static string CheckCommCableNoSensorReplyFor(string? portName)
    {
        if (!string.IsNullOrWhiteSpace(portName) && SerialPortCatalog.IsBluetoothSerialPort(portName))
            return CheckCommCableNoSensorReplyBluetooth;
        if (!string.IsNullOrWhiteSpace(portName) && SerialPortCatalog.IsCh340Family(portName))
            return CheckCommCableNoSensorReplyUsb;
        if (!string.IsNullOrWhiteSpace(portName) &&
            SerialPortCatalog.GetPortKind(portName) == SerialPortCatalog.PortKind.UsbUart)
            return CheckCommCableNoSensorReplyUsb;
        return CheckCommCableNoSensorReplyUsb;
    }

    /// <summary>USB(CH340/Prolific) — 포트는 열렸으나 센서 무응답.</summary>
    public static string CheckCommCableNoSensorReplyUsb =>
        AppUiLanguage.T(
            "통신 포트는 열렸지만 센서 응답이 없습니다. (USB 케이블)\n\n" +
            "1) 양손을 센서에 올린 상태로 다시 측정해 보세요\n" +
            "2) 센서 전원(LED/표시)이 켜져 있는지 확인\n" +
            "3) USB-SERIAL(CH340) ↔ 센서 연결 방식 확인\n" +
            "   · TX↔RX 교차, GND 공통\n" +
            "   · 센서가 RS-232 레벨이면 CH340(TTL)로는 수신이 안 될 수 있습니다\n" +
            "     → 기존 Prolific(PL2303) 케이블 사용을 권장합니다\n" +
            "4) 설정 → 통신에서 USB COM(예: COM9 CH340)이 선택됐는지 확인\n\n" +
            "※ 「양손을 올려 주세요」와는 다른 문제입니다.\n" +
            "   PC↔USB 포트는 열렸으나 센서에서 echo(Rff)조차 오지 않았습니다.",
            "The USB port opened, but the sensor sent no reply.\n\n" +
            "1) Keep both hands on the sensor and measure again\n" +
            "2) Check sensor power\n" +
            "3) Check USB-SERIAL ↔ sensor link (cross TX↔RX, GND).\n" +
            "   If the sensor expects RS-232 levels, CH340 (TTL) may not receive — use Prolific.\n" +
            "4) Confirm the USB COM in Settings → Communication\n\n" +
            "This is not a both-hands contact issue — no sensor echo (Rff) was received.");
    /// <summary>Bluetooth — 포트는 열렸으나 센서 무응답.</summary>
    public static string CheckCommCableNoSensorReplyBluetooth =>
        AppUiLanguage.T(
            "통신 포트는 열렸지만 센서 응답이 없습니다. (Bluetooth)\n\n" +
            "1) BT578 UART ↔ 센서 배선(TX↔RX 교차, GND 공통) 확인\n" +
            "2) 센서 전원·보드레이트(9600 8N1) 확인\n" +
            "3) 같은 센서를 USB(Prolific/CH340)로 연결해 측정이 되는지 비교\n\n" +
            "※ 「양손을 올려 주세요」와는 다른 문제입니다.\n" +
            "   PC↔Bluetooth는 연결됐으나 센서 데이터가 오지 않습니다.",
            "The Bluetooth port opened, but the sensor sent no reply.\n\n" +
            "1) Check BT578 UART ↔ sensor wiring (cross TX↔RX, common GND)\n" +
            "2) Check sensor power and baud (9600 8N1)\n" +
            "3) Compare with the same sensor on USB\n\n" +
            "This is not a “both hands” issue — PC↔Bluetooth is up, but no sensor data.");

    /// <summary>하위 호환 — 기본은 USB 안내.</summary>
    public static string CheckCommCableNoSensorReply => CheckCommCableNoSensorReplyUsb;

    public static string CheckCommCable =>
        AppUiLanguage.T(
            "AURIC과 통신 케이블 연결을 확인한 뒤 다시 촬영해 주세요",
            "Please check the link between AURIC and a Communications Cable and photograph again");
    /// <summary>COM 포트가 다른 프로그램에 점유된 경우.</summary>
    public static string CheckCommCableBusy =>
        AppUiLanguage.T(
            "통신 포트가 다른 프로그램에서 사용 중입니다. 오라컴·시리얼 모니터를 종료한 뒤 다시 시도해 주세요.",
            "The communications port is in use by another program. Close AuraCom/serial monitors and try again.");

    /// <summary>CH340 드라이버(.NET SerialPort Open) 알려진 호환 문제 안내.</summary>
    public static string CheckCommCableCh340Hint =>
        AppUiLanguage.T(
            "CH340(USB-SERIAL) 포트를 열 수 없습니다.\n\n" +
            "Auric은 CH340에 Win32 폴백을 사용합니다. 그래도 실패하면:\n" +
            "1) 다른 앱(오라컴·시리얼 모니터)이 COM을 쓰는지 종료\n" +
            "2) USB 케이블을 뽑았다가 다시 연결\n" +
            "3) 장치 관리자에서 CH340 드라이버 재설치(또는 3.5/3.7)\n" +
            "4) 가능하면 기존 Prolific 케이블로 비교\n\n" +
            "포트는 열렸는데 측정만 안 되면 센서 전원·양손 접촉을 확인하세요.",
            "Cannot open the CH340 (USB-SERIAL) port.\n\n" +
            "Auric uses a Win32 fallback for CH340. If it still fails:\n" +
            "1) Close other apps using the COM port\n" +
            "2) Unplug/replug the USB cable\n" +
            "3) Reinstall/downgrade the CH340 driver\n" +
            "4) Compare with a Prolific cable if available\n\n" +
            "If the port opens but measure fails, check sensor power and hand contact.");

    /// <summary>Bluetooth SPP(BT578 등) 연결 안내.</summary>
    public static string CheckCommCableBluetoothHint =>
        AppUiLanguage.T(
            "Bluetooth(SPP) 통신 포트를 열 수 없습니다.\n\n" +
            "1) Windows에서 BT578과 페어링·연결 상태를 확인하세요\n" +
            "2) 설정 → 통신에서 「송신(Outgoing)」 COM만 선택하세요\n" +
            "   (수신/Incoming COM은 측정에 사용하지 않습니다)\n" +
            "3) 측정 직전에 다른 앱이 해당 COM을 쓰지 않는지 확인하세요",
            "Cannot open the Bluetooth (SPP) port.\n\n" +
            "1) Confirm BT578 is paired and connected\n" +
            "2) In Settings → Communication, select the Outgoing COM only\n" +
            "   (Incoming COM is not used for measurement)\n" +
            "3) Ensure no other app is using that COM");

    /// <summary>장치관리자엔 있으나 Open 불가(좀비 BT COM).</summary>
    public static string CheckCommCableBluetoothZombie =>
        AppUiLanguage.T(
            "Bluetooth COM 포트가 장치 목록에는 있으나 실제로 열리지 않습니다.\n\n" +
            "Windows 설정 → Bluetooth → 관련 설정 → COM 포트에서\n" +
            "BT578의 COM을 제거한 뒤, 「송신」포트만 다시 추가하세요.\n" +
            "그다음 Auric 설정 → 통신에서 그 송신 COM을 선택하세요.\n\n" +
            "※ 송신(Outgoing)과 수신(Incoming)을 나누어 쓸 필요 없습니다.\n" +
            "   Auric은 송신 COM 하나로 송수신합니다.",
            "This Bluetooth COM appears in Device Manager but cannot be opened.\n\n" +
            "Windows Bluetooth → More Bluetooth settings → COM ports:\n" +
            "Remove BT578 ports, then Add an Outgoing port only.\n" +
            "Select that Outgoing COM in Auric Settings → Communication.\n\n" +
            "Auric uses one Outgoing COM for both send and receive.");

    /// <summary>Incoming COM을 선택한 경우.</summary>
    public static string CheckCommCableBluetoothIncoming =>
        AppUiLanguage.T(
            "선택한 포트는 Bluetooth 「수신(Incoming)」포트입니다.\n" +
            "측정에는 「송신(Outgoing)」포트만 사용하세요.\n" +
            "설정 → 통신에서 송신 COM을 다시 선택해 주세요.",
            "The selected port is a Bluetooth Incoming port.\n" +
            "Use the Outgoing port for measurement.");

    /// <summary>같은 COM에 USB(CH340)와 Bluetooth가 겹친 경우.</summary>
    public static string CheckCommCableComConflict =>
        AppUiLanguage.T(
            "같은 COM 번호를 USB 케이블(CH340/Prolific)과 Bluetooth가 동시에 사용 중입니다.\n\n" +
            "조치:\n" +
            "1) CH340 USB 케이블을 PC에서 뽑거나,\n" +
            "2) 장치 관리자 → USB-SERIAL CH340 → 속성 → 포트 설정을 COM8 등으로 변경\n" +
            "3) BT578 송신 COM은 비어 있는 번호(예: COM7)로 두고\n" +
            "4) Auric 설정 → 통신에서 그 송신 COM을 선택하세요.\n\n" +
            "※ Auric(수정본)은 COM7 이상도 목록에 표시됩니다.\n" +
            "   COM5까지만 보이면 예전 프로그램을 실행 중인 것입니다.",
            "USB (CH340/Prolific) and Bluetooth are both using the same COM number.\n\n" +
            "Unplug CH340 or move it to another COM, put BT578 Outgoing on a free COM,\n" +
            "then select that Outgoing COM in Auric Settings.");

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

    public static string NavMeasureModeNormal =>
        AppUiLanguage.T("일반측정모드", "Standard measure mode");

    public static string NavMeasureModeCertified =>
        AppUiLanguage.T("인증측정모드", "Certified measure mode");

    public static string SpectrumFilterAll =>
        AppUiLanguage.T("종합측정", "All measures");

    public static string SpectrumFilterNormal =>
        AppUiLanguage.T("일반측정", "Standard");

    public static string SpectrumFilterCertified =>
        AppUiLanguage.T("인증측정", "Certified");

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
