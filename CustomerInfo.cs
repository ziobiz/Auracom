namespace AuraComNext;

/// <summary>
/// 고객 정보. 오라컴 CUSTOMERS 테이블 구조에 맞춤.
/// Personnel: Name, Sex, Birthday, Phone, Mobile, Email, ZipCode, Address.
/// Bio Data: Height, Weight, BloodType. Etc: Note(MEMO).
/// </summary>
public class CustomerInfo
{
    public string Name { get; set; } = "";
    public string Gender { get; set; } = "";           // "남" / "녀"
    public string BirthDate { get; set; } = "";        // yyyy-MM-dd
    public string Phone { get; set; } = "";            // 전화 (예: 02-1234-5678)
    public string Mobile { get; set; } = "";           // 휴대폰 (예: 010-1234-5678)
    public string Email { get; set; } = "";
    public string ZipCode { get; set; } = "";          // 우편번호 (예: 123-456)
    public string Address { get; set; } = "";          // 주소 (시군구 등)
    public string AddressDetail { get; set; } = "";    // 상세 주소
    public string Height { get; set; } = "";          // 키 (cm)
    public string Weight { get; set; } = "";           // 체중 (kg)
    public string BloodType { get; set; } = "";       // 혈액형
    public string Country { get; set; } = "";
    public string Temperament { get; set; } = "";
    public string Note { get; set; } = "";             // MEMO / Etc.
}
