namespace BTCTicker
{
    /// <summary>
    /// All user-visible text in English and Japanese. Kept free of UI code so a
    /// unit test can check that both languages cover every string.
    /// Format strings use {0}, {1} placeholders.
    /// </summary>
    public class UiStrings
    {
        public string Connecting;
        public string AtAlertFormat;        // {0} = alert price, {1} = 0.0
        public string SpotAboveFormat;      // {0} = alert price, {1} = percent above current price
        public string SpotBelowFormat;      // {0} = alert price, {1} = percent below current price
        public string OfflineRetrying;
        public string OfflineLastUpdateFormat; // {0} = minutes
        public string Retrying;
        public string MenuSetAlert;
        public string MenuDisplay;
        public string MenuLanguage;
        public string MenuLangAuto;
        public string MenuLangEn;
        public string MenuLangJa;
        public string MenuTheme;
        public string MenuThemeDark;
        public string MenuThemeLight;
        public string MenuSize;
        public string MenuSizeCompact;
        public string MenuSizeLarge;
        public string MenuOpacity;
        public string MenuAlwaysOnTop;
        public string MenuMascot;
        public string MenuSounds;
        public string MenuSoundMove;
        public string MenuSoundTarget;
        public string MenuShowHide;
        public string MenuResetPosition;
        public string MenuAbout;
        public string MenuOpenLog;
        public string MenuExit;
        public string DialogTitle;
        public string DialogLabel;
        public string DialogCurrentFormat;  // {0} = current price
        public string DialogCurrentUnknown;
        public string DialogStepLabel;
        public string DialogQuickSetLabel;
        public string DialogQuickCurrent;
        public string DialogSetAlert;
        public string DialogDistanceAboveFormat; // {0} = percent
        public string DialogDistanceBelowFormat; // {0} = percent
        public string DialogDistanceAtFormat;    // {0} = 0.0
        public string DialogInvalidPrice;
        public string Cancel;
        public string AboutTitle;
        public string AboutBodyFormat;      // {0} = version
        public string BalloonTextFormat;    // {0} = price reached
        public string MenuSignal;
        public string MenuSignalShow;
        public string SignalBuy;
        public string SignalSellHoldCash;
        public string SignalHold;
        public string SignalReasonBreakoutFormat;   // {0} = attempts
        public string SignalReasonExhaustionFormat; // {0} = attempts
        public string SignalReasonAccepted;
        public string SignalReasonBuyRange;
        public string SignalReasonBuyReclaim;
        public string SignalReasonInsideFormat;     // {0} = attempts
        public string SignalReasonGatheringFormat;  // {0} = closed candles so far
        public string SignalZonesFormat; // {0} upper {1} shelf {2} defense {3} lower {4} attempts
        public string SignalZonesAutoPending;
        public string SignalDisclaimer;

        public static UiStrings Get(string lang)
        {
            return lang == "ja" ? Japanese() : English();
        }

        static UiStrings English()
        {
            return new UiStrings
            {
                Connecting = "bitFlyer - connecting...",
                AtAlertFormat = "bitFlyer spot - at your alert price ¥{0} ({1}%)",
                SpotAboveFormat = "bitFlyer spot - alert ¥{0} is {1}% above",
                SpotBelowFormat = "bitFlyer spot - alert ¥{0} is {1}% below",
                OfflineRetrying = "Offline - retrying... (price may be stale)",
                OfflineLastUpdateFormat = "Offline - last update {0} min ago, retrying...",
                Retrying = "bitFlyer - connection retrying...",
                MenuSetAlert = "Set alert price...",
                MenuDisplay = "Display",
                MenuLanguage = "Language",
                MenuLangAuto = "Auto (Windows)",
                MenuLangEn = "English",
                MenuLangJa = "日本語",
                MenuTheme = "Theme",
                MenuThemeDark = "Dark",
                MenuThemeLight = "Light",
                MenuSize = "Size",
                MenuSizeCompact = "Compact",
                MenuSizeLarge = "Large",
                MenuOpacity = "Opacity",
                MenuAlwaysOnTop = "Always on top",
                MenuMascot = "Mascot (Bit)",
                MenuSounds = "Sounds",
                MenuSoundMove = "Price up / down",
                MenuSoundTarget = "Target reached",
                MenuShowHide = "Show / hide ticker",
                MenuResetPosition = "Reset position",
                MenuAbout = "About...",
                MenuOpenLog = "Open log folder",
                MenuExit = "Exit ticker",
                DialogTitle = "Set alert price",
                DialogLabel = "Alert me when BTC/JPY falls to",
                DialogCurrentFormat = "Current price: ¥{0}",
                DialogCurrentUnknown = "Current price: —",
                DialogStepLabel = "Step",
                DialogQuickSetLabel = "Quick set",
                DialogQuickCurrent = "Current",
                DialogSetAlert = "Set alert",
                DialogDistanceAboveFormat = "{0}% above the current price.",
                DialogDistanceBelowFormat = "{0}% below the current price.",
                DialogDistanceAtFormat = "At the current price ({0}%).",
                DialogInvalidPrice = "Please enter a price in yen (numbers only, e.g. 9,200,000).",
                Cancel = "Cancel",
                AboutTitle = "About BTC Ticker",
                AboutBodyFormat = "BTC Ticker JPY  v{0}\n\n" +
                    "Live BTC/JPY price from the public bitFlyer API.\n" +
                    "Not affiliated with bitFlyer. Prices may be delayed; not financial advice.\n" +
                    "No account, no tracking.\n\n" +
                    "Open the privacy policy?",
                BalloonTextFormat = "BTC reached your alert price: ¥{0}",
                MenuSignal = "Signal",
                MenuSignalShow = "Show signal",
                SignalBuy = "BUY",
                SignalSellHoldCash = "SELL / HOLD CASH",
                SignalHold = "HOLD",
                SignalReasonBreakoutFormat = "Upper zone attempted {0}x, never closed above - bottom breakout, hold cash to increase coins",
                SignalReasonExhaustionFormat = "Upper zone attempted {0}x, never closed above - watch the lower pool",
                SignalReasonAccepted = "Closed above the shelf - upside accepted, downside bias off",
                SignalReasonBuyRange = "Price reached your rebuy level",
                SignalReasonBuyReclaim = "Lower pool swept, then closed back above the defense",
                SignalReasonInsideFormat = "Inside the zone (upper attempts: {0})",
                SignalReasonGatheringFormat = "Gathering hourly candles ({0} closed so far)",
                SignalZonesFormat = "Upper ¥{0} / shelf ¥{1} / defense ¥{2} / lower ¥{3} - attempts {4}",
                SignalZonesAutoPending = "Zones: auto, waiting for hourly candles",
                SignalDisclaimer = "Price-only signal, not financial advice - you decide",
            };
        }

        static UiStrings Japanese()
        {
            return new UiStrings
            {
                Connecting = "bitFlyer - 接続中...",
                AtAlertFormat = "bitFlyer現物 - アラート価格 ¥{0} に到達（{1}%）",
                SpotAboveFormat = "bitFlyer現物 - アラート ¥{0} は現在価格より {1}% 上",
                SpotBelowFormat = "bitFlyer現物 - アラート ¥{0} は現在価格より {1}% 下",
                OfflineRetrying = "オフライン - 再接続中...（価格が古い場合があります）",
                OfflineLastUpdateFormat = "オフライン - 最終更新 {0}分前、再接続中...",
                Retrying = "bitFlyer - 接続を再試行中...",
                MenuSetAlert = "アラート価格を設定...",
                MenuDisplay = "表示",
                MenuLanguage = "言語",
                MenuLangAuto = "自動（Windows）",
                MenuLangEn = "English",
                MenuLangJa = "日本語",
                MenuTheme = "テーマ",
                MenuThemeDark = "ダーク",
                MenuThemeLight = "ライト",
                MenuSize = "サイズ",
                MenuSizeCompact = "コンパクト",
                MenuSizeLarge = "大",
                MenuOpacity = "不透明度",
                MenuAlwaysOnTop = "常に手前に表示",
                MenuMascot = "マスコット（Bit）",
                MenuSounds = "サウンド",
                MenuSoundMove = "価格の上昇 / 下降",
                MenuSoundTarget = "目標価格に到達",
                MenuShowHide = "表示 / 非表示",
                MenuResetPosition = "位置をリセット",
                MenuAbout = "バージョン情報...",
                MenuOpenLog = "ログフォルダーを開く",
                MenuExit = "終了",
                DialogTitle = "アラート価格の設定",
                DialogLabel = "BTC/JPY が次の価格まで下がったら通知",
                DialogCurrentFormat = "現在価格： ¥{0}",
                DialogCurrentUnknown = "現在価格： —",
                DialogStepLabel = "刻み",
                DialogQuickSetLabel = "クイック設定",
                DialogQuickCurrent = "現在価格",
                DialogSetAlert = "アラートを設定",
                DialogDistanceAboveFormat = "現在価格より {0}% 上です。",
                DialogDistanceBelowFormat = "現在価格より {0}% 下です。",
                DialogDistanceAtFormat = "現在価格と同じです（{0}%）。",
                DialogInvalidPrice = "価格を円で入力してください（数字のみ、例：9,200,000）。",
                Cancel = "キャンセル",
                AboutTitle = "BTC Ticker について",
                AboutBodyFormat = "BTC Ticker JPY  v{0}\n\n" +
                    "bitFlyer の公開APIから BTC/JPY の現在価格を表示します。\n" +
                    "bitFlyer とは関係のない非公式アプリです。価格は遅延する場合があります。投資助言ではありません。\n" +
                    "アカウント不要、追跡なし。\n\n" +
                    "プライバシーポリシーを開きますか？",
                BalloonTextFormat = "アラート価格に到達しました： ¥{0}",
                MenuSignal = "シグナル",
                MenuSignalShow = "シグナルを表示",
                SignalBuy = "買い",
                SignalSellHoldCash = "売り / 現金で待つ",
                SignalHold = "様子見",
                SignalReasonBreakoutFormat = "上値ゾーンに{0}回挑戦も終値で超えられず - 下抜け、コインを増やすため現金で待つ",
                SignalReasonExhaustionFormat = "上値ゾーンに{0}回挑戦も終値で超えられず - 下のプールに注意",
                SignalReasonAccepted = "棚の上で終値 - 上方向を受け入れ、下げバイアス解除",
                SignalReasonBuyRange = "買い戻し水準に到達",
                SignalReasonBuyReclaim = "下のプールを掃引後、防衛ラインの上で終値",
                SignalReasonInsideFormat = "ゾーン内（上値挑戦： {0}回）",
                SignalReasonGatheringFormat = "時間足を収集中（確定 {0}本）",
                SignalZonesFormat = "上値 ¥{0} / 棚 ¥{1} / 防衛 ¥{2} / 下値 ¥{3} - 挑戦 {4}回",
                SignalZonesAutoPending = "ゾーン： 自動、時間足を待機中",
                SignalDisclaimer = "価格のみのシグナル、投資助言ではありません - 判断はご自身で",
            };
        }
    }
}
