# -*- coding: utf-8 -*-
"""Generate AURIC hardware development request PDFs (ko / en / zh)."""
from pathlib import Path
from fpdf import FPDF

ROOT = Path(__file__).resolve().parent
VERSION = "1.7"
DATE = "2026-08-24"

FONT_KO = Path(r"C:\Windows\Fonts\malgun.ttf")
FONT_KO_B = Path(r"C:\Windows\Fonts\malgunbd.ttf")
FONT_ZH = Path(r"C:\Windows\Fonts\msyh.ttc")
FONT_ZH_B = Path(r"C:\Windows\Fonts\msyhbd.ttc")

# lang -> (regular, bold, font_family_regular, font_family_bold, out_name)
LANG_CFG = {
    "ko": (FONT_KO, FONT_KO_B, "Body", "BodyB", f"AURIC_하드웨어_개발_요청서_ko_v{VERSION}.pdf"),
    "en": (FONT_KO, FONT_KO_B, "Body", "BodyB", f"AURIC_Hardware_Development_Request_en_v{VERSION}.pdf"),
    "zh": (FONT_ZH, FONT_ZH_B, "Body", "BodyB", f"AURIC_硬件开发请求书_zh_v{VERSION}.pdf"),
}


def S(lang: str) -> dict:
    """All document strings by language."""
    data = {
        "ko": {
            "header": f"AURIC 센서 하드웨어 개발 요청서 v{VERSION}",
            "cover_title": f"AURIC 센서 하드웨어\n개발 요청서 v{VERSION}",
            "cover_sub": "AuraCom 호환 센서 보드 재개발\n(5V USB · 시리얼 · 검수 도구 · 통신 규격)",
            "cover_meta": f"문서 버전: {VERSION}\n작성일: {DATE}\n작성: AURIC 개발팀\n언어: 한국어 / English / 中文",
            "h1_1": "1. 문서 목적",
            "p1": (
                "본 문서는 기존 AuraCom 오라 측정 센서를 대체·재개발하기 위해, "
                "하드웨어 개발사에 전달할 정보와 개발 요청 사항을 쉽게 정리한 것입니다. "
                "회로도·펌웨어 원본은 없으며, 실물 보드 역공학과 PC 통신 캡처로 확보한 내용을 기준으로 합니다."
            ),
            "h1_2": "2. 개발 목표 (한 줄 요약)",
            "p2": (
                "기존 AuraCom 센서와 측정 프로토콜(명령·응답·데이터 형식)은 동일하게 유지하되, "
                "전원·PC 연결 방식은 현대화합니다. "
                "9V 외부 전원 + RS-232 별도 케이블 대신, 5V USB(Type-A 또는 Type-C) 한 케이블로 "
                "전원 공급과 PC 통신을 동시에 하도록 개발합니다."
            ),
            "h2_21": "2-1. 기존(현행) vs 신규(개발 목표) 비교",
            "t21_h": ["구분", "기존 보드 (현행)", "신규 보드 (개발 목표)"],
            "t21": [
                ["전원", "9V 외부 어댑터", "5V, USB 버스 전원"],
                ["PC 연결", "RS-232 (POWER/Tx/Rx) + USB-Serial 어댑터", "USB Type-A 또는 Type-C 1케이블"],
                ["통신 방식", "RS-232 (MAX232, ±12V)", "USB 가상 COM 포트 (CDC 또는 USB-UART)"],
                ["프로토콜", "9600 8N1, Rff, 10줄 hex", "동일 (응용 계층 호환)"],
                ["PC SW", "AuraCom / AURIC", "동일 + USB COM 포트 지원"],
            ],
            "p2_note": "※ 중요: 바뀌는 것은 전기 인터페이스(전원·케이블)이고, PC가 받는 데이터 형식·명령어·체크섬·ADATA 구조는 그대로 유지해야 합니다.",
            "h1_3": "3. 우리가 제공하는 정보",
            "h2_31": "3-1. 통신 커멘더 (PC → 센서 명령)",
            "t31_h": ["항목", "내용"],
            "t31": [
                ["측정 명령", "Rff\\r (바이트: 52 66 66 0D)"],
                ["통신 방식", "트리거-응답 (자동 송신 없음)"],
                ["확인된 명령", "Rff 1개 (그 외 명령은 미확인)"],
            ],
            "h2_32": "3-2. 데이터 통신 값 (센서 → PC 응답)",
            "p32": "아래는 기존 보드 실측 기준 프로토콜입니다. 신규 USB 보드도 이 형식을 그대로 따라야 합니다.",
            "t32_h": ["항목", "내용"],
            "t32": [
                ["직렬 설정", "9600 bps, 8N1, DTR=ON, RTS=ON"],
                ["기존 전기 레벨", "RS-232 (MAX232, ±12V). 별도 USB 어댑터 필요"],
                ["신규 전기 레벨", "USB 가상 COM (CDC 또는 CP2102/CH340/FTDI 등)"],
                ["정상 응답 순서", "에코 Rff\\r\\n → 약 1.5초 대기 → hex 10줄 → AURA v1.0>>"],
                ["한 줄 길이", "28자 ASCII hex + \\r\\n"],
                ["한 줄 구조", "샘플번호(4) + 5채널(각 4자리) + 체크섬(4자리)"],
                ["체크섬", "(ch0+ch1+ch2+ch3+ch4) & 0xFF, 하위 1바이트를 4자리 hex로 표기"],
                ["샘플 수", "10줄 (10회 샘플링)"],
                ["채널 수", "5채널"],
                ["ADATA", "50바이트 = 10샘플 x 5채널, 샘플 우선, 각 채널 하위 1바이트"],
                ["펌웨어 표기", "AURA v1.0>>"],
                ["오류 응답", "TIME-OUT (양손 미접촉 시)"],
                ["측정 시간", "약 5~8초"],
            ],
            "h2_33": "3-3. 응답 예시 (10줄)",
            "p33a": "상세 캡처: hardware/samples/serial_capture_example.txt",
            "p33b": "10줄만: hardware/samples/measure_response_10lines.txt",
            "h2_34": "3-4. 기존 보드 참고 사양 (실물 기준)",
            "t34_h": ["구분", "내용"],
            "t34": [
                ["PCB", "AURACOM Rev.03"],
                ["MCU", "AT89C52 (Flash 8KB)"],
                ["ADC", "ADC0809"],
                ["시리얼", "MAX232 (RS-232)"],
                ["전원", "9V 외부 어댑터"],
                ["SRAM", "32KB"],
                ["클럭", "4MHz"],
                ["외부 연결", "LEFT / RIGHT 5핀 손판, POWER/Tx/Rx 시리얼"],
                ["PC 연결 확인", "Prolific PL2303GT USB-Serial 어댑터 + RS-232 케이블"],
            ],
            "h2_35": "3-5. 실측 샘플 데이터 (첨부)",
            "t35_h": ["파일", "설명"],
            "t35": [
                ["samples/serial_capture_example.txt", "시리얼 송수신 전체 예시"],
                ["samples/measure_response_10lines.txt", "정상 측정 10줄 hex"],
                ["samples/protocol_sample.adata", "위 10줄에서 만든 ADATA 50B"],
                ["samples/J000119_00000010~12.adata", "실제 측정 ADATA 3건"],
                ["samples/session_reference.txt", "측정 세션·색상 참고"],
            ],
            "h2_36": "3-6. 색상 검수 참고 (PC 소프트웨어 기준)",
            "p36": "ADATA 50바이트 평균값으로 PC가 색을 결정합니다. 대략 구간:",
            "t36_h": ["평균값", "색상"],
            "t36": [
                ["42 미만", "Red"], ["42 ~ 62", "Orange"], ["62 ~ 66", "Yellow"],
                ["66 ~ 97", "Green"], ["97 ~ 113", "Blue"], ["113 ~ 136", "Indigo"], ["136 이상", "Violet"],
            ],
            "p36n": "※ 정밀 임계값은 PC 소프트웨어가 담당. 센서는 안정적인 5채널 측정값만 제공하면 됩니다.",
            "h2_37": "3-7. 실물·검수 도구 제공",
            "b37": [
                "동작하는 기존 센서 보드 1세트 (본체 + 좌/우 손판 + 케이블)",
                "9V 전원 어댑터 + RS-232 USB 어댑터 (Prolific 계열, 기존 방식 참고용)",
                "필요 시 예비 보드 (회로 분석용)",
                "검수 프로그램 설치 파일: AURIC_AuraSensorTestTool_Setup_v1.0.1.exe (5장 참조)",
                "사용법·화면 설명·제출 방법: 본 문서 5장",
            ],

            "h2_38": "3-8. 손전극·측정 위치·채널·회로 매핑 (필수)",
            "p38": (
                "양손을 LEFT/RIGHT 손판에 올리면 손바닥·손가락 전극이 피부에 닿고, "
                "전극 그룹이 5개 아날로그 채널(IN0~IN4 / AD_IN0~AD_IN4)로 묶여 ADC로 들어갑니다. "
                "아래 매핑은 초기 AuraCom 설계(Test JIG·입력단 회로)와 동일 계열로 보이며, "
                "신규 보드도 채널 의미(어느 손·어느 패드 → 어느 채널)를 유지해야 PC 소프트웨어와 호환됩니다. "
                "납품 전 실물 샘플로 핀·저항값을 반드시 재확인하십시오."
            ),
            "h3_38a": "3-8-1. 측정 원리 (손 <-> 채널)",
            "b38a": [
                "손판에 Vcc(전원) 전극과 측정(출력) 전극이 함께 배치됨",
                "손이 닿으면 피부 저항 경로가 생기고, 분압·필터를 거쳐 ADC 입력으로 전달",
                "동시에 5채널을 읽어 10회 샘플 → hex 10줄 → ADATA 50바이트",
                "양손 모두 접촉해야 정상 측정, 미접촉 시 TIME-OUT",
            ],
            "h3_38b": "3-8-2. 왼손(LEFT) / 오른손(RIGHT) 전극 번호",
            "p38b": "초기 설계·회로도 기준 전극 번호입니다. 손판 실크/배선과 대조하십시오.",
            "t38b_h": ["손판", "전극 번호", "위치(설계 기준)", "역할"],
            "t38b": [
                ["LEFT (CON6)", "1, 2, 3", "손바닥/손가락 측 그룹", "Vcc 인입(①②③) 계열"],
                ["LEFT (CON6)", "4", "왼손 패드", "测量 → IN0"],
                ["LEFT (CON6)", "5", "왼손 패드", "전극 그룹(배선 참고)"],
                ["LEFT (CON6)", "6", "왼손 패드", "测量 → IN1"],
                ["LEFT (CON6)", "7, 8", "왼손 패드", "测量 → IN4"],
                ["LEFT (CON6)", "9", "왼손 패드", "测量 → IN3"],
                ["RIGHT (CON5)", "10, 11, 12", "오른손 상단 전극 그룹", "测量 → IN2"],
            ],
            "h3_38c": "3-8-3. 채널(IN / AD_IN) <-> 전극 <-> 커넥터",
            "t38c_h": ["채널", "ADC", "주로 연결되는 전극", "커넥터(Fail 시 참고)", "비고"],
            "t38c": [
                ["IN0 / ch0", "AD_IN0", "LEFT 전극 4", "CON6 Pin 3 (전극 4·5)", "프로토콜 채널0"],
                ["IN1 / ch1", "AD_IN1", "LEFT 전극 6", "CON6 Pin 4", "프로토콜 채널1"],
                ["IN2 / ch2", "AD_IN2", "RIGHT 전극 10·11·12", "CON5 Pin 5", "프로토콜 채널2"],
                ["IN3 / ch3", "AD_IN3", "LEFT 전극 9", "CON6 Pin 1", "프로토콜 채널3"],
                ["IN4 / ch4", "AD_IN4", "LEFT 전극 7·8", "CON6 Pin 2", "프로토콜 채널4"],
                ["Vcc", "-", "LEFT ①②③ (전극 1·2·3)", "CON6 Pin 5", "전원 인입"],
            ],
            "p38c": (
                "※ 프로토콜 hex 한 줄의 채널0~4 순서는 ADATA/PC와 동일합니다. "
                "손판을 바꾸거나 전극을 재배치할 때 이 순서가 바뀌면 색·Balance가 틀어집니다."
            ),
            "h3_38d": "3-8-4. 입력단 회로 (채널당 구조)",
            "b38d": [
                "손 전극 → 저항/분압 → PN2907(또는 동등 PNP) · 1N4148 · LC(47uH급) 필터",
                "5채널 동일 구조 → ADC0809(또는 동등) IN0~IN4",
                "Analog VCC / Digital VCC, Analog GND / Digital GND 분리 권장(원본과 동일)",
                "전극 재질(원본): 스테인리스 SUS304",
                "가변/분압 설계값 예(초기 문서): 150k / 182 / 285k / 464k / 125k 계열 — 실물로 검증",
            ],
            "h3_38e": "3-8-5. Test JIG 목표값 (검수 참고)",
            "p38e": "초기 Set Test JIG 측정값(Vcc=5V 가정). 신규 보드 캘리브레이션·JIG 설계 참고용.",
            "t38e_h": ["AD입력", "분압 요약", "전압(약)", "십진(약)", "16진"],
            "t38e": [
                ["AD_IN2", "Heq85.22k + 285k", "3.849 V", "197", "C5~C6"],
                ["AD_IN1", "R6=200k + 182k", "2.382 V", "122", "79~7A"],
                ["AD_IN0", "Heq114.89k + 150k", "2.831 V", "145", "90~91"],
                ["AD_IN4", "Heq114.89k + 125k", "2.605 V", "133", "85~86"],
                ["AD_IN3", "R9=330k + 464k", "2.921 V", "150", "95~96"],
            ],
            "p38n": (
                "※ 위 매핑·수치는 초기 설계·JIG 문서 기준입니다. "
                "제공 실물 보드와 1핀이라도 다르면 실물을 우선하고, 본 문서 개정에 반영해 주십시오."
            ),
            "fig38a": "그림: 손전극·채널 매핑 (LEFT/RIGHT)",
            "fig38b": "그림: 아날로그 입력단 1채널 (5채널 동일 구조)",
            "fig38c": "사진: 실제 상판 기준 손 접촉 위치·전극 그룹",
            "fig38d": "사진: 실제 하판 기준 보드·배선·LEFT/RIGHT 연결",
            "h1_4": "4. 개발 요청 사항",
            "h2_41": "4-1. 전원·연결 변경 (필수)",
            "b41": [
                "기존 9V 외부 전원 → 5V USB 버스 전원으로 변경",
                "USB 커넥터: Type-A 또는 Type-C (개발사 제안 후 확정)",
                "PC 연결: USB 케이블 1개로 전원 + 통신 동시 처리",
                "별도 RS-232 어댑터·9V 어댑터 불필요해야 함",
                "USB 전류: 일반 PC 포트(500mA)에서 안정 동작. 필요 시 과전류 보호",
            ],
            "h2_42": "4-2. 시리얼(USB 통신) 변경 (필수)",
            "b42": [
                "기존 RS-232(MAX232) 제거, USB 가상 COM 포트 방식 채택",
                "Windows에서 COM 포트로 인식 (예: COM3, COM7 등)",
                "권장: USB CDC 또는 CP2102/CH340/FTDI 등 검증된 USB-UART",
                "DTR, RTS 제어 필수 (기존 센서가 DTR/RTS ON에서만 정상 응답)",
                "통신 속도·프로토콜: 9600 8N1, Rff 명령, 10줄 hex 응답 기존과 동일",
                "PC 소프트웨어(AURIC)도 USB COM 포트를 선택해 측정 가능하도록 연동 예정",
            ],
            "h2_43": "4-3. 측정 프로토콜 호환 (필수)",
            "b43": [
                "9600 8N1, DTR/RTS ON 조건에서 Rff 명령에 정상 응답",
                "양손 접촉 시 10줄 hex + AURA v1.0>> 출력",
                "양손 미접촉 시 TIME-OUT 출력",
                "각 줄 체크섬 규칙 준수",
                "ADATA 50바이트 구조 호환 (기존 PC SW 그대로 사용)",
                "LEFT/RIGHT 손판 커넥터 유지 (5핀, 기존 손판 재사용 가능하면 우대)",
            ],
            "h2_44": "4-4. 권장 요구 (Should)",
            "b44": [
                "측정 시간 5~8초 내외",
                "USB Type-C 채택 시: 정방향 케이블, ESD 보호",
                "기존 AuraCom PC 프로그램과 AURIC 신규 프로그램 모두 호환",
                "납품 시 USB 연결 상태에서 시리얼 테스트 로그 제공",
                "케이블 미연결/전원 부족 시 PC에 명확한 상태 표시",
            ],
            "h2_45": "4-5. 개발사가 함께 확인할 사항",
            "b45": [
                "USB Type-A vs Type-C 최종 선정 (비용·내구성·사용자 편의)",
                "USB-UART 칩 선정 (DTR/RTS 지원 여부 검증 필수)",
                "5V 전원 레일 설계 (MCU + ADC + 손판 구동 여유)",
                "LEFT/RIGHT 5핀 핀맵 (3-8절 기준, 실물로 재확인)",
                "5채널과 전극(손판) 매핑 유지 (채널 순서 변경 금지)",
                "아난로그 전단 회로(증폭·필터) 설계",
                "MCU/ADC 칩 선정 (AT89C52 복제 불필요, 기능 동등이면 OK)",
            ],
            "h1_5": "5. 검수 도구 AuraSensorTestTool",
            "p5": (
                "하드웨어 개발사에 AURIC / AuraCom 본체 프로그램을 제공하지 않습니다. "
                "대신 센서 프로토콜만 검증하는 전용 검수 프로그램 AuraSensorTestTool을 제공합니다. "
                "이 도구에서 PASS가 나오면, 동일 하드웨어는 AuraCom(기존)·AURIC(신규)에서도 "
                "같은 데이터로 동작해야 합니다."
            ),
            "t5_h": ["항목", "내용"],
            "t5": [
                ["설치 파일", "AURIC_AuraSensorTestTool_Setup_v1.0.1.exe"],
                ["런타임", ".NET 포함 (별도 설치 불필요)"],
                ["설치 언어", "한국어 / English / 中文 (설치 시작 시 선택)"],
                ["프로그램 언어", "한국어 / English / 中文 (화면 상단에서 전환)"],
                ["지원 OS", "Windows 10 / 11"],
            ],
            "h2_51": "5-1. 이 프로그램이 하는 일",
            "t51_h": ["기능", "설명"],
            "t51": [
                ["측정 (Rff)", "1회 측정, 원시 로그 + 숫자 표시"],
                ["전체 검수 실행", "T1~T8 자동 검수 → PASS/FAIL"],
                ["로그 파일 파싱", "시리얼 캡처 파일 오프라인 분석"],
                ["리포트 저장", "검수 결과 txt (개발사 → 발주처 전달)"],
            ],
            "h2_52": "5-2. 화면 구성",
            "b52": [
                "상단: 언어 선택, COM 포트, DTR/RTS, 측정/검수/파싱/저장 버튼",
                "상태줄: 진행 상태, 종합 PASS/FAIL 요약",
                "원시 로그: PC <-> 센서 송수신 문자열",
                "샘플 표: 10행 × 5채널 hex + 체크섬 OK/FAIL",
                "검수 표: T1~T8 항목별 PASS/FAIL과 상세 설명",
                "하단: ADATA 50바이트 hex, 평균값, COLOR(1~7)",
            ],
            "p52": "오라 이미지는 없고 데이터만 보여 줍니다.",
            "h2_53": "5-3. AuraCom / AURIC와의 관계",
            "p53": "이 도구는 AuraCom·AURIC가 센서에서 받는 것과 동일한 프로토콜을 사용합니다.",
            "t53_h": ["검수 단계", "도구", "확인 내용"],
            "t53": [
                ["1단계", "AuraSensorTestTool", "PASS (프로토콜·ADATA·COLOR)"],
                ["2단계", "AuraCom (기존)", "동일 보드 측정 완료·색상 표시"],
                ["3단계", "AURIC (신규)", "동일 ADATA·평균·COLOR"],
            ],
            "p53n": "3단계에서 ADATA hex·평균·COLOR가 같으면 하드웨어 호환 완료입니다.",
            "h2_54": "5-4. 설치 방법",
            "b54": [
                "1. AURIC_AuraSensorTestTool_Setup_v1.0.1.exe 실행",
                "2. 설치 언어 선택 (한국어 / English / 中文)",
                "3. 정보 화면을 읽고 다음 → 설치 경로 확인 → 설치",
                "4. 시작 메뉴 또는 바탕 화면에서 프로그램 실행",
                "5. 제거는 Windows 설정 → 앱에서 가능",
            ],
            "h2_55": "5-5. 테스트 사용 방법 (단계별)",
            "h3_a": "A. 준비",
            "ba": [
                "센서 보드를 PC에 USB로 연결 (신규: 5V USB / 기존 참고: RS-232 어댑터)",
                "AuraCom 등 다른 프로그램이 같은 COM 포트를 쓰지 않도록 모두 종료",
                "Windows 장치 관리자에서 COM 포트가 인식되는지 확인",
            ],
            "h3_b": "B. 정상 측정 검수 (필수)",
            "bb": [
                "1. 프로그램 실행 후 상단에서 언어 선택",
                "2. COM 포트 선택 (새로고침으로 목록 갱신)",
                "3. DTR, RTS 체크 유지 (기본 ON)",
                "4. 양손을 LEFT / RIGHT 손판에 올린 상태 유지",
                "5. 「전체 검수 실행」 클릭 → 안내창에서 확인",
                "6. 약 5~8초 대기 (원시 로그에 Rff 에코, hex 10줄, AURA v1.0>> 표시)",
                "7. 종합 결과가 PASS인지 확인",
                "8. 「리포트 저장」으로 txt 파일 저장 후 발주처에 제출",
            ],
            "h3_c": "C. TIME-OUT 검수 (권장)",
            "bc": [
                "1. 손을 손판에서 완전히 뗌",
                "2. 「측정 (Rff)」 또는 「전체 검수 실행」",
                "3. 응답에 TIME-OUT 과 AURA v1.0>> 가 나오는지 확인",
                "4. 다시 양손을 올리고 정상 측정이 되는지 확인",
            ],
            "h3_d": "D. 간단 측정만 할 때",
            "bd": [
                "「측정 (Rff)」: 검수 표 없이 1회 측정 결과만 확인",
                "개발 중 빠른 통신 확인용. 납품 검수는 「전체 검수 실행」 사용",
            ],
            "h3_e": "E. 로그 파일 파싱",
            "be": [
                "시리얼 캡처(.txt/.log)가 있으면 「로그 파일 파싱」으로 오프라인 검증 가능",
                "실기 연결 없이 hex·체크섬·ADATA·COLOR를 확인할 때 사용",
            ],
            "h2_56": "5-6. 결과 읽는 방법",
            "t56_h": ["화면 항목", "의미", "합격 기준"],
            "t56": [
                ["종합 결과 PASS", "필수 항목 통과", "납품 검수 통과"],
                ["종합 결과 FAIL", "일부 항목 실패", "상세 표에서 FAIL 원인 수정"],
                ["체크섬 OK", "각 줄 데이터 유효", "10줄 모두 OK"],
                ["ADATA 50B", "저장 형식과 동일", "100자 hex (50바이트)"],
                ["COLOR 1~7", "솔루션 색상 규칙", "평균값 기반 정상 표시"],
                ["TIME-OUT", "손 미접촉 응답", "손을 떼면 반드시 발생"],
            ],
            "h2_57": "5-7. 자주 발생하는 문제",
            "t57_h": ["증상", "원인 / 조치"],
            "t57": [
                ["COM 포트 없음", "USB 미연결, 드라이버 미설치, 다른 PC 포트"],
                ["포트 사용 중", "AuraCom/다른 앱 종료 후 재시도"],
                ["응답 0바이트", "DTR/RTS, 배선, USB-UART, 전원 확인"],
                ["TIME-OUT만 반복", "양손 접촉 불량, 손판 커넥터 확인"],
                ["체크섬 FAIL", "펌웨어/통신 오류, 노이즈, 보드 재확인"],
                ["글자 깨짐(설치)", "v1.0.1 이상 설치 파일 사용 (다국어 UTF-8)"],
            ],
            "h2_58": "5-8. 자동 검수 항목 (T1~T8)",
            "t58_h": ["번호", "테스트", "기대 결과"],
            "t58": [
                ["T1", "COM 포트 개방", "9600 8N1, DTR/RTS ON"],
                ["T2", "Rff 명령 에코", "Rff 에코 수신"],
                ["T3", "양손 접촉 측정", "hex 10줄 + AURA v1.0>>"],
                ["T4", "손 미접촉", "TIME-OUT + AURA v1.0>>"],
                ["T5", "체크섬 검증", "10줄 모두 OK"],
                ["T6", "ADATA 변환", "50바이트 구조 일치"],
                ["T7", "솔루션 호환", "평균 → COLOR 1~7"],
                ["T8", "USB 전원", "9V 없이 USB만으로 동작"],
            ],
            "p58": "필수 통과: T1, T2, T3, T5, T6, T7. T4·T8은 신규 USB 보드 기준으로 함께 확인합니다.",
            "h2_59": "5-9. 제출물 (개발사 → 발주처)",
            "b59": [
                "AuraSensorTestTool 리포트 txt (전체 검수 PASS)",
                "원시 로그가 포함된 리포트 (프로그램이 함께 저장)",
                "(권장) TIME-OUT 측정 로그 또는 화면 캡처",
                "(권장) 사용 COM 포트명, USB 칩 종류, 보드 버전/시리얼",
            ],
            "h1_6": "6. 제공하지 못하는 정보",
            "t6_h": ["항목", "상태", "비고"],
            "t6": [
                ["회로도/BOM", "없음", "실물 보드 사진·실물 제공"],
                ["펌웨어 소스", "없음", "AT89C52 Lock 가능성"],
                ["전체 명령어 목록", "미확인", "Rff만 확인"],
                ["5핀 핀맵", "3-8절 제공", "초기설계 기준·실물로 재확인"],
                ["AURIC/AuraCom 본체", "비제공", "검수는 AuraSensorTestTool 사용"],
            ],
            "h1_7": "7. 데이터 줄 형식 상세 (개발사용)",
            "p7": "한 줄 = 28자 hex (ASCII). 예: 0000003A004F0079005C00370095",
            "t7_h": ["위치", "길이", "의미", "예시"],
            "t7": [
                ["0~3", "4 hex", "샘플 번호 (0000~0009)", "0000"],
                ["4~7", "4 hex", "채널0 값 (16bit, 하위바이트 사용)", "003A"],
                ["8~11", "4 hex", "채널1", "004F"],
                ["12~15", "4 hex", "채널2", "0079"],
                ["16~19", "4 hex", "채널3", "005C"],
                ["20~23", "4 hex", "채널4", "0037"],
                ["24~27", "4 hex", "체크섬", "0095"],
            ],
            "p7a": "ADATA 패킹: 샘플0[ch0..ch4] + 샘플1[ch0..ch4] + ... + 샘플9[ch0..ch4]",
            "p7b": "각 채널은 16bit 값의 하위 1바이트만 사용 (예: 0x003A → 0x3A)",
        },
        "en": {
            "header": f"AURIC Sensor Hardware Development Request v{VERSION}",
            "cover_title": f"AURIC Sensor Hardware\nDevelopment Request v{VERSION}",
            "cover_sub": "AuraCom-compatible sensor board redesign\n(5V USB · Serial · Test tool · Protocol)",
            "cover_meta": f"Version: {VERSION}\nDate: {DATE}\nAuthor: AURIC Team\nLanguages: Korean / English / Chinese",
            "h1_1": "1. Purpose",
            "p1": (
                "This document summarizes information and requirements for hardware vendors "
                "to redesign the AuraCom aura measurement sensor. "
                "No original schematics or firmware source are available; content is based on "
                "physical reverse engineering and PC serial captures."
            ),
            "h1_2": "2. Development goal (one line)",
            "p2": (
                "Keep the same measurement protocol (command, response, data format) as the legacy "
                "AuraCom sensor, while modernizing power and PC connection: replace 9V adapter + RS-232 "
                "with a single 5V USB cable (Type-A or Type-C) for power and communication."
            ),
            "h2_21": "2-1. Legacy vs new (target)",
            "t21_h": ["Item", "Legacy board", "New board (target)"],
            "t21": [
                ["Power", "9V external adapter", "5V USB bus power"],
                ["PC link", "RS-232 + USB-Serial adapter", "USB Type-A or Type-C one cable"],
                ["Signaling", "RS-232 (MAX232, ±12V)", "USB virtual COM (CDC / USB-UART)"],
                ["Protocol", "9600 8N1, Rff, 10 hex lines", "Same (application layer)"],
                ["PC software", "AuraCom / AURIC", "Same + USB COM support"],
            ],
            "p2_note": "※ Important: only the electrical interface changes. Command, checksum, and ADATA format must stay identical.",
            "h1_3": "3. Information we provide",
            "h2_31": "3-1. Command (PC → sensor)",
            "t31_h": ["Item", "Content"],
            "t31": [
                ["Measure command", "Rff\\r (bytes: 52 66 66 0D)"],
                ["Mode", "Trigger-response (no free-run stream)"],
                ["Known commands", "Only Rff confirmed"],
            ],
            "h2_32": "3-2. Response data (sensor → PC)",
            "p32": "Protocol measured on the legacy board. New USB boards must match this format.",
            "t32_h": ["Item", "Content"],
            "t32": [
                ["Serial settings", "9600 bps, 8N1, DTR=ON, RTS=ON"],
                ["Legacy levels", "RS-232 (MAX232, ±12V); needs USB-Serial adapter"],
                ["New levels", "USB virtual COM (CDC or CP2102/CH340/FTDI etc.)"],
                ["Normal sequence", "echo Rff\\r\\n → ~1.5s wait → 10 hex lines → AURA v1.0>>"],
                ["Line length", "28 ASCII hex chars + \\r\\n"],
                ["Line layout", "sample index(4) + 5 channels(4 each) + checksum(4)"],
                ["Checksum", "(ch0+ch1+ch2+ch3+ch4) & 0xFF as 4 hex digits"],
                ["Samples", "10 lines"],
                ["Channels", "5"],
                ["ADATA", "50 bytes = 10 samples × 5 channels, sample-major, low byte"],
                ["Banner", "AURA v1.0>>"],
                ["Error", "TIME-OUT (no both-hand contact)"],
                ["Duration", "About 5~8 seconds"],
            ],
            "h2_33": "3-3. Sample response (10 lines)",
            "p33a": "Full capture: hardware/samples/serial_capture_example.txt",
            "p33b": "10 lines only: hardware/samples/measure_response_10lines.txt",
            "h2_34": "3-4. Legacy board reference (physical)",
            "t34_h": ["Item", "Content"],
            "t34": [
                ["PCB", "AURACOM Rev.03"],
                ["MCU", "AT89C52 (Flash 8KB)"],
                ["ADC", "ADC0809"],
                ["Serial", "MAX232 (RS-232)"],
                ["Power", "9V external adapter"],
                ["SRAM", "32KB"],
                ["Clock", "4MHz"],
                ["Connectors", "LEFT/RIGHT 5-pin plates, POWER/Tx/Rx"],
                ["Verified PC link", "Prolific PL2303GT USB-Serial + RS-232 cable"],
            ],
            "h2_35": "3-5. Sample data (attached)",
            "t35_h": ["File", "Description"],
            "t35": [
                ["samples/serial_capture_example.txt", "Full TX/RX example"],
                ["samples/measure_response_10lines.txt", "Normal 10 hex lines"],
                ["samples/protocol_sample.adata", "ADATA 50B from those lines"],
                ["samples/J000119_00000010~12.adata", "3 real ADATA files"],
                ["samples/session_reference.txt", "Session/color reference"],
            ],
            "h2_36": "3-6. Color check reference (PC software)",
            "p36": "PC maps ADATA mean to color. Approximate bands:",
            "t36_h": ["Mean", "Color"],
            "t36": [
                ["< 42", "Red"], ["42 ~ 62", "Orange"], ["62 ~ 66", "Yellow"],
                ["66 ~ 97", "Green"], ["97 ~ 113", "Blue"], ["113 ~ 136", "Indigo"], [">= 136", "Violet"],
            ],
            "p36n": "※ Exact thresholds are PC-side. Sensor only needs stable 5-channel values.",
            "h2_37": "3-7. Physical items & test tool",
            "b37": [
                "Working legacy sensor set (unit + L/R plates + cables)",
                "9V adapter + RS-232 USB adapter (Prolific class, for reference)",
                "Spare board if needed for analysis",
                "Test installer: AURIC_AuraSensorTestTool_Setup_v1.0.1.exe (see section 5)",
                "Usage / screen / delivery: section 5 of this document",
            ],

            "h2_38": "3-8. Hand electrodes, sensing locations, channels & front-end (Required)",
            "p38": (
                "When both hands rest on the LEFT/RIGHT plates, palm/finger electrodes contact the skin. "
                "Electrode groups are wired into five analog channels (IN0~IN4 / AD_IN0~AD_IN4) into the ADC. "
                "The mapping below matches the early AuraCom design (Test JIG / input stage) lineage. "
                "New boards must preserve which hand/pad feeds which channel for PC software compatibility. "
                "Re-verify pinout and resistor values on the physical sample before delivery."
            ),
            "h3_38a": "3-8-1. Sensing principle (hand <-> channel)",
            "b38a": [
                "Plates include Vcc (drive) electrodes and sense (output) electrodes",
                "Hand contact creates a skin-resistance path → divider/filter → ADC input",
                "Five channels sampled together, 10 times → 10 hex lines → ADATA 50 bytes",
                "Both hands required for a valid measure; otherwise TIME-OUT",
            ],
            "h3_38b": "3-8-2. LEFT / RIGHT electrode numbers",
            "p38b": "Electrode numbers from early design/schematic. Match silk and wiring on the hand plates.",
            "t38b_h": ["Plate", "Electrode #", "Location (design)", "Role"],
            "t38b": [
                ["LEFT (CON6)", "1, 2, 3", "Palm/finger group", "Vcc feed (①②③)"],
                ["LEFT (CON6)", "4", "Left pad", "Sense → IN0"],
                ["LEFT (CON6)", "5", "Left pad", "Group (see wiring)"],
                ["LEFT (CON6)", "6", "Left pad", "Sense → IN1"],
                ["LEFT (CON6)", "7, 8", "Left pads", "Sense → IN4"],
                ["LEFT (CON6)", "9", "Left pad", "Sense → IN3"],
                ["RIGHT (CON5)", "10, 11, 12", "Right upper group", "Sense → IN2"],
            ],
            "h3_38c": "3-8-3. Channel (IN / AD_IN) <-> electrode <-> connector",
            "t38c_h": ["Channel", "ADC", "Primary electrodes", "Connector (fail guide)", "Note"],
            "t38c": [
                ["IN0 / ch0", "AD_IN0", "LEFT #4", "CON6 Pin 3 (el. 4·5)", "Protocol ch0"],
                ["IN1 / ch1", "AD_IN1", "LEFT #6", "CON6 Pin 4", "Protocol ch1"],
                ["IN2 / ch2", "AD_IN2", "RIGHT #10·11·12", "CON5 Pin 5", "Protocol ch2"],
                ["IN3 / ch3", "AD_IN3", "LEFT #9", "CON6 Pin 1", "Protocol ch3"],
                ["IN4 / ch4", "AD_IN4", "LEFT #7·8", "CON6 Pin 2", "Protocol ch4"],
                ["Vcc", "-", "LEFT ①②③ (#1·2·3)", "CON6 Pin 5", "Power feed"],
            ],
            "p38c": (
                "※ Protocol hex line order ch0~ch4 must match ADATA/PC. "
                "Swapping pads/channels breaks color and Balance."
            ),
            "h3_38d": "3-8-4. Analog front-end (per channel)",
            "b38d": [
                "Electrode → divider → PN2907 (or equiv. PNP) · 1N4148 · LC (~47uH) filter",
                "Same structure ×5 → ADC0809 (or equiv.) IN0~IN4",
                "Prefer separate Analog/Digital VCC and GND (as original)",
                "Electrode material (original): stainless SUS304",
                "Example divider values (early doc): ~150k / 182 / 285k / 464k / 125k — verify on hardware",
            ],
            "h3_38e": "3-8-5. Test JIG target values (reference)",
            "p38e": "Early Set Test JIG targets (assume Vcc=5V). For calibration / JIG design.",
            "t38e_h": ["AD input", "Divider summary", "V (approx)", "Dec (approx)", "Hex"],
            "t38e": [
                ["AD_IN2", "Heq85.22k + 285k", "3.849 V", "197", "C5~C6"],
                ["AD_IN1", "R6=200k + 182k", "2.382 V", "122", "79~7A"],
                ["AD_IN0", "Heq114.89k + 150k", "2.831 V", "145", "90~91"],
                ["AD_IN4", "Heq114.89k + 125k", "2.605 V", "133", "85~86"],
                ["AD_IN3", "R9=330k + 464k", "2.921 V", "150", "95~96"],
            ],
            "p38n": (
                "※ Mapping and numbers come from early design/JIG docs. "
                "If the sample board differs by even one pin, the sample board wins—update this document."
            ),
            "fig38a": "Figure: Hand electrode & channel map (LEFT/RIGHT)",
            "fig38b": "Figure: Analog front-end one channel (×5 identical)",
            "fig38c": "Photo: Real top plate contact areas and electrode groups",
            "fig38d": "Photo: Real bottom side board, wiring, and LEFT/RIGHT entry",
            "h1_4": "4. Development requirements",
            "h2_41": "4-1. Power & connection (Must)",
            "b41": [
                "Replace 9V external power with 5V USB bus power",
                "USB connector: Type-A or Type-C (vendor proposal, then freeze)",
                "One USB cable for both power and communication",
                "No separate RS-232 or 9V adapters required",
                "Stable on typical PC USB port (500mA); overcurrent protection if needed",
            ],
            "h2_42": "4-2. Serial over USB (Must)",
            "b42": [
                "Remove RS-232 (MAX232); use USB virtual COM",
                "Visible as COM port in Windows (e.g. COM3, COM7)",
                "Recommended: USB CDC or proven UART chips (CP2102/CH340/FTDI)",
                "DTR and RTS required (legacy sensor needs DTR/RTS ON)",
                "Protocol unchanged: 9600 8N1, Rff, 10 hex lines",
                "AURIC will select USB COM for measure",
            ],
            "h2_43": "4-3. Protocol compatibility (Must)",
            "b43": [
                "Respond to Rff with DTR/RTS ON at 9600 8N1",
                "Both hands: 10 hex lines + AURA v1.0>>",
                "No hands: TIME-OUT",
                "Per-line checksum rules",
                "ADATA 50-byte layout compatible with existing PC software",
                "Keep LEFT/RIGHT plate connectors (5-pin preferred reusable)",
            ],
            "h2_44": "4-4. Should",
            "b44": [
                "Measure time about 5~8 seconds",
                "If Type-C: orientation-safe cable, ESD protection",
                "Compatible with both AuraCom and AURIC",
                "Provide serial test logs on USB power at delivery",
                "Clear PC-side status if cable/power is insufficient",
            ],
            "h2_45": "4-5. Items to confirm with vendor",
            "b45": [
                "Final Type-A vs Type-C choice",
                "USB-UART chip with verified DTR/RTS",
                "5V rail design (MCU + ADC + plates)",
                "LEFT/RIGHT 5-pin map (unknown → reverse on sample)",
                "5-channel to electrode mapping",
                "Analog front-end (amp/filter)",
                "MCU/ADC selection (AT89C52 clone not required)",
            ],
            "h1_5": "5. Test tool AuraSensorTestTool",
            "p5": (
                "We do not provide the full AURIC/AuraCom application to hardware vendors. "
                "Instead we provide AuraSensorTestTool, which validates the sensor protocol only. "
                "A PASS in this tool means the same board must work with the same data in AuraCom and AURIC."
            ),
            "t5_h": ["Item", "Content"],
            "t5": [
                ["Installer", "AURIC_AuraSensorTestTool_Setup_v1.0.1.exe"],
                ["Runtime", ".NET included (no separate install)"],
                ["Installer language", "Korean / English / Chinese"],
                ["App language", "Korean / English / Chinese (toolbar)"],
                ["OS", "Windows 10 / 11"],
            ],
            "h2_51": "5-1. What the tool does",
            "t51_h": ["Feature", "Description"],
            "t51": [
                ["Measure (Rff)", "One measure: raw log + numbers"],
                ["Run Full Test", "Auto T1~T8 → PASS/FAIL"],
                ["Parse Log File", "Offline serial capture analysis"],
                ["Save Report", "Result txt (vendor → buyer)"],
            ],
            "h2_52": "5-2. Screen layout",
            "b52": [
                "Top: language, COM, DTR/RTS, Measure/Full Test/Parse/Save",
                "Status: progress and overall PASS/FAIL",
                "Raw log: PC <-> sensor text",
                "Sample grid: 10×5 hex + checksum OK/FAIL",
                "Test grid: T1~T8 PASS/FAIL details",
                "Bottom: ADATA 50B hex, mean, COLOR(1~7)",
            ],
            "p52": "No aura image — data only.",
            "h2_53": "5-3. Relation to AuraCom / AURIC",
            "p53": "Same protocol as AuraCom and AURIC receive from the sensor.",
            "t53_h": ["Step", "Tool", "Check"],
            "t53": [
                ["Step 1", "AuraSensorTestTool", "PASS (protocol / ADATA / COLOR)"],
                ["Step 2", "AuraCom (legacy)", "Measure OK on same board"],
                ["Step 3", "AURIC (new)", "Same ADATA / mean / COLOR"],
            ],
            "p53n": "Matching ADATA hex, mean, and COLOR across step 3 means hardware compatibility is done.",
            "h2_54": "5-4. Installation",
            "b54": [
                "1. Run AURIC_AuraSensorTestTool_Setup_v1.0.1.exe",
                "2. Choose installer language (Korean / English / Chinese)",
                "3. Read info page → Next → confirm path → Install",
                "4. Launch from Start Menu or desktop",
                "5. Uninstall via Windows Settings → Apps",
            ],
            "h2_55": "5-5. How to test (step by step)",
            "h3_a": "A. Prepare",
            "ba": [
                "Connect board to PC via USB (new: 5V USB / legacy ref: RS-232 adapter)",
                "Close AuraCom and any app using the same COM port",
                "Confirm COM appears in Device Manager",
            ],
            "h3_b": "B. Normal measure (required)",
            "bb": [
                "1. Start app and choose language",
                "2. Select COM port (Refresh to update list)",
                "3. Keep DTR and RTS checked (default ON)",
                "4. Place both hands on LEFT/RIGHT plates",
                "5. Click Run Full Test → OK on guide dialog",
                "6. Wait 5~8s (log shows Rff echo, 10 hex lines, AURA v1.0>>)",
                "7. Confirm overall PASS",
                "8. Save Report as txt and send to buyer",
            ],
            "h3_c": "C. TIME-OUT check (recommended)",
            "bc": [
                "1. Remove both hands from plates",
                "2. Measure (Rff) or Run Full Test",
                "3. Confirm TIME-OUT and AURA v1.0>>",
                "4. Place hands again and confirm normal measure",
            ],
            "h3_d": "D. Quick measure only",
            "bd": [
                "Measure (Rff): single shot without full T1~T8 table",
                "For debug only. Delivery acceptance uses Run Full Test",
            ],
            "h3_e": "E. Parse log file",
            "be": [
                "Use Parse Log File for .txt/.log captures without hardware",
                "Validates hex, checksum, ADATA, COLOR offline",
            ],
            "h2_56": "5-6. How to read results",
            "t56_h": ["UI item", "Meaning", "Pass criteria"],
            "t56": [
                ["Overall PASS", "Required items passed", "Delivery acceptance"],
                ["Overall FAIL", "Some items failed", "Fix FAIL rows in table"],
                ["Checksum OK", "Line data valid", "All 10 lines OK"],
                ["ADATA 50B", "Same storage format", "100 hex chars (50 bytes)"],
                ["COLOR 1~7", "Solution color rule", "Shown from mean"],
                ["TIME-OUT", "No-hand response", "Must occur without hands"],
            ],
            "h2_57": "5-7. Common issues",
            "t57_h": ["Symptom", "Cause / action"],
            "t57": [
                ["No COM port", "USB unplugged, missing driver, wrong PC"],
                ["Port in use", "Close AuraCom/other apps"],
                ["0-byte response", "Check DTR/RTS, wiring, USB-UART, power"],
                ["Only TIME-OUT", "Poor hand contact / plate connectors"],
                ["Checksum FAIL", "Firmware/comm error, noise, recheck board"],
                ["Garbled installer text", "Use installer v1.0.1+ (UTF-8 multilingual)"],
            ],
            "h2_58": "5-8. Auto tests (T1~T8)",
            "t58_h": ["ID", "Test", "Expected"],
            "t58": [
                ["T1", "Open COM", "9600 8N1, DTR/RTS ON"],
                ["T2", "Rff echo", "Rff echo received"],
                ["T3", "Both-hands measure", "10 hex lines + AURA v1.0>>"],
                ["T4", "No hands", "TIME-OUT + AURA v1.0>>"],
                ["T5", "Checksum", "All 10 lines OK"],
                ["T6", "ADATA", "50-byte layout match"],
                ["T7", "Solution compat", "Mean → COLOR 1~7"],
                ["T8", "USB power", "Works without 9V adapter"],
            ],
            "p58": "Required: T1, T2, T3, T5, T6, T7. Also verify T4 and T8 for new USB boards.",
            "h2_59": "5-9. Deliverables (vendor → buyer)",
            "b59": [
                "AuraSensorTestTool report txt (Full Test PASS)",
                "Report including raw log",
                "(Recommended) TIME-OUT log or screenshot",
                "(Recommended) COM name, USB chip, board revision/serial",
            ],
            "h1_6": "6. Information we cannot provide",
            "t6_h": ["Item", "Status", "Note"],
            "t6": [
                ["Schematic/BOM", "None", "Photos + physical sample"],
                ["Firmware source", "None", "AT89C52 may be locked"],
                ["Full command list", "Unknown", "Only Rff confirmed"],
                ["5-pin map", "See §3-8", "Early design; re-verify on sample"],
                ["AURIC/AuraCom app", "Not provided", "Use AuraSensorTestTool"],
            ],
            "h1_7": "7. Data line format (for developers)",
            "p7": "One line = 28 hex chars (ASCII). Example: 0000003A004F0079005C00370095",
            "t7_h": ["Pos", "Len", "Meaning", "Example"],
            "t7": [
                ["0~3", "4 hex", "Sample index (0000~0009)", "0000"],
                ["4~7", "4 hex", "Ch0 (16-bit, low byte used)", "003A"],
                ["8~11", "4 hex", "Ch1", "004F"],
                ["12~15", "4 hex", "Ch2", "0079"],
                ["16~19", "4 hex", "Ch3", "005C"],
                ["20~23", "4 hex", "Ch4", "0037"],
                ["24~27", "4 hex", "Checksum", "0095"],
            ],
            "p7a": "ADATA packing: sample0[ch0..ch4] + sample1[ch0..ch4] + ... + sample9[ch0..ch4]",
            "p7b": "Each channel uses low byte of 16-bit value (e.g. 0x003A → 0x3A)",
        },
        "zh": {
            "header": f"AURIC 传感器硬件开发请求书 v{VERSION}",
            "cover_title": f"AURIC 传感器硬件\n开发请求书 v{VERSION}",
            "cover_sub": "兼容 AuraCom 的传感器板重新开发\n(5V USB · 串口 · 检测工具 · 通信规格)",
            "cover_meta": f"文档版本：{VERSION}\n日期：{DATE}\n编写：AURIC 开发团队\n语言：韩语 / English / 中文",
            "h1_1": "1. 文档目的",
            "p1": (
                "本文档面向硬件开发商，整理重新开发 AuraCom 光环测量传感器所需的信息与要求。"
                "无原始原理图与固件源码，内容基于实物逆向与 PC 串口抓包。"
            ),
            "h1_2": "2. 开发目标（一句话）",
            "p2": (
                "保持与现有 AuraCom 传感器相同的测量协议（命令、响应、数据格式），"
                "同时现代化电源与 PC 连接：以 5V USB（Type-A 或 Type-C）单线缆"
                "同时供电与通信，替代 9V 适配器 + RS-232。"
            ),
            "h2_21": "2-1. 现有 vs 新建（目标）",
            "t21_h": ["项目", "现有板", "新建板（目标）"],
            "t21": [
                ["电源", "9V 外部适配器", "5V USB 总线供电"],
                ["PC 连接", "RS-232 + USB 转串口", "USB Type-A 或 Type-C 一线"],
                ["电平", "RS-232 (MAX232, ±12V)", "USB 虚拟 COM（CDC/USB-UART）"],
                ["协议", "9600 8N1, Rff, 10 行 hex", "相同（应用层兼容）"],
                ["PC 软件", "AuraCom / AURIC", "相同 + 支持 USB COM"],
            ],
            "p2_note": "※ 重要：变化的是电气接口；命令、校验和、ADATA 结构必须保持不变。",
            "h1_3": "3. 我方提供的信息",
            "h2_31": "3-1. 通信命令（PC → 传感器）",
            "t31_h": ["项目", "内容"],
            "t31": [
                ["测量命令", "Rff\\r（字节：52 66 66 0D）"],
                ["方式", "触发-响应（非自动流）"],
                ["已确认命令", "仅确认 Rff"],
            ],
            "h2_32": "3-2. 数据通信值（传感器 → PC）",
            "p32": "以下为现有板实测协议。新建 USB 板必须完全兼容。",
            "t32_h": ["项目", "内容"],
            "t32": [
                ["串口设置", "9600 bps, 8N1, DTR=ON, RTS=ON"],
                ["现有电平", "RS-232（MAX232, ±12V），需 USB 转串口"],
                ["新建电平", "USB 虚拟 COM（CDC 或 CP2102/CH340/FTDI 等）"],
                ["正常顺序", "回显 Rff\\r\\n → 约 1.5 秒 → 10 行 hex → AURA v1.0>>"],
                ["行长度", "28 字符 ASCII hex + \\r\\n"],
                ["行结构", "采样号(4) + 5 通道(各4) + 校验和(4)"],
                ["校验和", "(ch0+ch1+ch2+ch3+ch4) & 0xFF，低字节以 4 位 hex 表示"],
                ["采样数", "10 行"],
                ["通道数", "5"],
                ["ADATA", "50 字节 = 10 采样 × 5 通道，采样优先，取低字节"],
                ["固件标识", "AURA v1.0>>"],
                ["错误响应", "TIME-OUT（未双手接触）"],
                ["测量时间", "约 5~8 秒"],
            ],
            "h2_33": "3-3. 响应示例（10 行）",
            "p33a": "完整抓包：hardware/samples/serial_capture_example.txt",
            "p33b": "仅 10 行：hardware/samples/measure_response_10lines.txt",
            "h2_34": "3-4. 现有板参考规格（实物）",
            "t34_h": ["项目", "内容"],
            "t34": [
                ["PCB", "AURACOM Rev.03"],
                ["MCU", "AT89C52（Flash 8KB）"],
                ["ADC", "ADC0809"],
                ["串口", "MAX232（RS-232）"],
                ["电源", "9V 外部适配器"],
                ["SRAM", "32KB"],
                ["时钟", "4MHz"],
                ["外部连接", "LEFT/RIGHT 5 针手板，POWER/Tx/Rx"],
                ["PC 连接确认", "Prolific PL2303GT USB 转串口 + RS-232 线"],
            ],
            "h2_35": "3-5. 实测样本数据（附件）",
            "t35_h": ["文件", "说明"],
            "t35": [
                ["samples/serial_capture_example.txt", "完整收发示例"],
                ["samples/measure_response_10lines.txt", "正常测量 10 行 hex"],
                ["samples/protocol_sample.adata", "由上述 10 行生成的 ADATA 50B"],
                ["samples/J000119_00000010~12.adata", "3 份实测 ADATA"],
                ["samples/session_reference.txt", "会话/颜色参考"],
            ],
            "h2_36": "3-6. 颜色检测参考（PC 软件）",
            "p36": "PC 根据 ADATA 平均值映射颜色。大致区间：",
            "t36_h": ["平均值", "颜色"],
            "t36": [
                ["低于 42", "Red"], ["42 ~ 62", "Orange"], ["62 ~ 66", "Yellow"],
                ["66 ~ 97", "Green"], ["97 ~ 113", "Blue"], ["113 ~ 136", "Indigo"], ["136 及以上", "Violet"],
            ],
            "p36n": "※ 精确阈值由 PC 软件负责。传感器只需提供稳定的 5 通道测量值。",
            "h2_37": "3-7. 实物与检测工具",
            "b37": [
                "可运行的现有传感器一套（主机 + 左右手板 + 线缆）",
                "9V 适配器 + RS-232 USB 适配器（Prolific 类，参考用）",
                "必要时提供备用板（电路分析）",
                "检测程序安装包：AURIC_AuraSensorTestTool_Setup_v1.0.1.exe（见第 5 章）",
                "用法、界面、提交说明：见本文第 5 章",
            ],

            "h2_38": "3-8. 手部电极、测量位置、通道与前端电路（必须）",
            "p38": (
                "双手放在 LEFT/RIGHT 手板上时，掌/指电极接触皮肤。"
                "电极分组接入 5 路模拟通道（IN0~IN4 / AD_IN0~AD_IN4）进入 ADC。"
                "下列映射与早期 AuraCom 设计（Test JIG / 输入级）属同一体系。"
                "新板必须保持「哪只手/哪个焊盘 → 哪个通道」，否则 PC 软件不兼容。"
                "交付前请用实物样机复核引脚与电阻值。"
            ),
            "h3_38a": "3-8-1. 测量原理（手 <-> 通道）",
            "b38a": [
                "手板同时布置 Vcc（激励）电极与测量（输出）电极",
                "手部接触形成皮肤电阻通路 → 分压/滤波 → ADC 输入",
                "5 通道同时采样 10 次 → 10 行 hex → ADATA 50 字节",
                "需双手接触才正常测量，否则 TIME-OUT",
            ],
            "h3_38b": "3-8-2. 左手(LEFT) / 右手(RIGHT) 电极编号",
            "p38b": "早期设计/原理图电极编号。请与手板丝印、布线对照。",
            "t38b_h": ["手板", "电极编号", "位置（设计）", "作用"],
            "t38b": [
                ["LEFT (CON6)", "1, 2, 3", "掌/指侧组", "Vcc 引入(①②③)"],
                ["LEFT (CON6)", "4", "左手焊盘", "测量 → IN0"],
                ["LEFT (CON6)", "5", "左手焊盘", "组（见布线）"],
                ["LEFT (CON6)", "6", "左手焊盘", "测量 → IN1"],
                ["LEFT (CON6)", "7, 8", "左手焊盘", "测量 → IN4"],
                ["LEFT (CON6)", "9", "左手焊盘", "测量 → IN3"],
                ["RIGHT (CON5)", "10, 11, 12", "右手上部电极组", "测量 → IN2"],
            ],
            "h3_38c": "3-8-3. 通道(IN / AD_IN) <-> 电极 <-> 连接器",
            "t38c_h": ["通道", "ADC", "主要电极", "连接器（Fail 参考）", "备注"],
            "t38c": [
                ["IN0 / ch0", "AD_IN0", "LEFT #4", "CON6 Pin 3（电极 4·5）", "协议通道0"],
                ["IN1 / ch1", "AD_IN1", "LEFT #6", "CON6 Pin 4", "协议通道1"],
                ["IN2 / ch2", "AD_IN2", "RIGHT #10·11·12", "CON5 Pin 5", "协议通道2"],
                ["IN3 / ch3", "AD_IN3", "LEFT #9", "CON6 Pin 1", "协议通道3"],
                ["IN4 / ch4", "AD_IN4", "LEFT #7·8", "CON6 Pin 2", "协议通道4"],
                ["Vcc", "-", "LEFT ①②③（#1·2·3）", "CON6 Pin 5", "电源引入"],
            ],
            "p38c": (
                "※ 协议 hex 行中通道0~4顺序必须与 ADATA/PC 一致。"
                "交换焊盘/通道会导致颜色与 Balance 错误。"
            ),
            "h3_38d": "3-8-4. 输入级电路（每通道结构）",
            "b38d": [
                "手电极 → 分压 → PN2907（或等效 PNP）· 1N4148 · LC（约 47uH）滤波",
                "5 通道同结构 → ADC0809（或等效）IN0~IN4",
                "建议分离模拟/数字 VCC 与 GND（与原设计一致）",
                "电极材质（原设计）：不锈钢 SUS304",
                "分压示例（早期文档）：约 150k / 182 / 285k / 464k / 125k — 需实物验证",
            ],
            "h3_38e": "3-8-5. Test JIG 目标值（检测参考）",
            "p38e": "早期 Set Test JIG 测量值（假设 Vcc=5V）。用于校准/JIG 设计参考。",
            "t38e_h": ["AD输入", "分压摘要", "电压(约)", "十进制(约)", "十六进制"],
            "t38e": [
                ["AD_IN2", "Heq85.22k + 285k", "3.849 V", "197", "C5~C6"],
                ["AD_IN1", "R6=200k + 182k", "2.382 V", "122", "79~7A"],
                ["AD_IN0", "Heq114.89k + 150k", "2.831 V", "145", "90~91"],
                ["AD_IN4", "Heq114.89k + 125k", "2.605 V", "133", "85~86"],
                ["AD_IN3", "R9=330k + 464k", "2.921 V", "150", "95~96"],
            ],
            "p38n": (
                "※ 以上映射与数值依据早期设计/JIG 文档。"
                "若实物样机有任何引脚差异，以实物为准，并请反馈以便修订本文档。"
            ),
            "fig38a": "图：手部电极与通道映射（LEFT/RIGHT）",
            "fig38b": "图：模拟输入级单通道（5 通道同结构）",
            "fig38c": "照片：实物上板的手接触位置与电极组",
            "fig38d": "照片：实物下板的主板、布线与 LEFT/RIGHT 连接",
            "h1_4": "4. 开发要求",
            "h2_41": "4-1. 电源与连接变更（必须）",
            "b41": [
                "9V 外部电源 → 改为 5V USB 总线供电",
                "USB 接口：Type-A 或 Type-C（开发商建议后确定）",
                "一根 USB 线同时供电与通信",
                "不再需要独立 RS-232 / 9V 适配器",
                "在普通 PC USB（500mA）下稳定；必要时过流保护",
            ],
            "h2_42": "4-2. 串口（USB 通信）变更（必须）",
            "b42": [
                "去除 RS-232（MAX232），采用 USB 虚拟 COM",
                "在 Windows 中识别为 COM 端口（如 COM3、COM7）",
                "推荐：USB CDC 或成熟 USB-UART（CP2102/CH340/FTDI）",
                "必须支持 DTR、RTS（现有传感器在 DTR/RTS ON 时才正常）",
                "协议不变：9600 8N1，Rff，10 行 hex",
                "AURIC 将通过 USB COM 进行测量",
            ],
            "h2_43": "4-3. 测量协议兼容（必须）",
            "b43": [
                "在 9600 8N1、DTR/RTS ON 下正常响应 Rff",
                "双手接触：输出 10 行 hex + AURA v1.0>>",
                "未接触：输出 TIME-OUT",
                "遵守每行校验和规则",
                "ADATA 50 字节结构兼容现有 PC 软件",
                "保持 LEFT/RIGHT 手板连接器（5 针，可复用现有手板更佳）",
            ],
            "h2_44": "4-4. 建议要求（Should）",
            "b44": [
                "测量时间约 5~8 秒",
                "若采用 Type-C：正反插、ESD 保护",
                "同时兼容 AuraCom 与 AURIC",
                "交付时提供 USB 供电下的串口测试日志",
                "线缆未接/供电不足时，PC 侧状态清晰",
            ],
            "h2_45": "4-5. 需与开发商共同确认",
            "b45": [
                "最终 Type-A / Type-C 选型",
                "确认支持 DTR/RTS 的 USB-UART 芯片",
                "5V 电源轨设计（MCU + ADC + 手板）",
                "LEFT/RIGHT 5 针脚定义（见 3-8 节，请用实物复核）",
                "保持 5 通道与电极映射（禁止改变通道顺序）",
                "模拟前端（放大/滤波）",
                "MCU/ADC 选型（无需复制 AT89C52，功能对等即可）",
            ],
            "h1_5": "5. 检测工具 AuraSensorTestTool",
            "p5": (
                "不向硬件开发商提供 AURIC / AuraCom 完整软件。"
                "改为提供仅验证传感器协议的专用工具 AuraSensorTestTool。"
                "本工具检测通过（PASS）后，同一硬件应在 AuraCom（旧）与 AURIC（新）中以相同数据正常工作。"
            ),
            "t5_h": ["项目", "内容"],
            "t5": [
                ["安装文件", "AURIC_AuraSensorTestTool_Setup_v1.0.1.exe"],
                ["运行库", "已包含 .NET（无需另行安装）"],
                ["安装语言", "韩语 / English / 中文（安装开始时选择）"],
                ["程序语言", "韩语 / English / 中文（界面顶部切换）"],
                ["支持系统", "Windows 10 / 11"],
            ],
            "h2_51": "5-1. 本程序功能",
            "t51_h": ["功能", "说明"],
            "t51": [
                ["测量 (Rff)", "单次测量：原始日志 + 数值"],
                ["运行完整检测", "自动 T1~T8 → PASS/FAIL"],
                ["解析日志文件", "离线分析串口抓包"],
                ["保存报告", "检测结果 txt（开发商 → 委托方）"],
            ],
            "h2_52": "5-2. 界面构成",
            "b52": [
                "顶部：语言、COM、DTR/RTS、测量/检测/解析/保存",
                "状态栏：进度与综合 PASS/FAIL",
                "原始日志：PC - 传感器收发文本",
                "采样表：10×5 hex + 校验和 OK/FAIL",
                "检测表：T1~T8 各项 PASS/FAIL 与说明",
                "底部：ADATA 50 字节 hex、平均值、COLOR(1~7)",
            ],
            "p52": "无光环图像，仅显示数据。",
            "h2_53": "5-3. 与 AuraCom / AURIC 的关系",
            "p53": "本工具使用与 AuraCom、AURIC 接收相同的传感器协议。",
            "t53_h": ["步骤", "工具", "确认内容"],
            "t53": [
                ["第 1 步", "AuraSensorTestTool", "PASS（协议·ADATA·COLOR）"],
                ["第 2 步", "AuraCom（旧）", "同一板测量完成与颜色显示"],
                ["第 3 步", "AURIC（新）", "相同 ADATA·平均值·COLOR"],
            ],
            "p53n": "第 3 步中 ADATA hex、平均值、COLOR 一致即表示硬件兼容完成。",
            "h2_54": "5-4. 安装方法",
            "b54": [
                "1. 运行 AURIC_AuraSensorTestTool_Setup_v1.0.1.exe",
                "2. 选择安装语言（韩语 / English / 中文）",
                "3. 阅读信息页 → 下一步 → 确认路径 → 安装",
                "4. 从开始菜单或桌面启动",
                "5. 可通过 Windows 设置 → 应用卸载",
            ],
            "h2_55": "5-5. 测试使用方法（分步）",
            "h3_a": "A. 准备",
            "ba": [
                "用 USB 将传感器板接到 PC（新建：5V USB / 旧板参考：RS-232 适配器）",
                "关闭 AuraCom 等占用同一 COM 的程序",
                "在设备管理器中确认 COM 端口已识别",
            ],
            "h3_b": "B. 正常测量检测（必须）",
            "bb": [
                "1. 启动程序并选择语言",
                "2. 选择 COM 端口（可刷新列表）",
                "3. 保持 DTR、RTS 勾选（默认 ON）",
                "4. 双手放在 LEFT/RIGHT 手板上",
                "5. 点击「运行完整检测」→ 在提示中确认",
                "6. 等待约 5~8 秒（日志出现 Rff 回显、10 行 hex、AURA v1.0>>）",
                "7. 确认综合结果为 PASS",
                "8. 「保存报告」生成 txt 并提交委托方",
            ],
            "h3_c": "C. TIME-OUT 检测（建议）",
            "bc": [
                "1. 双手完全离开手板",
                "2. 「测量 (Rff)」或「运行完整检测」",
                "3. 确认出现 TIME-OUT 与 AURA v1.0>>",
                "4. 再放上双手确认可正常测量",
            ],
            "h3_d": "D. 仅快速测量",
            "bd": [
                "「测量 (Rff)」：不做完整 T1~T8 表，仅看一次结果",
                "开发调试用；交付验收请用「运行完整检测」",
            ],
            "h3_e": "E. 解析日志文件",
            "be": [
                "有串口抓包（.txt/.log）时可用「解析日志文件」离线验证",
                "无需实机即可检查 hex、校验和、ADATA、COLOR",
            ],
            "h2_56": "5-6. 如何阅读结果",
            "t56_h": ["界面项", "含义", "合格标准"],
            "t56": [
                ["综合 PASS", "必检项通过", "交付验收通过"],
                ["综合 FAIL", "部分项失败", "按表中 FAIL 原因修正"],
                ["校验和 OK", "各行数据有效", "10 行全部 OK"],
                ["ADATA 50B", "与存储格式相同", "100 个 hex 字符（50 字节）"],
                ["COLOR 1~7", "方案颜色规则", "由平均值正常显示"],
                ["TIME-OUT", "未接触响应", "移开双手必须出现"],
            ],
            "h2_57": "5-7. 常见问题",
            "t57_h": ["现象", "原因 / 处理"],
            "t57": [
                ["无 COM 端口", "未接 USB、缺驱动、接错电脑"],
                ["端口占用", "关闭 AuraCom/其他程序后重试"],
                ["响应 0 字节", "检查 DTR/RTS、接线、USB-UART、电源"],
                ["只有 TIME-OUT", "双手接触不良、手板连接器"],
                ["校验和 FAIL", "固件/通信错误、噪声、复查板卡"],
                ["安装文字乱码", "使用 v1.0.1 及以上安装包（多语言 UTF-8）"],
            ],
            "h2_58": "5-8. 自动检测项（T1~T8）",
            "t58_h": ["编号", "测试", "期望结果"],
            "t58": [
                ["T1", "打开 COM", "9600 8N1, DTR/RTS ON"],
                ["T2", "Rff 回显", "收到 Rff 回显"],
                ["T3", "双手接触测量", "10 行 hex + AURA v1.0>>"],
                ["T4", "未接触", "TIME-OUT + AURA v1.0>>"],
                ["T5", "校验和", "10 行全部 OK"],
                ["T6", "ADATA", "50 字节结构一致"],
                ["T7", "方案兼容", "平均值 → COLOR 1~7"],
                ["T8", "USB 供电", "无需 9V 仅 USB 可工作"],
            ],
            "p58": "必须通过：T1、T2、T3、T5、T6、T7。新建 USB 板同时确认 T4、T8。",
            "h2_59": "5-9. 提交物（开发商 → 委托方）",
            "b59": [
                "AuraSensorTestTool 报告 txt（完整检测 PASS）",
                "含原始日志的报告",
                "（建议）TIME-OUT 日志或截图",
                "（建议）COM 名称、USB 芯片、板卡版本/序列号",
            ],
            "h1_6": "6. 无法提供的信息",
            "t6_h": ["项目", "状态", "备注"],
            "t6": [
                ["原理图/BOM", "无", "提供照片与实物"],
                ["固件源码", "无", "AT89C52 可能已加锁"],
                ["完整命令列表", "未知", "仅确认 Rff"],
                ["5 针脚定义", "见 3-8 节", "早期设计；请用实物复核"],
                ["AURIC/AuraCom 本体", "不提供", "请用 AuraSensorTestTool 检测"],
            ],
            "h1_7": "7. 数据行格式详解（开发用）",
            "p7": "一行 = 28 个 hex 字符（ASCII）。例：0000003A004F0079005C00370095",
            "t7_h": ["位置", "长度", "含义", "示例"],
            "t7": [
                ["0~3", "4 hex", "采样号（0000~0009）", "0000"],
                ["4~7", "4 hex", "通道0（16 位，用低字节）", "003A"],
                ["8~11", "4 hex", "通道1", "004F"],
                ["12~15", "4 hex", "通道2", "0079"],
                ["16~19", "4 hex", "通道3", "005C"],
                ["20~23", "4 hex", "通道4", "0037"],
                ["24~27", "4 hex", "校验和", "0095"],
            ],
            "p7a": "ADATA 打包：采样0[ch0..ch4] + 采样1[ch0..ch4] + ... + 采样9[ch0..ch4]",
            "p7b": "每个通道取 16 位值的低字节（例：0x003A → 0x3A）",
        },
    }
    return data[lang]


class Doc(FPDF):
    def __init__(self, lang: str, header_title: str):
        super().__init__(orientation="P", unit="mm", format="A4")
        self.lang = lang
        self.header_title = header_title
        self.fn = "Body"
        self.fnb = "BodyB"
        self.set_auto_page_break(auto=True, margin=15)

    def header(self):
        if self.page_no() == 1:
            return
        self.set_font(self.fn, "", 8)
        self.set_text_color(120, 120, 120)
        self.cell(0, 6, self.header_title, align="R", new_x="LMARGIN", new_y="NEXT")
        self.ln(1)

    def footer(self):
        self.set_y(-12)
        self.set_font(self.fn, "", 8)
        self.set_text_color(120, 120, 120)
        self.cell(0, 8, f"- {self.page_no()} -", align="C")

    def h1(self, text: str):
        self.ln(4)
        self.set_x(self.l_margin)
        self.set_font(self.fnb, "", 16)
        self.set_text_color(20, 60, 100)
        self.multi_cell(0, 9, text)
        self.ln(2)

    def h2(self, text: str):
        self.ln(3)
        self.set_x(self.l_margin)
        self.set_font(self.fnb, "", 12)
        self.set_text_color(30, 80, 120)
        self.multi_cell(0, 7, text)
        self.ln(1)

    def h3(self, text: str):
        self.ln(2)
        self.set_x(self.l_margin)
        self.set_font(self.fnb, "", 10)
        self.set_text_color(40, 40, 40)
        self.multi_cell(0, 6, text)

    def p(self, text: str):
        self.set_x(self.l_margin)
        self.set_font(self.fn, "", 10)
        self.set_text_color(30, 30, 30)
        self.multi_cell(0, 6, text)
        self.ln(1)

    def bullet(self, text: str):
        self.set_x(self.l_margin)
        self.set_font(self.fn, "", 10)
        self.set_text_color(30, 30, 30)
        self.multi_cell(0, 6, f"  - {text}")

    def code(self, text: str):
        self.set_x(self.l_margin)
        self.set_font(self.fn, "", 9)
        self.set_fill_color(245, 245, 245)
        self.set_text_color(20, 20, 20)
        for line in text.split("\n"):
            self.set_x(self.l_margin)
            self.cell(0, 5, "  " + line, new_x="LMARGIN", new_y="NEXT", fill=True)
        self.ln(2)

    def table(self, headers: list[str], rows: list[list[str]], widths: list[float] | None = None):
        self.set_x(self.l_margin)
        if widths is None:
            w = 190 / len(headers)
            widths = [w] * len(headers)
        self.set_font(self.fnb, "", 9)
        self.set_fill_color(230, 240, 250)
        self.set_text_color(20, 20, 20)
        for i, h in enumerate(headers):
            self.cell(widths[i], 7, h, border=1, fill=True)
        self.ln()
        self.set_font(self.fn, "", 9)
        for row in rows:
            if self.get_y() > 265:
                self.add_page()
            x0 = self.get_x()
            y0 = self.get_y()
            line_counts = []
            for j, cell in enumerate(row):
                self.set_xy(x0 + sum(widths[:j]), y0)
                line_counts.append(
                    len(self.multi_cell(widths[j], 5, cell, border=0, dry_run=True, output="LINES"))
                )
            row_h = max(line_counts) * 5
            if y0 + row_h > 280:
                self.add_page()
                x0 = self.get_x()
                y0 = self.get_y()
            for j, cell in enumerate(row):
                x = x0 + sum(widths[:j])
                self.rect(x, y0, widths[j], row_h)
                self.set_xy(x + 1, y0 + 1)
                self.multi_cell(widths[j] - 2, 5, cell)
            self.set_xy(x0, y0 + row_h)
        self.ln(2)
        self.set_x(self.l_margin)



def add_fig(pdf: Doc, filename: str, caption: str, max_h: float = 95):
    path = ROOT / "design_figs" / filename
    if not path.exists():
        pdf.p(f"[{caption} — figure file missing: {filename}]")
        return
    from PIL import Image as PILImage
    usable = pdf.w - pdf.l_margin - pdf.r_margin
    with PILImage.open(path) as im:
        iw, ih = im.size
    aspect = ih / float(iw)
    w = usable
    h = w * aspect
    if h > max_h:
        h = max_h
        w = h / aspect
    if pdf.get_y() + h + 12 > pdf.h - 15:
        pdf.add_page()
    x = pdf.l_margin + (usable - w) / 2
    pdf.image(str(path), x=x, y=pdf.get_y(), w=w, h=h)
    pdf.set_y(pdf.get_y() + h + 1)
    pdf.set_font(pdf.fn, "", 8)
    pdf.set_text_color(90, 90, 90)
    pdf.set_x(pdf.l_margin)
    pdf.multi_cell(0, 5, caption, align="C")
    pdf.ln(1)


def build_one(lang: str) -> Path:
    s = S(lang)
    font_r, font_b, fam_r, fam_b, out_name = LANG_CFG[lang]
    pdf = Doc(lang, s["header"])
    # TTC (YaHei): fpdf2 uses face index 0 by default
    pdf.add_font(fam_r, "", fname=str(font_r))
    pdf.add_font(fam_b, "", fname=str(font_b))
    pdf.fn, pdf.fnb = fam_r, fam_b

    pdf.add_page()
    pdf.ln(25)
    pdf.set_font(pdf.fnb, "", 22)
    pdf.set_text_color(20, 60, 100)
    pdf.multi_cell(0, 12, s["cover_title"], align="C")
    pdf.ln(8)
    pdf.set_font(pdf.fn, "", 12)
    pdf.set_text_color(60, 60, 60)
    pdf.multi_cell(0, 7, s["cover_sub"], align="C")
    pdf.ln(20)
    pdf.set_font(pdf.fn, "", 10)
    pdf.multi_cell(0, 6, s["cover_meta"], align="C")

    pdf.add_page()
    pdf.h1(s["h1_1"]); pdf.p(s["p1"])
    pdf.h1(s["h1_2"]); pdf.p(s["p2"])
    pdf.h2(s["h2_21"]); pdf.table(s["t21_h"], s["t21"], [35, 75, 80]); pdf.p(s["p2_note"])

    pdf.h1(s["h1_3"])
    pdf.h2(s["h2_31"]); pdf.table(s["t31_h"], s["t31"], [45, 145])
    pdf.h2(s["h2_32"]); pdf.p(s["p32"]); pdf.table(s["t32_h"], s["t32"], [45, 145])
    pdf.h2(s["h2_33"])
    pdf.code(
        "0000003A004F0079005C00370095\n"
        "00010052005D0088005E004800DD\n"
        "000200520060008D005E004F00EC\n"
        "...(10 lines)...\n"
        "00090067005F008E005E00540006\n"
        "AURA v1.0>>"
    )
    pdf.p(s["p33a"]); pdf.p(s["p33b"])
    pdf.h2(s["h2_34"]); pdf.table(s["t34_h"], s["t34"], [45, 145])
    pdf.h2(s["h2_35"]); pdf.table(s["t35_h"], s["t35"], [75, 115])
    pdf.h2(s["h2_36"]); pdf.p(s["p36"]); pdf.table(s["t36_h"], s["t36"], [60, 130]); pdf.p(s["p36n"])
    pdf.h2(s["h2_37"])
    for b in s["b37"]:
        pdf.bullet(b)

    # 3-8 Hand electrodes / channels / front-end
    pdf.add_page()
    pdf.h2(s["h2_38"]); pdf.p(s["p38"])
    pdf.h3(s["h3_38a"])
    for b in s["b38a"]:
        pdf.bullet(b)
    pdf.h3(s["h3_38b"]); pdf.p(s["p38b"])
    pdf.table(s["t38b_h"], s["t38b"], [38, 32, 55, 65])
    add_fig(pdf, "fig_d_hand_map.png", s["fig38a"], max_h=100)
    add_fig(pdf, "fig_photo_top_annotated.png", s["fig38c"], max_h=100)
    pdf.h3(s["h3_38c"])
    pdf.table(s["t38c_h"], s["t38c"], [28, 24, 42, 55, 41])
    pdf.p(s["p38c"])
    pdf.h3(s["h3_38d"])
    for b in s["b38d"]:
        pdf.bullet(b)
    add_fig(pdf, "fig_b_analog_channel.png", s["fig38b"], max_h=95)
    add_fig(pdf, "fig_photo_bottom_annotated.png", s["fig38d"], max_h=100)
    pdf.h3(s["h3_38e"]); pdf.p(s["p38e"])
    pdf.table(s["t38e_h"], s["t38e"], [28, 58, 32, 32, 40])
    pdf.p(s["p38n"])

    pdf.add_page()
    pdf.h1(s["h1_4"])
    pdf.h2(s["h2_41"])
    for b in s["b41"]:
        pdf.bullet(b)
    pdf.h2(s["h2_42"])
    for b in s["b42"]:
        pdf.bullet(b)
    pdf.h2(s["h2_43"])
    for b in s["b43"]:
        pdf.bullet(b)
    pdf.h2(s["h2_44"])
    for b in s["b44"]:
        pdf.bullet(b)
    pdf.h2(s["h2_45"])
    for b in s["b45"]:
        pdf.bullet(b)

    pdf.add_page()
    pdf.h1(s["h1_5"]); pdf.p(s["p5"]); pdf.table(s["t5_h"], s["t5"], [45, 145])
    pdf.h2(s["h2_51"]); pdf.table(s["t51_h"], s["t51"], [50, 140])
    pdf.h2(s["h2_52"])
    for b in s["b52"]:
        pdf.bullet(b)
    pdf.p(s["p52"])
    pdf.h2(s["h2_53"]); pdf.p(s["p53"])
    pdf.code("Rff → 10 hex lines → ADATA 50B → mean → COLOR")
    pdf.table(s["t53_h"], s["t53"], [25, 55, 110]); pdf.p(s["p53n"])
    pdf.h2(s["h2_54"])
    for b in s["b54"]:
        pdf.bullet(b)

    pdf.h2(s["h2_55"])
    pdf.h3(s["h3_a"])
    for b in s["ba"]:
        pdf.bullet(b)
    pdf.h3(s["h3_b"])
    for b in s["bb"]:
        pdf.bullet(b)
    pdf.h3(s["h3_c"])
    for b in s["bc"]:
        pdf.bullet(b)
    pdf.h3(s["h3_d"])
    for b in s["bd"]:
        pdf.bullet(b)
    pdf.h3(s["h3_e"])
    for b in s["be"]:
        pdf.bullet(b)

    pdf.h2(s["h2_56"]); pdf.table(s["t56_h"], s["t56"], [40, 70, 80])
    pdf.h2(s["h2_57"]); pdf.table(s["t57_h"], s["t57"], [45, 145])
    pdf.h2(s["h2_58"]); pdf.table(s["t58_h"], s["t58"], [12, 55, 123]); pdf.p(s["p58"])
    pdf.h2(s["h2_59"])
    for b in s["b59"]:
        pdf.bullet(b)

    pdf.h1(s["h1_6"]); pdf.table(s["t6_h"], s["t6"], [45, 30, 115])
    pdf.h1(s["h1_7"]); pdf.p(s["p7"]); pdf.table(s["t7_h"], s["t7"], [22, 18, 70, 80])
    pdf.p(s["p7a"]); pdf.p(s["p7b"])

    out = ROOT / out_name
    temp = ROOT / f"_temp_{lang}.pdf"
    pdf.output(str(temp))
    try:
        if out.exists():
            out.unlink()
        temp.replace(out)
    except PermissionError:
        alt = ROOT / out_name.replace(".pdf", f"_v{VERSION}.pdf")
        if alt.exists():
            try:
                alt.unlink()
            except PermissionError:
                alt = ROOT / f"_latest_{lang}.pdf"
        temp.replace(alt)
        out = alt
    print("Created PDF for", lang)
    return out


def build():
    # Also keep a default Korean filename for existing workflow
    paths = []
    for lang in ("ko", "en", "zh"):
        paths.append(build_one(lang))
    # Copy Korean as primary default name with version suffix
    ko = ROOT / f"AURIC_하드웨어_개발_요청서_ko_v{VERSION}.pdf"
    main = ROOT / f"AURIC_하드웨어_개발_요청서_v{VERSION}.pdf"
    if ko.exists():
        try:
            if main.exists():
                main.unlink()
            import shutil
            shutil.copy2(ko, main)
            print("Also wrote default Korean PDF")
        except PermissionError:
            print("Could not refresh default Korean PDF (in use)")
    return paths


if __name__ == "__main__":
    build()
