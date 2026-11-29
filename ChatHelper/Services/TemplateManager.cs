using System.IO;
using System.Net.Http;
using System.Text;
using ChatHelper.Constants;
using ChatHelper.Models;

namespace ChatHelper.Services;

public class TemplateManager
{
    public static string DefaultTemplateSheetUrl =>
        AppConstants.BuildPublishedCsvUrl(AppConstants.DefaultPublishedSheetId, AppConstants.DefaultTemplateGid);

    private readonly ConfigManager _configManager;
    private readonly HttpClient _httpClient = HttpService.ExternalClient;

    public List<TemplateItem> Templates { get; private set; } = new();
    public event Action? TemplatesSynced;

    public TemplateManager(ConfigManager configManager)
    {
        _configManager = configManager;
        LoadTemplates();
    }

    private string ResolveCachePath()
    {
        var csvPath = _configManager.Config.CsvFilePath;
        if (!Path.IsPathRooted(csvPath))
        {
            csvPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, csvPath);
        }
        return DataSourceResolver.GetScopedCachePath(csvPath);
    }

    public int LoadTemplates()
    {
        var csvPath = ResolveCachePath();

        if (File.Exists(csvPath))
        {
            try
            {
                var csvText = File.ReadAllText(csvPath, Encoding.UTF8);
                return ParseTemplatesFromCsv(csvText);
            }
            catch (Exception ex)
            {
                AppLogger.Warn("TemplateManager", "로컬 템플릿 캐시 로드 에러", ex);
            }
        }

        return Templates.Count;
    }

    public int ParseTemplatesFromCsv(string csvText)
    {
        var list = new List<TemplateItem>();
        try
        {
            var records = ParseCsvRecords(csvText);
            if (records.Count <= 1)
            {
                Templates.Clear();
                return 0;
            }

            var header = records[0];
            int kwIdx = -1, contentKwIdx = -1, titleIdx = -1, contentIdx = -1, catIdx = -1;

            for (int i = 0; i < header.Count; i++)
            {
                var h = header[i].Trim().ToLower();
                if (h == "contentkeyword" || h.Contains("contentkeyword") || h.Contains("content_keyword") || h.Contains("본문키워드") || h.Contains("내용키워드"))
                    contentKwIdx = i;
                else if (h.Contains("keyword") || h.Contains("키워드"))
                    kwIdx = i;
                else if (h.Contains("title") || h.Contains("제목"))
                    titleIdx = i;
                else if (h.Contains("content") || h.Contains("내용"))
                    contentIdx = i;
                else if (h.Contains("category") || h.Contains("카테고리"))
                    catIdx = i;
            }

            for (int i = 1; i < records.Count; i++)
            {
                var cols = records[i];
                if (cols.Count == 0) continue;

                var rawContent = contentIdx >= 0 && contentIdx < cols.Count ? cols[contentIdx] : "";
                // 줄바꿈 이스케이프 문자 치환 및 CRLF 정규화
                rawContent = rawContent.Replace("\\n", "\n").Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n");

                var item = new TemplateItem
                {
                    Keyword = kwIdx >= 0 && kwIdx < cols.Count ? cols[kwIdx].Trim() : "",
                    ContentKeyword = contentKwIdx >= 0 && contentKwIdx < cols.Count ? cols[contentKwIdx].Trim() : "",
                    Title = titleIdx >= 0 && titleIdx < cols.Count ? cols[titleIdx].Trim() : "",
                    Content = rawContent,
                    Category = catIdx >= 0 && catIdx < cols.Count ? cols[catIdx].Trim() : "일반"
                };

                if (string.IsNullOrWhiteSpace(item.Title))
                    item.Title = item.Keyword;

                if (!string.IsNullOrWhiteSpace(item.Keyword) || !string.IsNullOrWhiteSpace(item.Content))
                {
                    list.Add(item);
                }
            }

            Templates = list;
            System.Diagnostics.Debug.WriteLine($"[TemplateManager] {Templates.Count}개 템플릿 파싱 완료");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[TemplateManager] 파싱 에러: {ex.Message}");
        }

        return Templates.Count;
    }

    public void AddTemplate(TemplateItem item)
    {
        Templates.Add(item);
        SaveTemplatesToCsv();
    }

    public void UpdateTemplate(int index, TemplateItem item)
    {
        if (index >= 0 && index < Templates.Count)
        {
            Templates[index] = item;
            SaveTemplatesToCsv();
        }
    }

    public void DeleteTemplate(int index)
    {
        if (index >= 0 && index < Templates.Count)
        {
            Templates.RemoveAt(index);
            SaveTemplatesToCsv();
        }
    }

    private void SaveTemplatesToCsv()
    {
        // 원격/사내 시트는 보안 정책상 디스크에 백업하지 않음.
        // 단, 사용자가 만든 '이 PC 전용 로컬 목록(IsActiveLocalOnly)'만 앱 데이터 폴더에 저장.
        if (!DataSourceResolver.IsActiveLocalOnly) return;
        try
        {
            string path = GetLocalOnlyProfilePath(DataSourceResolver.ActiveName);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var json = System.Text.Json.JsonSerializer.Serialize(Templates, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json, new UTF8Encoding(true));
        }
        catch (Exception ex)
        {
            AppLogger.Warn("TemplateManager", "로컬 전용 목록 저장 실패", ex);
        }
    }

    public static string GetLocalOnlyProfilePath(string profileName)
    {
        string safe = System.Text.RegularExpressions.Regex.Replace(profileName ?? "local", @"[\\/:*?""<>|\s]+", "_").Trim('_');
        if (string.IsNullOrEmpty(safe)) safe = "local";
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ChatHelper",
            $"local_templates_{safe}.json");
    }

    public async Task<(bool Success, string Message)> SyncFromRemoteAsync()
    {
        if (DataSourceResolver.IsActiveLocalOnly)
        {
            Templates.Clear();
            try
            {
                string path = GetLocalOnlyProfilePath(DataSourceResolver.ActiveName);
                if (File.Exists(path))
                {
                    var json = await File.ReadAllTextAsync(path, Encoding.UTF8);
                    var items = System.Text.Json.JsonSerializer.Deserialize<List<TemplateItem>>(json);
                    if (items != null) Templates = items;
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("TemplateManager", "로컬 전용 목록 로드 실패", ex);
            }
            TemplatesSynced?.Invoke();
            return (true, $"내 PC 목록({DataSourceResolver.ActiveName}) {Templates.Count}개 불러옴");
        }

        if (DataSourceResolver.Active == null)
        {
            Templates.Clear();
            TemplatesSynced?.Invoke();
            return (false, "사용할 스프레드시트가 아직 선택/승인되지 않았습니다. [시트 구독 / 추가 요청]에서 사용할 시트를 먼저 추가하거나 관리자에게 구독 승인을 요청해 주세요.");
        }

        var url = DataSourceResolver.TemplateUrl;
        if (string.IsNullOrWhiteSpace(url))
        {
            return (false, "선택된 스프레드시트 주소를 확인할 수 없습니다.");
        }

        for (int attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                var response = await _httpClient.GetStringAsync(url);
                if (string.IsNullOrWhiteSpace(response))
                {
                    return (false, "구글 스프레드시트 응답이 비어있습니다.");
                }

                string trimmedResp = response.TrimStart();
                if (trimmedResp.StartsWith("<", StringComparison.Ordinal) ||
                    trimmedResp.StartsWith("Server error:", StringComparison.OrdinalIgnoreCase) ||
                    trimmedResp.StartsWith("Unauthorized", StringComparison.OrdinalIgnoreCase))
                {
                    return (false, "GAS 웹앱 접근 권한 오류(구글 로그인 페이지 또는 서버 오류 응답) — GAS '액세스: 모든 사용자(Anyone)' 배포 설정을 확인하세요.");
                }

                var count = ParseTemplatesFromCsv(response);
                TemplatesSynced?.Invoke();

                return (true, $"동기화 성공! {count}개 템플릿을 불러왔습니다.");
            }
            catch (Exception ex)
            {
                if (attempt == 2)
                {
                    AppLogger.Warn("TemplateManager", "시트 동기화 실패", ex);
                    return (false, $"동기화 실패: {ex.Message}");
                }
                await Task.Delay(800);
            }
        }

        return (false, "동기화 실패");
    }

    public List<string> GetCategories()
    {
        var cats = Templates
            .Select(t => string.IsNullOrWhiteSpace(t.Category) ? "일반" : t.Category.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c)
            .ToList();

        cats.Insert(0, "전체");
        return cats;
    }

    public List<TemplateItem> Search(string query, string? category = null)
    {
        IEnumerable<TemplateItem> queryable = Templates;

        if (!string.IsNullOrWhiteSpace(category) && category != "전체")
        {
            queryable = queryable.Where(t => string.Equals(t.Category?.Trim(), category.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (string.IsNullOrWhiteSpace(query))
        {
            return queryable.ToList();
        }

        var q = query.Trim().ToLower();
        bool isChoseong = HangulAssembler.IsChoseongQuery(q);
        string qNoSpace = q.Replace(" ", "");

        return queryable.Where(t =>
        {
            if (isChoseong)
            {
                string kwCho = HangulAssembler.ExtractChoseong(t.Keyword).Replace(" ", "").ToLower();
                string ckwCho = HangulAssembler.ExtractChoseong(t.ContentKeyword).Replace(" ", "").ToLower();
                string titleCho = HangulAssembler.ExtractChoseong(t.Title).Replace(" ", "").ToLower();
                if (kwCho.Contains(qNoSpace) || ckwCho.Contains(qNoSpace) || titleCho.Contains(qNoSpace))
                    return true;
            }

            return (!string.IsNullOrEmpty(t.Keyword) && t.Keyword.ToLower().Contains(q)) ||
                   (!string.IsNullOrEmpty(t.ContentKeyword) && t.ContentKeyword.ToLower().Contains(q)) ||
                   (!string.IsNullOrEmpty(t.Title) && t.Title.ToLower().Contains(q)) ||
                   (!string.IsNullOrEmpty(t.Content) && t.Content.ToLower().Contains(q)) ||
                   (!string.IsNullOrEmpty(t.Category) && t.Category.ToLower().Contains(q));
        }).ToList();
    }

    private static string EscapeCsvField(string? value) => CsvHelperService.EscapeField(value);

    public async Task<(bool Success, string Message)> UploadTemplateToRemoteSheetAsync(TemplateItem item, string? note = null)
    {
        if (DataSourceResolver.IsActiveLocalOnly)
        {
            SaveTemplatesToCsv();
            return (true, "이 PC 로컬 목록에 저장 완료!");
        }
        var registrationService = new KeywordRegistrationService(_configManager, _httpClient);
        return await registrationService.RegisterAsync(item);
    }

    public async Task<(bool Success, string Message)> UpdateTemplateOnRemoteSheetAsync(string originalKeyword, TemplateItem item)
    {
        if (DataSourceResolver.IsActiveLocalOnly)
        {
            SaveTemplatesToCsv();
            return (true, "이 PC 로컬 목록에 수정 완료!");
        }
        var registrationService = new KeywordRegistrationService(_configManager, _httpClient);
        return await registrationService.UpdateAsync(originalKeyword, item);
    }

    public async Task<(bool Success, string Message)> DeleteTemplateFromRemoteSheetAsync(string keyword)
    {
        if (DataSourceResolver.IsActiveLocalOnly)
        {
            SaveTemplatesToCsv();
            return (true, "이 PC 로컬 목록에서 삭제 완료!");
        }
        var registrationService = new KeywordRegistrationService(_configManager, _httpClient);
        return await registrationService.DeleteAsync(keyword);
    }

    public List<TemplateItem> FindMatchingCandidates(string rawToken, out int matchedLen)
    {
        matchedLen = 0;
        if (string.IsNullOrWhiteSpace(rawToken))
            return new List<TemplateItem>();

        var token = rawToken.Trim().ToLower();
        int prefixLen = 0;

        // '\dz', '/dz', 또는 문장 중간에 입력된 '\dz', '/dz' 모두 정확히 추출
        int lastSlashIdx = token.LastIndexOfAny(new[] { '\\', '/' });
        var trigger = _configManager.Config.TriggerKey ?? "\\";
        if (lastSlashIdx >= 0)
        {
            token = token[(lastSlashIdx + 1)..];
            prefixLen = 1;
        }
        else if (!string.IsNullOrEmpty(trigger) && token.StartsWith(trigger))
        {
            token = token[trigger.Length..];
            prefixLen = trigger.Length;
        }

        if (string.IsNullOrEmpty(token) || token.Length < 2)
            return new List<TemplateItem>();

        var list = Templates.Where(t =>
            (!string.IsNullOrEmpty(t.Keyword) && t.Keyword.StartsWith(token, StringComparison.OrdinalIgnoreCase)) ||
            t.Title.StartsWith(token, StringComparison.OrdinalIgnoreCase)
        ).ToList();

        if (list.Count > 0)
        {
            // 앞에 입력한 '\' 또는 '/' 기호까지 함께 지워지도록 prefixLen 합산
            matchedLen = token.Length + prefixLen;
        }

        return list;
    }

    public static List<List<string>> ParseCsvRecords(string csvText) =>
        CsvHelperService.ParseRecords(csvText);
}
