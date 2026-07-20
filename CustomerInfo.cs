namespace AuraComNext;

/// <summary>
/// 고객 정보. 오라컴 CUSTOMERS 테이블 구조에 맞춤.
/// Personnel: Name, Sex, Birthday(+양/음력), Mobile, Email, CountryCode, Address.
/// Bio Data: Height, Weight, BloodType. Etc: Note(MEMO).
/// </summary>
public class CustomerInfo
{
    public string Name { get; set; } = "";
    public string Gender { get; set; } = "";           // "남" / "녀" (DB)
    public string BirthDate { get; set; } = "";        // yyyy-MM-dd
    /// <summary>true = 음력. 미설정·미표기 시 기본값은 양력(false).</summary>
    public bool BirthIsLunar { get; set; } = false;
    public string Phone { get; set; } = "";            // 사용 안 함(일반전화 제거). 하위호환용.
    public string Mobile { get; set; } = "";           // 휴대폰
    public string Email { get; set; } = "";
    /// <summary>ISO 국가코드 (예: KR).</summary>
    public string Country { get; set; } = "";
    /// <summary>우편번호 (한국 zonecode 등). 국가코드와 별도.</summary>
    public string ZipCode { get; set; } = "";
    public string Address { get; set; } = "";
    public string AddressDetail { get; set; } = "";
    public string Height { get; set; } = "";          // cm
    public string Weight { get; set; } = "";           // kg
    public string BloodType { get; set; } = "";
    public string Temperament { get; set; } = "";
    public string Note { get; set; } = "";
}
