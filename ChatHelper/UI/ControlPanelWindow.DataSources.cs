using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using ChatHelper.Models;
using ChatHelper.Services;

namespace ChatHelper.UI;

// 데이터 소스(업무 프로필) 선택, 공용 시트 구독 신청, 관리자 웹훅 발송 및 관리자 승인 관리
public partial class ControlPanelWindow
{
    public void OpenSheetSubscriptionPanel(bool showOnboardingGuide = false)
    {
        if (PanelUserSheetManager == null) return;
        PanelUserSheetManager.Visibility = Visibility.Visible;
        BtnToggleUserSheetManager.Content = "📌 시트 구독 / 개인 시트 추가 ▴";
        if (TabSheetManager != null)
            TabSheetManager.SelectedIndex = 0;

        if (showOnboardingGuide)
        {
            SetCatalogReqStatus(
                "📢 현재 계정에 연결(승인)된 스프레드시트가 없습니다. 아래 목록에서 사용할 공용 시트를 선택해 [구독 요청]을 보내거나, 본인이 사용할 시트를 추가해 주세요!",
                isError: false,
                isHighlight: true);
        }
    }

    private void BtnToggleUserSheetManager_Click(object sender, RoutedEventArgs e)
    {
        if (PanelUserSheetManager == null) return;
        bool open = PanelUserSheetManager.Visibility != Visibility.Visible;
        PanelUserSheetManager.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        BtnToggleUserSheetManager.Content = open ? "📌 시트 구독 / 개인 시트 추가 ▴" : "📌 시트 구독 / 개인 시트 추가 ▾";
    }

    private void LoadProfiles(string? selectName = null)
    {
        var cfg = _configManager.Config;

        CmbActivePreset.Items.Clear();
        var all = DataSourceResolver.GetAllProfiles();
        if (all.Count == 0)
            CmbActivePreset.Items.Add(DataSourceResolver.DefaultProfileName);
        foreach (var (p, _) in all)
            CmbActivePreset.Items.Add(p.Name);

        string active = !string.IsNullOrWhiteSpace(selectName)
            ? selectName
            : (!string.IsNullOrWhiteSpace(cfg.ActiveDataSourceProfile)
                ? cfg.ActiveDataSourceProfile
                : DataSourceResolver.ActiveName);
        int activeIdx = CmbActivePreset.Items.IndexOf(active);
        CmbActivePreset.SelectedIndex = activeIdx >= 0 ? activeIdx : 0;

        LblActiveProfile.Text = all.Count > 0
            ? $"현재 적용 중: {DataSourceResolver.ActiveName}"
            : "⚠️ 사용할 시트를 구독 요청하거나 추가해 주세요";

        // 사용할 수 있는 시트가 아직 하나도 없으면 자동으로 구독/추가 패널을 펼쳐서 안내
        if (all.Count == 0 && PanelUserSheetManager != null && PanelUserSheetManager.Visibility != Visibility.Visible)
        {
            OpenSheetSubscriptionPanel(showOnboardingGuide: true);
        }

        RefreshUserProfilesList();
        RefreshCatalogAndAdminUi();
    }

    private sealed class UserProfileEntry
    {
        public string Name { get; set; } = "";
        public string DisplayText { get; set; } = "";
        public override string ToString() => DisplayText;
    }

    private void RefreshUserProfilesList()
    {
        if (LstGasUserProfiles != null)
        {
            LstGasUserProfiles.Items.Clear();
            foreach (var p in DataSourceResolver.RemoteProfiles.Where(x => x.IsPersonal))
            {
                LstGasUserProfiles.Items.Add(new UserProfileEntry
                {
                    Name = p.Name,
                    DisplayText = $"[☁️ 내 시트] {p.Name}  ({p.TemplateTab}) — {p.SpreadsheetUrl}"
                });
            }
        }

        if (LstLocalUserProfiles != null)
        {
            LstLocalUserProfiles.Items.Clear();
            foreach (var p in _configManager.Config.DataSourceProfiles)
            {
                LstLocalUserProfiles.Items.Add(new UserProfileEntry
                {
                    Name = p.Name,
                    DisplayText = $"[💻 이 PC 전용] {p.Name}"
                });
            }
        }
    }

    private void RefreshCatalogAndAdminUi()
    {
        if (LstCatalogSheets != null)
        {
            string? prevSelected = (LstCatalogSheets.SelectedItem as CatalogSheetItem)?.Name;
            LstCatalogSheets.ItemsSource = null;
            LstCatalogSheets.ItemsSource = DataSourceResolver.CatalogProfiles;
            if (!string.IsNullOrEmpty(prevSelected))
            {
                LstCatalogSheets.SelectedItem = DataSourceResolver.CatalogProfiles.FirstOrDefault(
                    x => string.Equals(x.Name, prevSelected, StringComparison.OrdinalIgnoreCase));
            }
            if (LstCatalogSheets.SelectedIndex < 0 && DataSourceResolver.CatalogProfiles.Count > 0)
            {
                LstCatalogSheets.SelectedIndex = 0;
            }
        }

        if (TabAdminApproval != null)
        {
            bool isAdmin = DataSourceResolver.IsCurrentUserAdmin;
            TabAdminApproval.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            if (!isAdmin && TabSheetManager != null && TabSheetManager.SelectedItem == TabAdminApproval)
            {
                TabSheetManager.SelectedIndex = 0;
            }
        }
    }

    private void LstCatalogSheets_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LstCatalogSheets?.SelectedItem is CatalogSheetItem item && TxtReqSheetName != null)
        {
            TxtReqSheetName.Text = item.Name;
        }
    }

    private void SetCatalogReqBusy(bool busy, string message = "", bool isError = false)
    {
        if (BtnSubscribeCatalog != null) BtnSubscribeCatalog.IsEnabled = !busy;
        if (BtnSendAdminWebhook != null) BtnSendAdminWebhook.IsEnabled = !busy;
        if (PbarCatalogReq != null) PbarCatalogReq.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        SetCatalogReqStatus(message, isError, isHighlight: busy);
    }

    private void SetCatalogReqStatus(string message, bool isError = false, bool isHighlight = false)
    {
        if (TxtCatalogReqStatus == null) return;
        TxtCatalogReqStatus.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
        TxtCatalogReqStatus.Text = message;
        TxtCatalogReqStatus.Foreground = isError
            ? System.Windows.Media.Brushes.Crimson
            : (isHighlight ? System.Windows.Media.Brushes.DarkOrange : System.Windows.Media.Brushes.ForestGreen);
    }

    private async void BtnRefreshCatalog_Click(object sender, RoutedEventArgs e)
    {
        SetCatalogReqBusy(true, "⏳ 서버에서 공용 시트 목록 및 승인 상태를 확인하는 중...");
        try
        {
            await DataSourceResolver.RefreshRemoteProfilesAsync();
            LoadProfiles();
            var (_, msg) = await _templateManager.SyncFromRemoteAsync();
            _templatesObs = new ObservableCollection<TemplateItem>(_templateManager.Templates);
            DataSourceResolver.RaiseChanged();

            bool hasSheet = DataSourceResolver.HasAnyAccessibleSheet;
            SetCatalogReqBusy(false,
                hasSheet
                    ? $"✅ 승인 상태 확인 완료! 현재 사용 가능한 시트: {DataSourceResolver.GetAllProfiles().Count}개 ({msg})"
                    : "⏳ 아직 승인된 시트가 없습니다. 구독 요청 후 관리자가 승인하면 바로 활성화됩니다.");
        }
        catch (Exception ex)
        {
            SetCatalogReqBusy(false, $"⚠️ 상태 확인 실패: {ex.Message}", isError: true);
        }
    }

    private async void BtnSubscribeCatalog_Click(object sender, RoutedEventArgs e)
    {
        var selectedCatalog = LstCatalogSheets?.SelectedItem as CatalogSheetItem;
        string sheetName = selectedCatalog?.Name ?? TxtReqSheetName?.Text.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(sheetName))
        {
            MessageBox.Show("구독 요청할 공용 시트를 좌측 목록에서 선택해 주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (selectedCatalog != null && string.Equals(selectedCatalog.Status, "APPROVED", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show($"'{sheetName}' 시트는 이미 구독 승인되어 바로 사용하실 수 있습니다.", "알림", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        string uid = _configManager.Config.CurrentUserId?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(uid))
        {
            MessageBox.Show("로그인된 사용자 아이디가 없습니다.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        string memo = TxtReqMemo?.Text.Trim() ?? "";
        SetCatalogReqBusy(true, $"⏳ '{sheetName}' 구독 승인 요청 및 관리자 웹훅 알림 전송 중...");
        var (ok, msg, _) = await DataSourceResolver.RequestSheetSubscriptionAsync(
            uid,
            sheetName,
            selectedCatalog?.SpreadsheetUrl ?? "",
            selectedCatalog?.TemplateTab ?? "채팅템플릿",
            "SUBSCRIBE",
            memo);

        SetCatalogReqBusy(false, ok ? $"✅ [{sheetName}] {msg}" : $"⚠️ {msg}", isError: !ok);
        RefreshCatalogAndAdminUi();
    }

    private async void BtnSendAdminWebhook_Click(object sender, RoutedEventArgs e)
    {
        string uid = _configManager.Config.CurrentUserId?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(uid))
        {
            MessageBox.Show("로그인된 사용자 아이디가 없습니다.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var selectedCatalog = LstCatalogSheets?.SelectedItem as CatalogSheetItem;
        string sheetName = !string.IsNullOrWhiteSpace(TxtReqSheetName?.Text)
            ? TxtReqSheetName.Text.Trim()
            : (selectedCatalog?.Name ?? "");
        string customUrl = TxtReqSheetUrl?.Text.Trim() ?? "";
        string memo = TxtReqMemo?.Text.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(sheetName))
        {
            MessageBox.Show("요청할 시트 이름을 입력하거나 좌측 공용 시트 목록에서 선택해 주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        bool isCustomUrl = !string.IsNullOrWhiteSpace(customUrl);
        if (isCustomUrl && string.IsNullOrWhiteSpace(DataSourceResolver.ExtractId(customUrl)))
        {
            MessageBox.Show("신규 시트 추가 요청 시 올바른 구글 스프레드시트 편집 URL을 입력해 주세요.\n(기존 공용 시트 구독 요청이면 URL 칸을 비워두세요)", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        string reqType = isCustomUrl ? "CUSTOM_SHEET" : "SUBSCRIBE";
        string targetUrl = isCustomUrl ? customUrl : (selectedCatalog?.SpreadsheetUrl ?? "");

        SetCatalogReqBusy(true, $"⏳ 관리자에게 '{sheetName}' 추가/승인 요청 웹훅 메시지 발송 중...");
        var (ok, msg) = await DataSourceResolver.SendAdminWebhookMessageAsync(uid, sheetName, targetUrl, memo, reqType);
        SetCatalogReqBusy(false, ok ? $"📣 {msg}" : $"⚠️ {msg}", isError: !ok);
        RefreshCatalogAndAdminUi();
    }

    private async void BtnRequestCustomSheetWebhook_Click(object sender, RoutedEventArgs e)
    {
        string name = TxtGasProfileName.Text.Trim();
        string url = TxtGasProfileUrl.Text.Trim();
        string tab = string.IsNullOrWhiteSpace(TxtGasProfileTab.Text) ? "채팅템플릿" : TxtGasProfileTab.Text.Trim();

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(DataSourceResolver.ExtractId(url)))
        {
            MessageBox.Show("관리자에게 추가 요청할 시트 이름과 올바른 구글 시트 URL을 입력해 주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        string uid = _configManager.Config.CurrentUserId?.Trim() ?? "";
        SetGasProfileBusy(true, $"⏳ 관리자에게 '{name}' 시트 추가 요청 및 웹훅 발송 중...");
        var (ok, msg, _) = await DataSourceResolver.RequestSheetSubscriptionAsync(
            uid, name, url, tab, "CUSTOM_SHEET", "사용자 구글 시트 추가 승인 요청");
        SetGasProfileBusy(false, ok ? $"📣 {msg}" : $"⚠️ {msg}", isError: !ok);
        RefreshCatalogAndAdminUi();
    }

    private async void BtnAdminRefreshRequests_Click(object sender, RoutedEventArgs e)
    {
        await RefreshAdminPendingRequestsAsync();
    }

    private async Task RefreshAdminPendingRequestsAsync()
    {
        if (LstAdminPendingRequests == null || TxtAdminApprovalStatus == null) return;
        TxtAdminApprovalStatus.Visibility = Visibility.Visible;
        TxtAdminApprovalStatus.Foreground = System.Windows.Media.Brushes.DarkOrange;
        TxtAdminApprovalStatus.Text = "⏳ 승인 대기 중인 요청 목록을 불러오는 중...";

        var list = await DataSourceResolver.GetPendingRequestsForAdminAsync("PENDING");
        LstAdminPendingRequests.ItemsSource = list;

        TxtAdminApprovalStatus.Foreground = System.Windows.Media.Brushes.ForestGreen;
        TxtAdminApprovalStatus.Text = list.Count > 0
            ? $"📌 현재 승인 대기 중인 요청: {list.Count}건"
            : "✅ 현재 대기 중인 승인 요청이 없습니다.";
    }

    private async void BtnAdminApproveRequest_Click(object sender, RoutedEventArgs e)
    {
        await HandleAdminDecisionAsync(approve: true);
    }

    private async void BtnAdminRejectRequest_Click(object sender, RoutedEventArgs e)
    {
        await HandleAdminDecisionAsync(approve: false);
    }

    private async Task HandleAdminDecisionAsync(bool approve)
    {
        if (LstAdminPendingRequests?.SelectedItem is not SheetSubscriptionRequest req)
        {
            MessageBox.Show("승인 또는 반려할 요청을 목록에서 먼저 선택해 주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        string adminUid = _configManager.Config.CurrentUserId?.Trim() ?? "";
        bool asCatalog = ChkApproveAsCatalog?.IsChecked == true;

        if (TxtAdminApprovalStatus != null)
        {
            TxtAdminApprovalStatus.Visibility = Visibility.Visible;
            TxtAdminApprovalStatus.Foreground = System.Windows.Media.Brushes.DarkOrange;
            TxtAdminApprovalStatus.Text = $"⏳ '{req.UserId}' 님의 '{req.ProfileName}' 요청 처리 중...";
        }

        var (ok, msg) = await DataSourceResolver.ProcessSubscriptionRequestByAdminAsync(adminUid, req, approve, asCatalog);
        if (TxtAdminApprovalStatus != null)
        {
            TxtAdminApprovalStatus.Foreground = ok ? System.Windows.Media.Brushes.ForestGreen : System.Windows.Media.Brushes.Crimson;
            TxtAdminApprovalStatus.Text = msg;
        }

        if (ok)
        {
            await RefreshAdminPendingRequestsAsync();
            LoadProfiles();
        }
    }

    private void BtnCopyGasEmail_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText("taerin@qualisports.kr");
            SetGasProfileBusy(false, "✅ 편집자 이메일(taerin@qualisports.kr)이 클립보드에 복사되었습니다.");
        }
        catch { }
    }

    private void SetGasProfileBusy(bool busy, string message = "", bool isError = false)
    {
        BtnAddGasProfile.IsEnabled = !busy;
        BtnDeleteGasProfile.IsEnabled = !busy;
        if (BtnRequestCustomSheetWebhook != null) BtnRequestCustomSheetWebhook.IsEnabled = !busy;
        PbarGasProfile.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        TxtGasProfileStatus.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
        TxtGasProfileStatus.Text = message;
        TxtGasProfileStatus.Foreground = isError
            ? System.Windows.Media.Brushes.Crimson
            : (busy ? System.Windows.Media.Brushes.DarkOrange : System.Windows.Media.Brushes.ForestGreen);
    }

    private async void BtnAddGasProfile_Click(object sender, RoutedEventArgs e)
    {
        string name = TxtGasProfileName.Text.Trim();
        string url = TxtGasProfileUrl.Text.Trim();
        string tab = string.IsNullOrWhiteSpace(TxtGasProfileTab.Text) ? "채팅템플릿" : TxtGasProfileTab.Text.Trim();

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(DataSourceResolver.ExtractId(url)))
        {
            MessageBox.Show("시트 이름과 올바른 구글 시트 URL을 입력해 주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        string uid = _configManager.Config.CurrentUserId?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(uid))
        {
            MessageBox.Show("로그인된 사용자 정보가 없습니다.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var profile = new DataSourceProfile { Name = name, SpreadsheetUrl = url, TemplateTab = tab };
        SetGasProfileBusy(true, $"⏳ '{name}' 시트 권한 확인 및 서버(GAS)에 등록 중...");
        var (ok, msg) = await DataSourceResolver.AddRemoteUserProfileAsync(uid, profile);
        SetGasProfileBusy(false, ok ? $"✅ '{name}' 서버 등록 완료!" : $"⚠️ {msg}", isError: !ok);
        if (!ok) return;

        TxtGasProfileName.Clear();
        TxtGasProfileUrl.Clear();
        _configManager.Config.ActiveDataSourceProfile = name;
        _configManager.Save();
        LoadProfiles(name);
        DataSourceResolver.RaiseChanged();
    }

    private async void BtnDeleteGasProfile_Click(object sender, RoutedEventArgs e)
    {
        if (LstGasUserProfiles.SelectedItem is not UserProfileEntry entry)
        {
            MessageBox.Show("삭제할 서버 개인 시트를 목록에서 선택해 주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (MessageBox.Show($"'{entry.Name}' 서버 개인 시트를 삭제할까요?\n(원본 구글 스프레드시트 파일 자체는 삭제되지 않습니다)", "삭제 확인",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        string uid = _configManager.Config.CurrentUserId?.Trim() ?? "";
        SetGasProfileBusy(true, $"⏳ '{entry.Name}' 서버 시트 삭제 중...");
        var (ok, msg) = await DataSourceResolver.DeleteRemoteUserProfileAsync(uid, entry.Name);
        SetGasProfileBusy(false, ok ? $"✅ '{entry.Name}' 삭제 완료." : $"⚠️ {msg}", isError: !ok);
        if (!ok) return;

        if (string.Equals(_configManager.Config.ActiveDataSourceProfile, entry.Name, StringComparison.OrdinalIgnoreCase))
        {
            _configManager.Config.ActiveDataSourceProfile = "";
            _configManager.Save();
        }

        LoadProfiles();
        DataSourceResolver.RaiseChanged();
    }

    private async void BtnAddLocalProfile_Click(object sender, RoutedEventArgs e)
    {
        string name = TxtLocalProfileName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("만들 목록 이름을 입력해 주세요. (예: 내 개인 문구)", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var profile = new DataSourceProfile
        {
            Name = name,
            IsLocalOnly = true
        };
        var list = _configManager.Config.DataSourceProfiles;
        list.RemoveAll(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
        list.Add(profile);
        _configManager.Config.ActiveDataSourceProfile = name;
        _configManager.Save();

        await _templateManager.SyncFromRemoteAsync();
        _templatesObs = new ObservableCollection<TemplateItem>(_templateManager.Templates);

        TxtLocalProfileStatus.Text = $"✅ '{name}' 목록이 생성·적용되었습니다! 이제 Xenie(\\+N)에서 문구를 바로 추가·편집하세요.";
        TxtLocalProfileStatus.Foreground = System.Windows.Media.Brushes.ForestGreen;
        TxtLocalProfileStatus.Visibility = Visibility.Visible;

        TxtLocalProfileName.Clear();
        LoadProfiles(name);
        DataSourceResolver.RaiseChanged();
    }

    private void BtnDeleteLocalProfile_Click(object sender, RoutedEventArgs e)
    {
        if (LstLocalUserProfiles.SelectedItem is not UserProfileEntry entry)
        {
            MessageBox.Show("삭제할 로컬 목록을 선택해 주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (MessageBox.Show($"'{entry.Name}' 로컬 목록과 이 PC에 저장된 해당 문구들을 삭제할까요?", "삭제 확인",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        _configManager.Config.DataSourceProfiles.RemoveAll(x =>
            string.Equals(x.Name, entry.Name, StringComparison.OrdinalIgnoreCase));
        _configManager.Save();

        try
        {
            string localPath = TemplateManager.GetLocalOnlyProfilePath(entry.Name);
            if (System.IO.File.Exists(localPath)) System.IO.File.Delete(localPath);
        }
        catch { }

        TxtLocalProfileStatus.Text = $"✅ '{entry.Name}' 로컬 목록 삭제 완료.";
        TxtLocalProfileStatus.Foreground = System.Windows.Media.Brushes.ForestGreen;
        TxtLocalProfileStatus.Visibility = Visibility.Visible;

        if (string.Equals(_configManager.Config.ActiveDataSourceProfile, entry.Name, StringComparison.OrdinalIgnoreCase))
        {
            _configManager.Config.ActiveDataSourceProfile = "";
            _configManager.Save();
        }

        LoadProfiles();
        DataSourceResolver.RaiseChanged();
    }

    private void SetProfileSyncBusy(bool busy, string message = "", bool isError = false)
    {
        BtnPresetSwitch.IsEnabled = !busy;
        BtnPresetRefresh.IsEnabled = !busy;
        CmbActivePreset.IsEnabled = !busy;

        PbarProfileSync.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        TxtProfileSyncStatus.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
        TxtProfileSyncStatus.Text = message;
        TxtProfileSyncStatus.Foreground = isError
            ? System.Windows.Media.Brushes.Crimson
            : (busy ? System.Windows.Media.Brushes.DarkOrange : System.Windows.Media.Brushes.ForestGreen);
    }

    private async void BtnPresetSwitch_Click(object sender, RoutedEventArgs e)
    {
        if (CmbActivePreset.SelectedItem is not string selected) return;
        bool isDefault = string.Equals(selected, DataSourceResolver.DefaultProfileName, StringComparison.OrdinalIgnoreCase);

        if (isDefault && !DataSourceResolver.HasAnyAccessibleSheet)
        {
            OpenSheetSubscriptionPanel(showOnboardingGuide: true);
            return;
        }

        _configManager.Config.ActiveDataSourceProfile = isDefault ? "" : selected;
        _configManager.Save();
        LoadProfiles(isDefault ? "" : selected);

        SetProfileSyncBusy(true, $"⏳ '{DataSourceResolver.ActiveName}' 시트 데이터를 불러오는 중...");
        LblStatusBar.Text = $"'{DataSourceResolver.ActiveName}' 동기화 중...";

        try
        {
            var (success, msg) = await _templateManager.SyncFromRemoteAsync();
            _templatesObs = new ObservableCollection<TemplateItem>(_templateManager.Templates);

            // MainWindow 상태창 · 용어집 · 톤앤매너도 즉시 함께 갱신
            DataSourceResolver.RaiseChanged();

            if (success)
            {
                SetProfileSyncBusy(false, $"✅ '{DataSourceResolver.ActiveName}' 적용 완료! ({_templateManager.Templates.Count}개 템플릿)");
                LblStatusBar.Text = $"'{DataSourceResolver.ActiveName}' 적용 완료.";
            }
            else
            {
                SetProfileSyncBusy(false, $"⚠️ 동기화 오류: {msg}", isError: true);
                LblStatusBar.Text = "동기화 실패.";
            }
        }
        catch (Exception ex)
        {
            SetProfileSyncBusy(false, $"⚠️ 동기화 오류: {ex.Message}", isError: true);
        }
    }

    private async void BtnPresetRefresh_Click(object sender, RoutedEventArgs e)
    {
        SetProfileSyncBusy(true, "⏳ 서버에서 최신 업무 프로필 목록 및 구독 승인 상태를 확인하는 중...");
        try
        {
            bool ok = await DataSourceResolver.RefreshRemoteProfilesAsync();
            LoadProfiles();
            SetProfileSyncBusy(false,
                ok ? $"✅ 프로필 목록 갱신 완료 (사용 가능: {DataSourceResolver.GetAllProfiles().Count}개)" : "⚠️ 목록을 불러오지 못했습니다. (네트워크/GAS 확인)",
                isError: !ok);
        }
        catch (Exception ex)
        {
            SetProfileSyncBusy(false, $"⚠️ 오류: {ex.Message}", isError: true);
        }
    }
}
