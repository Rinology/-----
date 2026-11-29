namespace ChatHelper.Models;

/// <summary>
/// 상황별 데이터 소스 프로필. 스프레드시트 1개(탭 3개)를 가리키며 읽기/쓰기 모두 이 시트를 사용한다.
/// 예) 프로필 "CS상담" / 프로필 "물류"
/// </summary>
public class DataSourceProfile
{
    public string Name { get; set; } = "";

    // 이 프로필의 스프레드시트 주소 (브라우저 주소창의 편집 URL)
    public string SpreadsheetUrl { get; set; } = "";

    // 탭 이름 (비우면 기본 이름 사용)
    public string TemplateTab { get; set; } = "";  // 키워드(채팅템플릿)  기본: 채팅템플릿
    public string GlossaryTab { get; set; } = "";  // 용어집              기본: 용어집
    public string AiRulesTab { get; set; } = "";   // 톤앤매너            기본: 톤앤매너
    public string OwnerId { get; set; } = "";      // GAS 소유자 아이디 (ALL 또는 본인 ID)
    public bool IsPersonal { get; set; } = false;  // 개인 시트 여부
    public bool IsLocalOnly { get; set; } = false; // 구글 시트 없이 이 PC에만 저장하는 로컬 전용 목록
    public bool IsApproved { get; set; } = true;   // 관리자 승인 또는 본인 소유 여부
}

/// <summary>
/// 관리자가 지정해 둔 공용 스프레드시트 카탈로그 항목 (구독 신청용)
/// </summary>
public class CatalogSheetItem
{
    public string Name { get; set; } = "";
    public string SpreadsheetUrl { get; set; } = "";
    public string TemplateTab { get; set; } = "채팅템플릿";
    public string Description { get; set; } = "";
    /// <summary>AVAILABLE (구독 가능), PENDING (승인 대기 중), APPROVED (구독 완료)</summary>
    public string Status { get; set; } = "AVAILABLE";

    public string StatusBadgeText => Status?.ToUpperInvariant() switch
    {
        "APPROVED" => "✅ 구독 중 (승인됨)",
        "PENDING" => "⏳ 관리자 승인 대기 중",
        _ => "📌 구독 신청 가능"
    };

    public bool CanSubscribe => !string.Equals(Status, "APPROVED", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// 사용자의 시트 구독/추가 승인 요청 내역
/// </summary>
public class SheetSubscriptionRequest
{
    public string RequestId { get; set; } = "";
    public string RequestedAt { get; set; } = "";
    public string UserId { get; set; } = "";
    /// <summary>SUBSCRIBE (기존 공용 시트 구독) 또는 CUSTOM_SHEET (새 시트 추가 요청)</summary>
    public string RequestType { get; set; } = "SUBSCRIBE";
    public string ProfileName { get; set; } = "";
    public string SpreadsheetUrl { get; set; } = "";
    public string TemplateTab { get; set; } = "채팅템플릿";
    public string Status { get; set; } = "PENDING";
    public string Memo { get; set; } = "";
    public string ProcessedAt { get; set; } = "";
    public string ProcessedBy { get; set; } = "";

    public string RequestTypeLabel => string.Equals(RequestType, "CUSTOM_SHEET", StringComparison.OrdinalIgnoreCase)
        ? "신규 시트 추가"
        : "공용 시트 구독";

    public string DisplaySummary =>
        $"[{Status}] {UserId} ➔ {ProfileName} ({RequestTypeLabel}) | {RequestedAt}" +
        (string.IsNullOrWhiteSpace(Memo) ? "" : $" | 메모: {Memo}");
}

public class CatalogResponseDto
{
    public string UserId { get; set; } = "";
    public bool IsAdmin { get; set; } = false;
    public List<CatalogSheetItem> Catalog { get; set; } = new();
    public List<SheetSubscriptionRequest> MyRequests { get; set; } = new();
}
