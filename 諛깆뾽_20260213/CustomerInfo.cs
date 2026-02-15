namespace AuraComNext;

/// <summary>
/// 고객 정보 (이름, 성별, 생년월일, 이메일, 국가, 기질, 메모).
/// DB CUSTOMERS 테이블 또는 로컬 설정과 연동합니다.
/// </summary>
public class CustomerInfo
{
    public string Name { get; set; } = "";
    public string Gender { get; set; } = "";           // "남" / "녀"
    public string BirthDate { get; set; } = "";
    public string BirthCalendarType { get; set; } = ""; // "양력" / "음력"
    public string Email { get; set; } = "";
    public string Country { get; set; } = "";
    public string Temperament { get; set; } = "";
    public string Note { get; set; } = "";
}
