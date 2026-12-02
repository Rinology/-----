using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ChatHelper.Constants;
using ChatHelper.Models;
using ChatHelper.Services;

namespace ChatHelper.UI;

public partial class ControlPanelWindow : Window
{
    private readonly ConfigManager _configManager;
    private readonly TemplateManager _templateManager;
    private readonly AuthService _authService;

    private ObservableCollection<TemplateItem> _templatesObs = new();

    public event Action? SettingsChanged;

    private bool _isInitializing = true;

    public ControlPanelWindow(ConfigManager configManager, TemplateManager templateManager, AuthService authService)
    {
        _configManager = configManager;
        _templateManager = templateManager;
        _authService = authService;

        InitializeComponent();

        var work = SystemParameters.WorkArea;
        Width = Math.Min(1080, Math.Max(920, work.Width * 0.88));
        Height = Math.Min(760, Math.Max(620, work.Height * 0.88));

        try
        {
            string iconPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "app.ico");
            if (System.IO.File.Exists(iconPath))
            {
                Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri(iconPath, UriKind.Absolute));
            }
        }
        catch { }

        _templateManager.TemplatesSynced += OnTemplatesSynced;
        Closed += (_, _) => _templateManager.TemplatesSynced -= OnTemplatesSynced;

        LoadData();
        LoadProfiles();
        _isInitializing = false;
        UpdateDesignPreview();
    }

    private void OnTemplatesSynced()
    {
        Dispatcher.BeginInvoke(() =>
        {
            _templatesObs = new ObservableCollection<TemplateItem>(_templateManager.Templates);
            LoadProfiles();
            LblStatusBar.Text = $"템플릿: {_templatesObs.Count}개 동기화됨 | 로그인: {_configManager.Config.CurrentUserId}";
        });
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void LoadData()
    {
        // 1. 템플릿 개수 확인
        _templatesObs = new ObservableCollection<TemplateItem>(_templateManager.Templates);

        // 2. 단축키 설정 로드
        var cfg = _configManager.Config;
        TxtGlobalHotkey.Text = cfg.GlobalHotkey ?? "Alt+S";
        TxtMemoHotkey.Text = cfg.MemoHotkey ?? "Alt+N";
        TxtTriggerKey.Text = cfg.TriggerKey ?? "\\";
        ChkNumbers.IsChecked = cfg.EnableNumberSelection;

        if (cfg.CompleteKeyMode == "SlashOnly")
            RadioSlashOnly.IsChecked = true;
        else if (cfg.CompleteKeyMode == "SlashTab")
            RadioSlashTab.IsChecked = true;
        else
            RadioShiftSpace.IsChecked = true;

        // 3. UI 포인트 컬러 및 알약 크기 설정 로드
        switch ((cfg.AccentColor ?? "Blue").Trim())
        {
            case "Green": RadioAccentGreen.IsChecked = true; break;
            case "Lavender": RadioAccentLavender.IsChecked = true; break;
            case "Peach": RadioAccentPeach.IsChecked = true; break;
            case "Pink": RadioAccentPink.IsChecked = true; break;
            default: RadioAccentBlue.IsChecked = true; break;
        }

        if (cfg.PillScale == 1)
            RadioPillScale1.IsChecked = true;
        else if (cfg.PillScale == 3)
            RadioPillScale3.IsChecked = true;
        else if (cfg.PillScale == 4)
            RadioPillScale4.IsChecked = true;
        else if (cfg.PillScale == 5)
            RadioPillScale5.IsChecked = true;
        else
            RadioPillScale2.IsChecked = true;

        // 알약 위치 및 간격 (4배 이상은 반드시 마우스 포인터 위치로 고정)
        if (cfg.PillScale >= 4 || cfg.PillPlacement == "MousePointer")
            RadioPosMouse.IsChecked = true;
        else if (cfg.PillPlacement == "ScreenBottomRight")
            RadioPosFixed.IsChecked = true;
        else if (cfg.PillOffsetY >= 55)
            RadioPosFar.IsChecked = true;
        else if (cfg.PillOffsetY <= 20)
            RadioPosNearby1.IsChecked = true;
        else
            RadioPosNearby2.IsChecked = true;
        UpdatePillScalePlacementLock();

        // 창 투명도 (흐리게)
        if (cfg.WindowOpacity <= 0.75)
            RadioOpacity70.IsChecked = true;
        else if (cfg.WindowOpacity <= 0.85)
            RadioOpacity80.IsChecked = true;
        else if (cfg.WindowOpacity <= 0.95)
            RadioOpacity90.IsChecked = true;
        else
            RadioOpacity100.IsChecked = true;

        // 상태창 투명도 (바탕화면 비침)
        if (cfg.StatusWindowOpacity <= 0.50)
            RadioStatusOpacity45.IsChecked = true;
        else if (cfg.StatusWindowOpacity <= 0.70)
            RadioStatusOpacity65.IsChecked = true;
        else if (cfg.StatusWindowOpacity <= 0.90)
            RadioStatusOpacity85.IsChecked = true;
        else
            RadioStatusOpacity100.IsChecked = true;

        // 상담 메모 HUD 투명도
        if (cfg.MemoOpacity <= 0.75)
            RadioMemoOpacity70.IsChecked = true;
        else if (cfg.MemoOpacity <= 0.85)
            RadioMemoOpacity80.IsChecked = true;
        else if (cfg.MemoOpacity <= 0.95)
            RadioMemoOpacity90.IsChecked = true;
        else
            RadioMemoOpacity100.IsChecked = true;

        if (cfg.DisplayMode == "HorizontalBar")
            RadioModeHorizontal.IsChecked = true;
        else if (cfg.DisplayMode == "VerticalBar")
            RadioModeVertical.IsChecked = true;
        else if (cfg.DisplayMode == "ManualOnly")
            RadioModeManual.IsChecked = true;
        else
            RadioModeInline.IsChecked = true;

        // 멀티 알약 최대 개수 (3~10)
        int maxCountIdx = Math.Clamp(cfg.MaxCandidatesCount, AppConstants.MinCandidatesCount, AppConstants.MaxCandidatesCount) - AppConstants.MinCandidatesCount;
        CmbMaxCandidates.SelectedIndex = maxCountIdx;

        UpdateSlashOnlyLock();

        ChkShowStatusWindow.IsChecked = cfg.ShowStatusWindow;
        ChkEnableMathCalc.IsChecked = cfg.EnableMathCalc;
        ChkEnableConsultationMemo.IsChecked = cfg.EnableConsultationMemo;
        ChkEnableTranslation.IsChecked = cfg.EnableKoToEnTranslation;
        string transDir = string.IsNullOrWhiteSpace(cfg.TranslationDirection) ? "Auto" : cfg.TranslationDirection;
        foreach (System.Windows.Controls.ComboBoxItem item in CmbTranslationDirection.Items)
        {
            if (string.Equals(item.Tag?.ToString(), transDir, StringComparison.OrdinalIgnoreCase))
            {
                CmbTranslationDirection.SelectedItem = item;
                break;
            }
        }
        if (CmbTranslationDirection.SelectedIndex < 0) CmbTranslationDirection.SelectedIndex = 0;
        if (ChkLogoutOnExit != null)
            ChkLogoutOnExit.IsChecked = cfg.LogoutOnExit;

        int hideSec = Math.Clamp(cfg.AutoHideSeconds, AppConstants.MinAutoHideSeconds, AppConstants.MaxAutoHideSeconds);
        foreach (System.Windows.Controls.ComboBoxItem item in CmbAutoHideSeconds.Items)
        {
            if (int.TryParse(item.Tag?.ToString(), out int tagSec) && tagSec == hideSec)
            {
                CmbAutoHideSeconds.SelectedItem = item;
                break;
            }
        }

        // 4. 자동 동기화 주기 및 유저 정보
        int syncInterval = cfg.AutoSyncIntervalMinutes;
        int comboIdx = syncInterval switch
        {
            5 => 0,
            10 => 1,
            15 => 2,
            30 => 3,
            60 => 4,
            0 => 5,
            _ => 2 // 기본값 15분
        };
        CmbAutoSyncInterval.SelectedIndex = comboIdx;
        ChkQuickSaveWithoutDialog.IsChecked = cfg.QuickSaveWithoutDialog;
        UpdateUserInfoDisplay();

        // 5. 하단 상태표시줄
        LblStatusBar.Text = $"템플릿: {_templatesObs.Count}개 로드됨 | 로그인: {cfg.CurrentUserId}";
    }

    private void UpdateUserInfoDisplay()
    {
        var user = _authService.CurrentUser;
        if (user != null)
        {
            LblCurrentUserInfo.Text = $"아이디: {user.UserId}  |  등급: {user.Plan}  |  만료일: {user.ExpireDate:yyyy-MM-dd} (D-{user.DaysRemaining}일 남음)";
        }
        else
        {
            LblCurrentUserInfo.Text = "로그온된 사용자가 없습니다.";
        }
    }

    // --- 단축키 충돌 검사 ---
    private void TxtGlobalHotkey_TextChanged(object sender, TextChangedEventArgs e)
    {
        ValidateHotkeyField(TxtGlobalHotkey, LblHotkeyWarning, TxtMemoHotkey?.Text, _configManager.Config.GlobalHotkey);
    }

    private void TxtMemoHotkey_TextChanged(object sender, TextChangedEventArgs e)
    {
        ValidateHotkeyField(TxtMemoHotkey, LblMemoHotkeyWarning, TxtGlobalHotkey?.Text, _configManager.Config.MemoHotkey);
    }

    private static void ValidateHotkeyField(TextBox? box, TextBlock? warningLabel, string? otherHotkey, string? currentOwnHotkey)
    {
        if (warningLabel == null || box == null) return;

        string hk = box.Text.Trim();
        var (isConflict, msg) = HotkeyValidator.ValidateHotkey(hk, otherHotkey, currentOwnHotkey);

        warningLabel.Text = msg;
        warningLabel.Foreground = isConflict
            ? Brushes.Red
            : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#006000"));
    }

    // --- 완성 키 모드 변경 (SlashOnly 시 단일 알약 고정 및 안내) ---
    private void CompleteKeyMode_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        UpdateSlashOnlyLock();
        ApplyCurrentUiToConfig(saveToDisk: true);
    }

    private void UpdateSlashOnlyLock()
    {
        if (RadioSlashOnly == null || RadioShiftSpace == null || RadioModeHorizontal == null || RadioModeInline == null) return;

        if (RadioSlashOnly.IsChecked == true || RadioShiftSpace.IsChecked == true)
        {
            if (RadioModeHorizontal.IsChecked == true || RadioModeVertical?.IsChecked == true)
            {
                RadioModeInline.IsChecked = true;
            }
            RadioModeHorizontal.IsEnabled = false;
            if (RadioModeVertical != null) RadioModeVertical.IsEnabled = false;
            if (CmbMaxCandidates != null) CmbMaxCandidates.IsEnabled = false;
            if (ChkNumbers != null) ChkNumbers.IsEnabled = false;
            if (TxtSlashOnlyNotice != null)
            {
                TxtSlashOnlyNotice.Text = RadioShiftSpace.IsChecked == true
                    ? "※ 'Shift + Space' 모드는 단일 추천(인라인 알약) 전용입니다. 멀티 추천 알약과 번호 선택을 사용하려면 [\\ + Tab]을 선택하세요."
                    : AppConstants.NoticeSlashOnly;
                TxtSlashOnlyNotice.Visibility = Visibility.Visible;
            }
        }
        else
        {
            RadioModeHorizontal.IsEnabled = true;
            if (RadioModeVertical != null) RadioModeVertical.IsEnabled = true;
            bool isMulti = RadioModeHorizontal.IsChecked == true || RadioModeVertical?.IsChecked == true;
            if (CmbMaxCandidates != null) CmbMaxCandidates.IsEnabled = isMulti;
            if (ChkNumbers != null) ChkNumbers.IsEnabled = isMulti;
            if (TxtSlashOnlyNotice != null) TxtSlashOnlyNotice.Visibility = Visibility.Collapsed;
        }
    }

    // --- 최신 정보 동기화 & 다시 로그온 ---
    private async void BtnSyncAll_Click(object sender, RoutedEventArgs e)
    {
        LblStatusBar.Text = "구글 시트에서 최신 템플릿 동기화 진행 중...";

        await DataSourceResolver.RefreshRemoteProfilesAsync();
        var (tSuccess, tMsg) = await _templateManager.SyncFromRemoteAsync();

        _templatesObs = new ObservableCollection<TemplateItem>(_templateManager.Templates);
        LoadProfiles();
        DataSourceResolver.RaiseChanged();

        MessageBox.Show(tMsg, "동기화 결과", MessageBoxButton.OK,
            tSuccess ? MessageBoxImage.Information : MessageBoxImage.Warning);
        LblStatusBar.Text = tSuccess ? "최신 정보 동기화 완료." : "동기화 실패.";
    }

    // --- 확인 및 저장 ---
    private void ApplyCurrentUiToConfig(bool saveToDisk)
    {
        if (_isInitializing) return;
        var cfg = _configManager.Config;
        if (TxtGlobalHotkey != null) cfg.GlobalHotkey = TxtGlobalHotkey.Text.Trim();
        if (TxtMemoHotkey != null) cfg.MemoHotkey = string.IsNullOrWhiteSpace(TxtMemoHotkey.Text) ? "Alt+N" : TxtMemoHotkey.Text.Trim();
        if (TxtTriggerKey != null) cfg.TriggerKey = string.IsNullOrEmpty(TxtTriggerKey.Text) ? "\\" : TxtTriggerKey.Text;
        if (ChkNumbers != null) cfg.EnableNumberSelection = ChkNumbers.IsChecked == true;

        if (RadioSlashOnly?.IsChecked == true)
        {
            cfg.CompleteKeyMode = "SlashOnly";
            cfg.DisplayMode = "InlinePill";
        }
        else if (RadioShiftSpace?.IsChecked == true)
        {
            cfg.CompleteKeyMode = "ShiftSpace";
            cfg.DisplayMode = RadioModeManual?.IsChecked == true ? "ManualOnly" : "InlinePill";
        }
        else
        {
            cfg.CompleteKeyMode = "SlashTab";
            if (RadioModeHorizontal?.IsChecked == true)
                cfg.DisplayMode = "HorizontalBar";
            else if (RadioModeVertical?.IsChecked == true)
                cfg.DisplayMode = "VerticalBar";
            else if (RadioModeManual?.IsChecked == true)
                cfg.DisplayMode = "ManualOnly";
            else
                cfg.DisplayMode = "InlinePill";
        }

        if (CmbMaxCandidates != null && CmbMaxCandidates.SelectedIndex >= 0)
        {
            cfg.MaxCandidatesCount = CmbMaxCandidates.SelectedIndex + AppConstants.MinCandidatesCount;
        }

        cfg.Theme = ThemeManager.ThemeFluentLight;
        cfg.AccentColor = GetSelectedAccentColor();
        ThemeManager.ApplyTheme(cfg.Theme, cfg.AccentColor);

        if (RadioPillScale1?.IsChecked == true)
            cfg.PillScale = AppConstants.PillScaleNormal;
        else if (RadioPillScale3?.IsChecked == true)
            cfg.PillScale = AppConstants.PillScaleExtraLarge;
        else if (RadioPillScale4?.IsChecked == true)
            cfg.PillScale = AppConstants.PillScaleXLarge;
        else if (RadioPillScale5?.IsChecked == true)
            cfg.PillScale = AppConstants.PillScaleXXLarge;
        else
            cfg.PillScale = AppConstants.PillScaleLarge;

        if (cfg.PillScale >= 4)
        {
            cfg.PillPlacement = "MousePointer";
        }
        else if (RadioPosFixed?.IsChecked == true)
        {
            cfg.PillPlacement = "ScreenBottomRight";
        }
        else if (RadioPosMouse?.IsChecked == true)
        {
            cfg.PillPlacement = "MousePointer";
        }
        else
        {
            cfg.PillPlacement = "CursorNearby";
            if (RadioPosFar?.IsChecked == true) cfg.PillOffsetY = AppConstants.PillOffsetFar;
            else if (RadioPosNearby1?.IsChecked == true) cfg.PillOffsetY = AppConstants.PillOffsetTight;
            else cfg.PillOffsetY = AppConstants.PillOffsetNormal;
        }

        if (RadioOpacity70?.IsChecked == true) cfg.WindowOpacity = 0.70;
        else if (RadioOpacity80?.IsChecked == true) cfg.WindowOpacity = 0.80;
        else if (RadioOpacity90?.IsChecked == true) cfg.WindowOpacity = 0.90;
        else cfg.WindowOpacity = 1.0;

        if (RadioStatusOpacity45?.IsChecked == true) cfg.StatusWindowOpacity = 0.45;
        else if (RadioStatusOpacity65?.IsChecked == true) cfg.StatusWindowOpacity = 0.65;
        else if (RadioStatusOpacity85?.IsChecked == true) cfg.StatusWindowOpacity = 0.85;
        else cfg.StatusWindowOpacity = 1.0;

        if (RadioMemoOpacity70?.IsChecked == true) cfg.MemoOpacity = 0.70;
        else if (RadioMemoOpacity80?.IsChecked == true) cfg.MemoOpacity = 0.80;
        else if (RadioMemoOpacity90?.IsChecked == true) cfg.MemoOpacity = 0.90;
        else cfg.MemoOpacity = 1.0;

        if (ChkShowStatusWindow != null) cfg.ShowStatusWindow = ChkShowStatusWindow.IsChecked == true;
        if (ChkEnableMathCalc != null) cfg.EnableMathCalc = ChkEnableMathCalc.IsChecked == true;
        if (ChkEnableConsultationMemo != null) cfg.EnableConsultationMemo = ChkEnableConsultationMemo.IsChecked == true;
        if (ChkEnableTranslation != null) cfg.EnableKoToEnTranslation = ChkEnableTranslation.IsChecked == true;
        if (CmbTranslationDirection?.SelectedItem is System.Windows.Controls.ComboBoxItem transDirItem &&
            transDirItem.Tag != null)
        {
            cfg.TranslationDirection = transDirItem.Tag.ToString() ?? "Auto";
        }
        if (CmbAutoHideSeconds?.SelectedItem is System.Windows.Controls.ComboBoxItem hideItem &&
            int.TryParse(hideItem.Tag?.ToString(), out int hideSec))
        {
            cfg.AutoHideSeconds = Math.Clamp(hideSec, AppConstants.MinAutoHideSeconds, AppConstants.MaxAutoHideSeconds);
        }

        if (CmbAutoSyncInterval?.SelectedItem is ComboBoxItem selectedSync &&
            int.TryParse(selectedSync.Tag?.ToString(), out int minutes))
        {
            cfg.AutoSyncIntervalMinutes = minutes;
        }

        if (ChkQuickSaveWithoutDialog != null) cfg.QuickSaveWithoutDialog = ChkQuickSaveWithoutDialog.IsChecked == true;
        if (ChkLogoutOnExit != null)
        {
            cfg.LogoutOnExit = ChkLogoutOnExit.IsChecked == true;
        }

        if (saveToDisk)
        {
            _configManager.Save();
            SettingsChanged?.Invoke();
        }
    }

    private void BtnSaveAndClose_Click(object sender, RoutedEventArgs e)
    {
        ApplyCurrentUiToConfig(saveToDisk: true);
        Close();
    }

    private string GetSelectedAccentColor()
    {
        if (RadioAccentGreen?.IsChecked == true) return "Green";
        if (RadioAccentLavender?.IsChecked == true) return "Lavender";
        if (RadioAccentPeach?.IsChecked == true) return "Peach";
        if (RadioAccentPink?.IsChecked == true) return "Pink";
        return "Blue";
    }

    private void RadioAccent_Checked(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        ApplyCurrentUiToConfig(saveToDisk: true);
        UpdateDesignPreview();
    }

    private void DesignOption_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        UpdateSlashOnlyLock();
        UpdatePillScalePlacementLock();
        ApplyCurrentUiToConfig(saveToDisk: true);
        UpdateDesignPreview();
    }

    private void UpdatePillScalePlacementLock()
    {
        bool forceMouse = RadioPillScale4?.IsChecked == true || RadioPillScale5?.IsChecked == true;
        if (forceMouse && RadioPosMouse != null)
        {
            RadioPosMouse.IsChecked = true;
        }
        if (RadioPosNearby1 != null) RadioPosNearby1.IsEnabled = !forceMouse;
        if (RadioPosNearby2 != null) RadioPosNearby2.IsEnabled = !forceMouse;
        if (RadioPosFar != null) RadioPosFar.IsEnabled = !forceMouse;
        if (RadioPosFixed != null) RadioPosFixed.IsEnabled = !forceMouse;
        if (TxtLargePillMouseNotice != null)
            TxtLargePillMouseNotice.Visibility = forceMouse ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateDesignPreview()
    {
        if (PreviewPillBorder == null || PreviewPillItemsPanel == null || PreviewDockBorder == null) return;

        var (accentBgHex, hoverBgHex, borderHex, textHex) = ThemeManager.GetAccentPalette(GetSelectedAccentColor());
        var accentBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(accentBgHex));
        var softBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hoverBgHex));
        var borderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(borderHex));
        var accentTextBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(textHex));

        double pillAlpha = RadioOpacity70?.IsChecked == true ? 0.70
            : RadioOpacity80?.IsChecked == true ? 0.80
            : RadioOpacity90?.IsChecked == true ? 0.90 : 1.0;

        double statusAlpha = RadioStatusOpacity45?.IsChecked == true ? 0.45
            : RadioStatusOpacity65?.IsChecked == true ? 0.65
            : RadioStatusOpacity85?.IsChecked == true ? 0.85 : 1.0;

        PreviewPillBorder.Opacity = pillAlpha;
        PreviewPillBorder.BorderBrush = borderBrush;
        PreviewDockBorder.Opacity = statusAlpha;

        // 실제 메인 마스터창에도 투명도 실시간 미리보기 반영
        if (Application.Current?.MainWindow != null)
        {
            Win32Api.SetWindowAlpha(Application.Current.MainWindow, statusAlpha);
        }

        double memoAlpha = RadioMemoOpacity70?.IsChecked == true ? 0.70
            : RadioMemoOpacity80?.IsChecked == true ? 0.80
            : RadioMemoOpacity90?.IsChecked == true ? 0.90 : 1.0;

        if (Application.Current != null)
        {
            foreach (Window w in Application.Current.Windows)
            {
                if (w is StickyMemoWindow smw) smw.ApplyOpacity(memoAlpha);
                else if (w is ConsultationMemoWindow cmw) cmw.ApplyOpacity(memoAlpha);
            }
        }

        if (PreviewStickyMemoBorder != null && PreviewStickyHeaderBorder != null && PreviewStickyHeaderText != null)
        {
            var (mBgHex, mHeaderHex, mBorderHex, mTextHex, _) = ThemeManager.GetEmphasizedMemoPalette(GetSelectedAccentColor());
            var mBorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(mBorderHex));
            PreviewStickyMemoBorder.Opacity = memoAlpha;
            PreviewStickyMemoBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(mBgHex));
            PreviewStickyMemoBorder.BorderBrush = mBorderBrush;
            PreviewStickyHeaderBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(mHeaderHex));
            PreviewStickyHeaderBorder.BorderBrush = mBorderBrush;
            PreviewStickyHeaderText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(mTextHex));
        }

        int scale = RadioPillScale1?.IsChecked == true ? 1
            : RadioPillScale3?.IsChecked == true ? 3
            : RadioPillScale4?.IsChecked == true ? 4
            : RadioPillScale5?.IsChecked == true ? 5
            : 2;
        double chipFont = scale switch { 1 => 11, 3 => 15.5, 4 => 17.5, 5 => 19.5, _ => 13 };
        Thickness chipPad = scale switch
        {
            1 => new Thickness(6, 2, 6, 2),
            3 => new Thickness(12, 6, 12, 6),
            4 => new Thickness(14, 7, 14, 7),
            5 => new Thickness(16, 8, 16, 8),
            _ => new Thickness(9, 4, 9, 4)
        };

        PreviewPillItemsPanel.Children.Clear();
        bool isManual = RadioModeManual?.IsChecked == true;
        bool isHorizontal = RadioModeHorizontal?.IsChecked == true;
        bool isVertical = RadioModeVertical?.IsChecked == true;
        bool isMulti = isHorizontal || isVertical;
        bool useNum = ChkNumbers?.IsChecked == true;

        if (isManual)
        {
            PreviewPillItemsPanel.Children.Add(new TextBlock
            {
                Text = "수동 검색 전용 모드 (타이핑 중 자동 알약 미표시 · Alt+S 사용)",
                FontSize = 11.5,
                Foreground = Brushes.DimGray
            });
        }
        else if (!isMulti)
        {
            var badge = new Border { Background = accentBrush, BorderBrush = borderBrush, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), Padding = chipPad, Margin = new Thickness(0, 0, 6, 0) };
            badge.Child = new TextBlock { Text = "[Tab] 배송안내 — 오늘 출고됩니다.", Foreground = accentTextBrush, FontSize = chipFont, FontWeight = FontWeights.SemiBold };
            PreviewPillItemsPanel.Children.Add(badge);
        }
        else
        {
            int count = (CmbMaxCandidates?.SelectedIndex >= 0) ? Math.Min(4, CmbMaxCandidates.SelectedIndex + 3) : 3;
            string[] samples = { "배송안내", "↳ 증상확인(중간)", "송장안내(변수)", "출고일정" };
            var varBg = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEF9C3"));
            var varBorder = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FDE047"));
            var varText = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#854D0E"));
            var midBg = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F3E8FF"));
            var midBorder = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D8B4FE"));
            var midText = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6B21A8"));

            Panel container = PreviewPillItemsPanel;
            if (isVertical)
            {
                var vStack = new StackPanel { Orientation = Orientation.Vertical, MinWidth = 220 };
                PreviewPillItemsPanel.Children.Add(vStack);
                container = vStack;
            }

            for (int i = 0; i < count; i++)
            {
                string keyHint = i == 0 ? "Tab" : (useNum ? $"{i + 1}" : $"후보{i + 1}");
                bool isMidSample = (i == 1);
                bool isVarSample = (i == 2);
                var chip = new Border
                {
                    Background = isMidSample ? midBg : (isVarSample ? varBg : (i == 0 ? accentBrush : softBrush)),
                    BorderBrush = isMidSample ? midBorder : (isVarSample ? varBorder : borderBrush),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(5),
                    Padding = chipPad,
                    Margin = isVertical ? new Thickness(0, 0, 0, 4) : new Thickness(0, 0, 6, 4)
                };
                chip.Child = new TextBlock
                {
                    Text = $"[{keyHint}] {samples[i % samples.Length]}",
                    Foreground = isMidSample ? midText : (isVarSample ? varText : accentTextBrush),
                    FontSize = chipFont - 1,
                    FontWeight = (i == 0 || isMidSample || isVarSample) ? FontWeights.SemiBold : FontWeights.Normal
                };
                container.Children.Add(chip);
            }
        }

        string posDesc = RadioPosFixed?.IsChecked == true ? "모니터 우측 하단 고정"
            : RadioPosMouse?.IsChecked == true ? "마우스 포인터 옆 표시"
            : RadioPosFar?.IsChecked == true ? "채팅 커서 기준 원거리 (+65px)"
            : RadioPosNearby1?.IsChecked == true ? "채팅 커서 밀착 (+15px)"
            : "채팅 커서 기준 (+35px 권장)";

        // 선택된 위치 옵션에 따라 미리보기 캔버스 내 알약(PreviewPillBorder)의 실제 위치를 이동
        if (PreviewMouseIndicator != null)
        {
            PreviewMouseIndicator.Visibility = RadioPosMouse?.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        }

        if (RadioPosFixed?.IsChecked == true)
        {
            // 모니터 우측 하단 고정 알림 위치
            PreviewPillBorder.HorizontalAlignment = HorizontalAlignment.Right;
            PreviewPillBorder.VerticalAlignment = VerticalAlignment.Bottom;
            PreviewPillBorder.Margin = new Thickness(8, 0, 8, 6);
        }
        else if (RadioPosMouse?.IsChecked == true)
        {
            // 마우스 포인터 위치 기준 (빨간 마우스 포인터 배지 바로 아래에 밀착)
            PreviewPillBorder.HorizontalAlignment = HorizontalAlignment.Left;
            PreviewPillBorder.VerticalAlignment = VerticalAlignment.Top;
            PreviewPillBorder.Margin = new Thickness(95, 36, 8, 0);
        }
        else if (RadioPosFar?.IsChecked == true)
        {
            // 채팅창 시야 확보용 원거리 (+65px)
            PreviewPillBorder.HorizontalAlignment = HorizontalAlignment.Left;
            PreviewPillBorder.VerticalAlignment = VerticalAlignment.Top;
            PreviewPillBorder.Margin = new Thickness(8, 58, 8, 0);
        }
        else if (RadioPosNearby1?.IsChecked == true)
        {
            // 채팅 커서 바로 근처 밀착 (+15px)
            PreviewPillBorder.HorizontalAlignment = HorizontalAlignment.Left;
            PreviewPillBorder.VerticalAlignment = VerticalAlignment.Top;
            PreviewPillBorder.Margin = new Thickness(8, 4, 8, 0);
        }
        else
        {
            // 채팅 커서 기준 넉넉한 간격 (+35px · 기본 권장)
            PreviewPillBorder.HorizontalAlignment = HorizontalAlignment.Left;
            PreviewPillBorder.VerticalAlignment = VerticalAlignment.Top;
            PreviewPillBorder.Margin = new Thickness(8, 24, 8, 0);
        }

        if (PreviewLocationText != null)
            PreviewLocationText.Text = $"📍 표시 위치: {posDesc}";

        if (PreviewSummaryText != null)
            PreviewSummaryText.Text = $"현재 적용됨: 알약 {(int)(pillAlpha * 100)}% · 도킹바 {(int)(statusAlpha * 100)}% · 메모 {(int)(memoAlpha * 100)}% · 크기 {scale}단계 · {posDesc}";
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        ApplyCurrentUiToConfig(saveToDisk: true);
        Close();
    }
}
