using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using ChatHelper.Models;

namespace ChatHelper.Services;

/// <summary>
/// 현재 활성 프로필 기준으로 읽기/쓰기 대상 시트를 결정한다.
/// 프로필 출처(우선순위):
/// 1) GAS(doGet?action=profiles) 에서 내려받는 승인된/개인 프로필 목록
/// 2) .env 에 등록된 PROFILE_<키>_NAME (있을 경우, 허용된 경우만)
/// 3) 사용자가 직접 추가한 로컬/개인 프로필 (config.json)
/// ※ 초기 기본 동작 시 승인된 시트도 없고 본인이 추가한 시트도 없으면 Active 가 null 이 되어
///   반드시 사용할 스프레드시트를 추가하거나 관리자에게 구독/추가 요청을 해야 동작한다.
/// </summary>
public static class DataSourceResolver
{
    public const string DefaultProfileName = "시트 미선택 (추가/구독 필요)";
    public const string DefaultTemplateTab = "채팅템플릿";
    public const string DefaultGlossaryTab = "용어집";
    public const string DefaultAiRulesTab = "톤앤매너";

    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    private static readonly string[] BuiltInAdminIds = { "admin", "taerin", "master", "manager" };

    public static ConfigManager? Config { get; set; }
    public static List<DataSourceProfile> RemoteProfiles { get; private set; } = new();
    public static List<CatalogSheetItem> CatalogProfiles { get; private set; } = new();
    public static List<SheetSubscriptionRequest> MyRequests { get; private set; } = new();
    public static bool IsCurrentUserAdmin { get; private set; } = false;

    private static string _allowedProfilesRaw = string.Empty;

    /// <summary>로그인한 계정의 허용 프로필 문자열 설정 (비어 있으면 미구독/미승인 상태로 취급)</summary>
    public static void SetAllowedProfiles(string? allowedProfiles, string? userId = null, string? plan = null)
    {
        _allowedProfilesRaw = allowedProfiles?.Trim() ?? string.Empty;
        string uid = (userId ?? Config?.Config.CurrentUserId ?? "").Trim();
        bool isAdminId = BuiltInAdminIds.Any(a => string.Equals(a, uid, StringComparison.OrdinalIgnoreCase));
        bool isAdminPlan = !string.IsNullOrWhiteSpace(plan) &&
                           (plan.Contains("admin", StringComparison.OrdinalIgnoreCase) || plan.Contains("관리자"));
        IsCurrentUserAdmin = isAdminId || isAdminPlan;
    }

    public static bool IsProfileAllowed(string? profileName)
    {
        if (string.IsNullOrWhiteSpace(profileName)) return false;

        // 1) 본인이 추가한 클라우드 개인 시트 또는 로컬 PC 시트는 항상 허용
        if (RemoteProfiles.Any(r => r.IsPersonal && string.Equals(r.Name, profileName, StringComparison.OrdinalIgnoreCase)))
            return true;
        if (Config?.Config.DataSourceProfiles.Any(u => string.Equals(u.Name, profileName, StringComparison.OrdinalIgnoreCase)) == true)
            return true;

        // 2) 관리자는 전체 허용
        if (IsCurrentUserAdmin) return true;

        // 3) GAS 서버(action=profiles 또는 catalog)에서 이미 APPROVED 상태로 내려준 시트는 허용
        if (CatalogProfiles.Any(c =>
                string.Equals(c.Name, profileName, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(c.Status, "APPROVED", StringComparison.OrdinalIgnoreCase)))
            return true;

        // 4) 사용자 시트의 allowed_profiles 컬럼 검사 (비어 있으면 기본 미허용 -> 반드시 구독 승인 또는 시트 추가 필요!)
        if (string.IsNullOrWhiteSpace(_allowedProfilesRaw)) return false;
        if (_allowedProfilesRaw.Equals("NONE", StringComparison.OrdinalIgnoreCase) ||
            _allowedProfilesRaw == "-" || _allowedProfilesRaw == "미지정")
            return false;
        if (_allowedProfilesRaw.Equals("ALL", StringComparison.OrdinalIgnoreCase) ||
            _allowedProfilesRaw == "*" || _allowedProfilesRaw == "전체")
            return true;

        var tokens = _allowedProfilesRaw.Split(new[] { ',', ';', '/', '|' }, StringSplitOptions.RemoveEmptyEntries);
        return tokens.Any(t => string.Equals(t.Trim(), profileName.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>현재 유저가 사용할 수 있는(승인된 공용 시트 또는 본인이 추가한 시트) 시트가 최소 1개라도 있는지 여부</summary>
    public static bool HasAnyAccessibleSheet => GetAllProfiles().Count > 0;

    /// <summary>활성 프로필이 바뀌었거나 수정되어 재동기화가 필요할 때 발생.</summary>
    public static event Action? ProfileChanged;

    public static void RaiseChanged() => ProfileChanged?.Invoke();

    /// <summary>GAS ?action=profiles &amp; ?action=catalog 에서 승인된 프로필과 구독 카탈로그를 함께 받아온다.</summary>
    public static async Task<bool> RefreshRemoteProfilesAsync(CancellationToken ct = default)
    {
        string webhook = WebhookUrl;
        if (string.IsNullOrWhiteSpace(webhook)) return false;

        // 카탈로그(관리자가 아는 시트 목록 + 구독 상태) 먼저 갱신
        await RefreshCatalogAsync(ct);

        try
        {
            string sep = webhook.Contains('?') ? "&" : "?";
            string uid = Config?.Config.CurrentUserId?.Trim() ?? "";
            string uidQuery = string.IsNullOrEmpty(uid) ? "" : $"&userId={Uri.EscapeDataString(uid)}";
            string json = await HttpService.ExternalClient.GetStringAsync(
                $"{webhook}{sep}action=profiles&token={Uri.EscapeDataString(ApiToken)}{uidQuery}", ct);
            if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith("[")) return false;

            var list = JsonSerializer.Deserialize<List<DataSourceProfile>>(json, JsonOpts);
            if (list == null) return false;

            // 구버전 GAS(v4)가 배포되어 있을 때도 클라이언트 측 구독 권한 필터(IsProfileAllowed)로 이중 검증
            RemoteProfiles = list
                .Where(p => !string.IsNullOrWhiteSpace(p.Name) && !string.IsNullOrWhiteSpace(ExtractId(p.SpreadsheetUrl)))
                .Where(p => p.IsPersonal || IsProfileAllowed(p.Name))
                .ToList();
            return true;
        }
        catch (Exception ex)
        {
            AppLogger.Warn("DataSourceResolver", "GAS 프로필 목록 조회 실패 (기존 설정 사용)", ex);
            return false;
        }
    }

    /// <summary>채팅도우미 중앙 시트의 '프로필목록' 탭에 등록된 구독 가능 시트 목록 및 내 승인 상태를 조회한다.</summary>
    public static async Task<bool> RefreshCatalogAsync(CancellationToken ct = default)
    {
        string webhook = WebhookUrl;
        if (string.IsNullOrWhiteSpace(webhook)) return false;

        try
        {
            string sep = webhook.Contains('?') ? "&" : "?";
            string uid = Config?.Config.CurrentUserId?.Trim() ?? "";
            string uidQuery = string.IsNullOrEmpty(uid) ? "" : $"&userId={Uri.EscapeDataString(uid)}";
            string json = await HttpService.ExternalClient.GetStringAsync(
                $"{webhook}{sep}action=catalog&token={Uri.EscapeDataString(ApiToken)}{uidQuery}", ct);

            if (!string.IsNullOrWhiteSpace(json) && json.TrimStart().StartsWith("{"))
            {
                var dto = JsonSerializer.Deserialize<CatalogResponseDto>(json, JsonOpts);
                if (dto != null)
                {
                    CatalogProfiles = dto.Catalog ?? new List<CatalogSheetItem>();
                    MyRequests = dto.MyRequests ?? new List<SheetSubscriptionRequest>();
                    bool isAdminId = BuiltInAdminIds.Any(a => string.Equals(a, uid, StringComparison.OrdinalIgnoreCase));
                    IsCurrentUserAdmin = dto.IsAdmin || isAdminId;
                    return true;
                }
            }
        }
        catch (Exception ex)
        {
            AppLogger.Warn("DataSourceResolver", "GAS 프로필목록 카탈로그 조회 실패", ex);
        }

        return false;
    }

    private const string DefaultGoogleChatAdminWebhookUrl =
        "https://chat.googleapis.com/v1/spaces/AAQABYgjAgo/messages?key=AIzaSyDdI0hCZtE6vySjMm-WEfRq3CPzqKqqsHI&token=j8yWijKgsKUYf0gVWkxs_KdA3OBngKBQoNr2hWxc1GM";

    /// <summary>
    /// GAS가 아직 구버전이거나 GAS 측 웹훅이 실패했을 때도 관리자에게 Google Chat 알림이 100% 도착하도록 직접 전송한다.
    /// </summary>
    private static async Task<bool> SendDirectGoogleChatWebhookAsync(
        string userId,
        string profileName,
        string spreadsheetUrl,
        string templateTab,
        string requestType,
        string memo)
    {
        try
        {
            string chatUrl = EnvService.Get("ADMIN_WEBHOOK_URL");
            if (string.IsNullOrWhiteSpace(chatUrl))
                chatUrl = DefaultGoogleChatAdminWebhookUrl;

            bool isSub = string.Equals(requestType, "SUBSCRIBE", StringComparison.OrdinalIgnoreCase);
            string title = $"📢 [ChatGENIE] 스프레드시트 {(isSub ? "구독 승인 요청" : "신규 시트 추가 요청")}";
            string text =
                $"*{title}*\n" +
                $"• 요청자 ID: `{userId}`\n" +
                $"• 요청 구분: {(isSub ? "공용 시트 구독 신청" : "새 템플릿 시트 등록 신청")}\n" +
                $"• 시트 이름: *{profileName}* (탭: {templateTab})\n" +
                (!string.IsNullOrWhiteSpace(spreadsheetUrl) ? $"• 시트 주소: {spreadsheetUrl}\n" : "") +
                (!string.IsNullOrWhiteSpace(memo) ? $"• 요청 메모: {memo}\n" : "") +
                $"• 요청 시각: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n" +
                "👉 ChatGENIE 앱 [설정 > 업무 시트 관리 > 🛡️ 관리자 승인] 또는 관리 시트에서 승인해 주세요.";

            var payload = new { text };
            var content = new System.Net.Http.StringContent(
                JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");
            var resp = await HttpService.ExternalClient.PostAsync(chatUrl, content);
            return resp.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            AppLogger.Warn("DataSourceResolver", "Google Chat 직접 웹훅 전송 실패", ex);
            return false;
        }
    }

    /// <summary>
    /// 공용 시트 구독 요청 또는 새 스프레드시트 추가 요청을 GAS에 등록하고 관리자에게 웹훅 메시지를 발송한다.
    /// </summary>
    public static async Task<(bool Success, string Message, bool WebhookSent)> RequestSheetSubscriptionAsync(
        string userId,
        string profileName,
        string spreadsheetUrl = "",
        string templateTab = "채팅템플릿",
        string requestType = "SUBSCRIBE",
        string memo = "")
    {
        string webhook = WebhookUrl;
        if (string.IsNullOrWhiteSpace(webhook))
            return (false, "GAS 웹앱 URL이 설정되어 있지 않습니다.", false);
        if (string.IsNullOrWhiteSpace(userId))
            return (false, "로그인된 사용자 아이디가 없습니다.", false);
        if (string.IsNullOrWhiteSpace(profileName))
            return (false, "요청할 시트 이름을 선택하거나 입력해 주세요.", false);

        try
        {
            string cleanUid = userId.Trim();
            string cleanType = requestType.Trim();
            string cleanName = profileName.Trim();
            string cleanUrl = spreadsheetUrl.Trim();
            string cleanTab = string.IsNullOrWhiteSpace(templateTab) ? DefaultTemplateTab : templateTab.Trim();
            string cleanMemo = memo.Trim();

            var payload = new
            {
                action = "request_subscription",
                token = ApiToken,
                userId = cleanUid,
                requestType = cleanType,
                profileName = cleanName,
                spreadsheetUrl = cleanUrl,
                templateTab = cleanTab,
                memo = cleanMemo
            };
            var content = new System.Net.Http.StringContent(
                JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");
            var resp = await HttpService.ExternalClient.PostAsync(webhook, content);
            string body = (await resp.Content.ReadAsStringAsync()).Trim();

            if (resp.IsSuccessStatusCode && body.StartsWith("{"))
            {
                using var doc = JsonDocument.Parse(body);
                bool ok = doc.RootElement.TryGetProperty("ok", out var okProp) && okProp.GetBoolean();
                bool whSent = doc.RootElement.TryGetProperty("webhookSent", out var whProp) && whProp.GetBoolean();
                if (!whSent)
                {
                    // GAS에서 웹훅이 전송되지 않았으면(구버전 GAS 등) 앱에서 직접 Google Chat 웹훅 발송
                    whSent = await SendDirectGoogleChatWebhookAsync(cleanUid, cleanName, cleanUrl, cleanTab, cleanType, cleanMemo);
                }
                string msg = whSent
                    ? "관리자에게 승인 요청 및 구글 챗 웹훅 알림을 전송했습니다!"
                    : (doc.RootElement.TryGetProperty("message", out var msgProp)
                        ? (msgProp.GetString() ?? "요청 완료")
                        : "관리자에게 승인 요청을 보냈습니다.");
                await RefreshRemoteProfilesAsync();
                return (ok, msg, whSent);
            }

            if (resp.IsSuccessStatusCode && body.Equals("OK", StringComparison.OrdinalIgnoreCase))
            {
                bool whSent = await SendDirectGoogleChatWebhookAsync(cleanUid, cleanName, cleanUrl, cleanTab, cleanType, cleanMemo);
                await RefreshRemoteProfilesAsync();
                return (true, whSent ? "관리자에게 승인 요청 및 구글 챗 웹훅 알림을 전송했습니다!" : "관리자에게 승인 요청을 보냈습니다.", whSent);
            }

            return (false, AppLogger.SummarizeResponse(body), false);
        }
        catch (Exception ex)
        {
            return (false, $"요청 전송 오류: {ex.Message}", false);
        }
    }

    /// <summary>관리자에게 즉시 웹훅 메시지(시트 추가 요청/승인 독촉/문의)를 발송한다.</summary>
    public static async Task<(bool Success, string Message)> SendAdminWebhookMessageAsync(
        string userId,
        string profileName,
        string spreadsheetUrl,
        string memo,
        string requestType = "SUBSCRIBE")
    {
        var (ok, msg, _) = await RequestSheetSubscriptionAsync(
            userId,
            string.IsNullOrWhiteSpace(profileName) ? "시트 추가/구독 승인 요청" : profileName,
            spreadsheetUrl,
            DefaultTemplateTab,
            requestType,
            memo);
        return (ok, msg);
    }

    /// <summary>관리자 전용: 대기 중인 시트 구독/추가 승인 요청 목록을 조회한다.</summary>
    public static async Task<List<SheetSubscriptionRequest>> GetPendingRequestsForAdminAsync(string statusFilter = "PENDING")
    {
        string webhook = WebhookUrl;
        if (string.IsNullOrWhiteSpace(webhook)) return new List<SheetSubscriptionRequest>();

        try
        {
            string sep = webhook.Contains('?') ? "&" : "?";
            string json = await HttpService.ExternalClient.GetStringAsync(
                $"{webhook}{sep}action=pending_requests&token={Uri.EscapeDataString(ApiToken)}&status={Uri.EscapeDataString(statusFilter)}");
            if (!string.IsNullOrWhiteSpace(json) && json.TrimStart().StartsWith("["))
            {
                return JsonSerializer.Deserialize<List<SheetSubscriptionRequest>>(json, JsonOpts)
                       ?? new List<SheetSubscriptionRequest>();
            }
        }
        catch (Exception ex)
        {
            AppLogger.Warn("DataSourceResolver", "관리자 승인 대기 목록 조회 실패", ex);
        }
        return new List<SheetSubscriptionRequest>();
    }

    /// <summary>관리자 전용: 특정 사용자의 구독/시트 추가 요청을 원클릭 승인 또는 반려한다.</summary>
    public static async Task<(bool Success, string Message)> ProcessSubscriptionRequestByAdminAsync(
        string adminUserId,
        SheetSubscriptionRequest req,
        bool approve,
        bool registerAsCatalog = false)
    {
        string webhook = WebhookUrl;
        if (string.IsNullOrWhiteSpace(webhook))
            return (false, "GAS 웹앱 URL이 설정되어 있지 않습니다.");

        try
        {
            var payload = new
            {
                action = approve ? "approve_request" : "reject_request",
                token = ApiToken,
                adminUserId = adminUserId.Trim(),
                requestId = req.RequestId,
                targetUserId = req.UserId,
                profileName = req.ProfileName,
                registerAsCatalog
            };
            var content = new System.Net.Http.StringContent(
                JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");
            var resp = await HttpService.ExternalClient.PostAsync(webhook, content);
            string body = (await resp.Content.ReadAsStringAsync()).Trim();
            if (resp.IsSuccessStatusCode && body.Equals("OK", StringComparison.OrdinalIgnoreCase))
            {
                await RefreshRemoteProfilesAsync();
                return (true, approve
                    ? $"✅ '{req.UserId}' 님의 '{req.ProfileName}' 시트 사용을 승인했습니다!"
                    : $"🚫 '{req.UserId}' 님의 '{req.ProfileName}' 요청을 반려했습니다.");
            }
            return (false, AppLogger.SummarizeResponse(body));
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public static List<DataSourceProfile> GetEnvPresets()
    {
        var keys = EnvService.GetAllKeys();
        var ids = keys
            .Select(k => Regex.Match(k, @"^PROFILE_([A-Za-z0-9_]+)_NAME$", RegexOptions.IgnoreCase))
            .Where(m => m.Success)
            .Select(m => m.Groups[1].Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(id => id, StringComparer.OrdinalIgnoreCase);

        var list = new List<DataSourceProfile>();
        foreach (var id in ids)
        {
            string name = EnvService.Get($"PROFILE_{id}_NAME").Trim();
            string url = EnvService.Get($"PROFILE_{id}_SHEET_URL").Trim();
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(ExtractId(url))) continue;

            list.Add(new DataSourceProfile
            {
                Name = name,
                SpreadsheetUrl = url,
                TemplateTab = EnvService.Get($"PROFILE_{id}_TEMPLATE_TAB").Trim(),
                GlossaryTab = EnvService.Get($"PROFILE_{id}_GLOSSARY_TAB").Trim(),
                AiRulesTab = EnvService.Get($"PROFILE_{id}_RULES_TAB").Trim()
            });
        }
        return list;
    }

    /// <summary>GAS 승인 프로필 + .env 프리셋(승인된 것만) + 사용자 추가 프로필 중 현재 계정에 허용된 프로필만 반환.</summary>
    public static List<(DataSourceProfile Profile, string Source)> GetAllProfiles()
    {
        var result = new List<(DataSourceProfile, string)>();
        void AddUnique(IEnumerable<DataSourceProfile> items, string src)
        {
            foreach (var p in items)
            {
                if (!IsProfileAllowed(p.Name)) continue;
                if (!result.Any(x => string.Equals(x.Item1.Name, p.Name, StringComparison.OrdinalIgnoreCase)))
                    result.Add((p, src));
            }
        }

        AddUnique(RemoteProfiles, "GAS");
        AddUnique(GetEnvPresets(), "ENV");
        AddUnique(Config?.Config.DataSourceProfiles ?? new List<DataSourceProfile>(), "USER");
        return result;
    }

    public static DataSourceProfile? Active
    {
        get
        {
            var cfg = Config?.Config;
            var all = GetAllProfiles();
            if (cfg != null && !string.IsNullOrWhiteSpace(cfg.ActiveDataSourceProfile))
            {
                var found = all.FirstOrDefault(x =>
                    string.Equals(x.Profile.Name, cfg.ActiveDataSourceProfile, StringComparison.OrdinalIgnoreCase)).Profile;
                if (found != null && (found.IsLocalOnly || !string.IsNullOrWhiteSpace(ExtractId(found.SpreadsheetUrl)))) return found;
            }

            // 선택된 프로필이 없거나 권한이 없으면 허용된 첫 번째 프로필을 자동 선택 (하나도 없으면 null)
            return all.Count > 0 ? all[0].Profile : null;
        }
    }

    public static string ActiveName => Active?.Name ?? DefaultProfileName;
    public static bool IsActiveLocalOnly =>
        Active != null && (Active.IsLocalOnly || string.IsNullOrWhiteSpace(ExtractId(Active.SpreadsheetUrl)));

    // ---------- 읽기 URL (미승인 시트는 폴백 시트로 넘어가지 않고 빈 문자열 반환) ----------
    public static string TemplateUrl => ResolveReadUrl(Active, p => TabOf(p.TemplateTab, DefaultTemplateTab));
    public static string GlossaryUrl => ResolveReadUrl(Active, p => TabOf(p.GlossaryTab, DefaultGlossaryTab));
    public static string AiRulesUrl => ResolveReadUrl(Active, p => TabOf(p.AiRulesTab, DefaultAiRulesTab));

    private static string ResolveReadUrl(DataSourceProfile? p, Func<DataSourceProfile, string> tabSelector)
    {
        if (p == null) return string.Empty;
        string tab = tabSelector(p);

        bool isRemote = RemoteProfiles.Any(r => string.Equals(r.Name, p.Name, StringComparison.OrdinalIgnoreCase));
        if (isRemote && !string.IsNullOrWhiteSpace(WebhookUrl))
            return BuildGasReadUrl(WebhookUrl, p.SpreadsheetUrl, tab);

        return BuildReadUrl(p.SpreadsheetUrl, tab);
    }

    // ---------- 쓰기 대상 (GAS 로 전달) ----------
    public static string WebhookUrl
    {
        get
        {
            var env = EnvService.Get("SHEET_WRITE_WEBHOOK_URL");
            if (!string.IsNullOrWhiteSpace(env) && !env.Contains("YOUR_DEPLOYMENT_ID", StringComparison.OrdinalIgnoreCase))
                return env.Trim();
            var cfg = Config?.Config.SheetUploadUrl?.Trim();
            if (!string.IsNullOrWhiteSpace(cfg)) return cfg;
            return Constants.AppConstants.DefaultGasWebhookUrl;
        }
    }

    public static string ApiToken
    {
        get
        {
            var env = EnvService.Get("GAS_API_TOKEN");
            return !string.IsNullOrWhiteSpace(env) ? env.Trim() : Constants.AppConstants.DefaultGasApiToken;
        }
    }

    public static string SpreadsheetUrl => Active?.SpreadsheetUrl.Trim() ?? "";
    public static string TemplateSheetName => Active is { } p ? TabOf(p.TemplateTab, DefaultTemplateTab) : "";
    public static string GlossarySheetName => Active is { } p ? TabOf(p.GlossaryTab, DefaultGlossaryTab) : DefaultGlossaryTab;

    /// <summary>프로필별 로컬 캐시 파일 경로를 반환한다. (기본 프로필은 기존 경로 유지)</summary>
    public static string GetScopedCachePath(string baseFilePath)
    {
        string profileName = Config?.Config.ActiveDataSourceProfile?.Trim() ?? "";
        if (string.IsNullOrEmpty(profileName)) return baseFilePath;

        string safe = Regex.Replace(profileName, @"[\\/:*?""<>|\s]+", "_").Trim('_');
        if (string.IsNullOrEmpty(safe)) return baseFilePath;

        string dir = Path.GetDirectoryName(baseFilePath) ?? "";
        string stem = Path.GetFileNameWithoutExtension(baseFilePath);
        string ext = Path.GetExtension(baseFilePath);
        return Path.Combine(dir, $"{stem}_{safe}{ext}");
    }

    private static string TabOf(string? tab, string fallback) => string.IsNullOrWhiteSpace(tab) ? fallback : tab.Trim();

    public static string ExtractId(string? url)
    {
        var m = Regex.Match(url ?? "", @"/spreadsheets/d/([A-Za-z0-9_-]+)");
        return m.Success && m.Groups[1].Value != "e" ? m.Groups[1].Value : "";
    }

    public static string BuildGasReadUrl(string webhookUrl, string spreadsheetUrl, string tabName)
    {
        string sep = webhookUrl.Contains('?') ? "&" : "?";
        string uid = Config?.Config.CurrentUserId?.Trim() ?? "";
        string uidQuery = string.IsNullOrEmpty(uid) ? "" : $"&userId={Uri.EscapeDataString(uid)}";
        return $"{webhookUrl}{sep}action=read&token={Uri.EscapeDataString(ApiToken)}{uidQuery}&spreadsheetUrl={Uri.EscapeDataString(spreadsheetUrl)}&sheet={Uri.EscapeDataString(tabName)}";
    }

    public static async Task<(bool Success, string Message)> AddRemoteUserProfileAsync(string userId, DataSourceProfile profile)
    {
        string webhook = WebhookUrl;
        if (string.IsNullOrWhiteSpace(webhook))
            return (false, "GAS 웹앱 URL이 설정되어 있지 않습니다.");
        if (string.IsNullOrWhiteSpace(userId))
            return (false, "로그인된 사용자 아이디가 없습니다.");

        try
        {
            var payload = new
            {
                action = "add_profile",
                token = ApiToken,
                userId = userId.Trim(),
                profileName = profile.Name.Trim(),
                spreadsheetUrl = profile.SpreadsheetUrl.Trim(),
                templateTab = string.IsNullOrWhiteSpace(profile.TemplateTab) ? DefaultTemplateTab : profile.TemplateTab.Trim()
            };
            var content = new System.Net.Http.StringContent(
                JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");
            var resp = await HttpService.ExternalClient.PostAsync(webhook, content);
            string body = (await resp.Content.ReadAsStringAsync()).Trim();
            if (resp.IsSuccessStatusCode && body.Equals("OK", StringComparison.OrdinalIgnoreCase))
            {
                await RefreshRemoteProfilesAsync();
                return (true, "GAS 프로필목록 시트에 저장 완료!");
            }
            return (false, AppLogger.SummarizeResponse(body));
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public static async Task<(bool Success, string Message)> DeleteRemoteUserProfileAsync(string userId, string profileName)
    {
        string webhook = WebhookUrl;
        if (string.IsNullOrWhiteSpace(webhook))
            return (false, "GAS 웹앱 URL이 설정되어 있지 않습니다.");

        try
        {
            var payload = new
            {
                action = "delete_profile",
                token = ApiToken,
                userId = userId.Trim(),
                profileName = profileName.Trim()
            };
            var content = new System.Net.Http.StringContent(
                JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");
            var resp = await HttpService.ExternalClient.PostAsync(webhook, content);
            string body = (await resp.Content.ReadAsStringAsync()).Trim();
            if (resp.IsSuccessStatusCode && body.Equals("OK", StringComparison.OrdinalIgnoreCase))
            {
                await RefreshRemoteProfilesAsync();
                return (true, "GAS 프로필목록에서 삭제 완료!");
            }
            return (false, AppLogger.SummarizeResponse(body));
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public static string BuildGasUsersReadUrl()
    {
        string webhook = WebhookUrl;
        if (string.IsNullOrWhiteSpace(webhook)) return "";
        string sep = webhook.Contains('?') ? "&" : "?";
        return $"{webhook}{sep}action=users&token={Uri.EscapeDataString(ApiToken)}";
    }

    /// <summary>
    /// 번역 방향 설정(Auto / KoToEn / EnToKo)과 원문 텍스트를 바탕으로 (from, to) 언어 코드를 결정합니다.
    /// </summary>
    public static (string From, string To) ResolveTranslationPair(string? direction, string text)
    {
        if (string.Equals(direction, "EnToKo", StringComparison.OrdinalIgnoreCase))
            return ("en", "ko");
        if (string.Equals(direction, "KoToEn", StringComparison.OrdinalIgnoreCase))
            return ("ko", "en");

        // Auto: 원문에 한글(가-힣, 자모)이 포함되어 있으면 한→영, 없으면 영→한
        bool hasHangul = !string.IsNullOrEmpty(text) &&
            text.Any(c => (c >= '\uAC00' && c <= '\uD7A3') || (c >= '\u3131' && c <= '\u318E'));
        return hasHangul ? ("ko", "en") : ("en", "ko");
    }

    /// <summary>GAS 내장 Google 번역(LanguageApp.translate)을 호출해 번역을 수행합니다.</summary>
    public static async Task<string> TranslateViaGasAsync(string text, string from = "ko", string to = "en", CancellationToken ct = default)
    {
        string webhook = WebhookUrl;
        if (string.IsNullOrWhiteSpace(webhook) || string.IsNullOrWhiteSpace(text)) return string.Empty;

        try
        {
            string sep = webhook.Contains('?') ? "&" : "?";
            string url = $"{webhook}{sep}action=translate&token={Uri.EscapeDataString(ApiToken)}&from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}&text={Uri.EscapeDataString(text)}";
            string result = (await HttpService.ExternalClient.GetStringAsync(url, ct)).Trim();
            if (string.IsNullOrWhiteSpace(result) ||
                result.StartsWith("Server error:", StringComparison.OrdinalIgnoreCase) ||
                result.StartsWith("ChatHelper GAS", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }
            return result;
        }
        catch
        {
            return string.Empty;
        }
    }

    public static string BuildReadUrl(string spreadsheetUrl, string tabName) =>
        $"https://docs.google.com/spreadsheets/d/{ExtractId(spreadsheetUrl)}/gviz/tq?tqx=out:csv&headers=1&sheet={Uri.EscapeDataString(tabName)}";
}
