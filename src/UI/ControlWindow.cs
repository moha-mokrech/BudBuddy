using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using BudBuddy.Models;

namespace BudBuddy.UI
{
    public class ControlWindow : Window
    {
        public event Action ConnectDisconnectClicked;
        public event Action StereoModeClicked;
        public event Action CallModeClicked;
        public event Action SpeakersModeClicked;
        public event Action MuteToggled;
        public event Action<double> VolumeChanged;
        public event Action<double> BalanceChanged;
        public event Action PrevClicked;
        public event Action PlayPauseClicked;
        public event Action NextClicked;
        public event Action SettingsChanged;
        public event Action<bool> StartupToggled;
        public event Action OpenBluetoothSettingsClicked;
        public event Action OpenSoundSettingsClicked;
        public event Action QuitClicked;

        private TextBlock _titleText;
        private TextBlock _subtitleText;
        private Border _statusBadge;
        private TextBlock _statusBadgeText;
        private Ellipse _statusDot;

        private Button _pinButton;
        private Button _gearButton;

        private Border _leftVisualHost;
        private Border _leftRingHost;
        private TextBlock _leftPctText;
        private TextBlock _leftSubText;

        private Border _rightVisualHost;
        private Border _rightRingHost;
        private TextBlock _rightPctText;
        private TextBlock _rightSubText;

        private Border _caseVisualHost;
        private Border _caseRingHost;
        private TextBlock _casePctText;
        private TextBlock _caseSubText;

        private Button _connectBtn;
        private TextBlock _connectBtnText;
        private Button _stereoBtn;
        private Button _callBtn;
        private Button _speakersBtn;

        private Button _muteBtn;
        private Path _muteIconPath;
        private Slider _volumeSlider;
        private TextBlock _volumeValText;
        private Slider _balanceSlider;
        private TextBlock _balanceValText;

        private TextBlock _mediaTitleText;
        private TextBlock _mediaArtistText;
        private Button _playPauseBtn;
        private Path _playPausePath;

        private Border _settingsDrawer;
        private CheckBox _chkAutoPopup;
        private CheckBox _chkAutoPause;
        private CheckBox _chkStereoLock;
        private CheckBox _chkStartup;

        private bool _updatingUi;
        private bool _isAutoPopup;
        private System.Windows.Threading.DispatcherTimer _autoHideTimer;
        private readonly AppSettings _settings;

        public ControlWindow(AppSettings settings)
        {
            _settings = settings;

            Title = "BudBuddy";
            Width = 382;
            SizeToContent = SizeToContent.Height;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            ShowInTaskbar = false;

            _autoHideTimer = new System.Windows.Threading.DispatcherTimer();
            _autoHideTimer.Interval = TimeSpan.FromSeconds(5);
            _autoHideTimer.Tick += delegate
            {
                _autoHideTimer.Stop();
                if (_isAutoPopup && !_settings.PinWindowOpen && !IsMouseOver)
                {
                    Hide();
                }
            };

            Deactivated += delegate
            {
                if (!_settings.PinWindowOpen)
                {
                    Hide();
                }
            };

            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape)
                {
                    Hide();
                }
            };

            BuildUi();
        }

        private static Brush BrushFromHex(string hex)
        {
            return (Brush)new BrushConverter().ConvertFromString(hex);
        }

        private Style CreateFlatButtonStyle(string bgHex, string hoverHex, string borderHex, double radius)
        {
            var style = new Style(typeof(Button));
            style.Setters.Add(new Setter(Button.BackgroundProperty, BrushFromHex(bgHex)));
            style.Setters.Add(new Setter(Button.ForegroundProperty, Brushes.White));
            style.Setters.Add(new Setter(Button.BorderBrushProperty, BrushFromHex(borderHex)));
            style.Setters.Add(new Setter(Button.BorderThicknessProperty, new Thickness(1)));
            style.Setters.Add(new Setter(Button.CursorProperty, Cursors.Hand));
            style.Setters.Add(new Setter(Button.FocusVisualStyleProperty, null));

            var template = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.Name = "bd";
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            borderFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            borderFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            var cpFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            cpFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cpFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(cpFactory);
            template.VisualTree = borderFactory;

            var hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushFromHex(hoverHex), "bd"));
            template.Triggers.Add(hoverTrigger);

            var disabledTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45));
            template.Triggers.Add(disabledTrigger);

            style.Setters.Add(new Setter(Button.TemplateProperty, template));
            return style;
        }

        private static Path MakeGlyph(string geomData, double width, double height, string hexColor)
        {
            return new Path
            {
                Data = Geometry.Parse(geomData),
                Fill = BrushFromHex(hexColor),
                Width = width,
                Height = height,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        private const string GlyphSpeaker = "M2,6 L5,6 L9,2.5 L9,13.5 L5,10 L2,10 Z M11.5,4.8 C12.8,5.8 13.5,6.8 13.5,8 C13.5,9.2 12.8,10.2 11.5,11.2 L10.6,10.1 C11.5,9.4 12,8.7 12,8 C12,7.3 11.5,6.6 10.6,5.9 Z";
        private const string GlyphMuted = "M2,6 L5,6 L9,2.5 L9,13.5 L5,10 L2,10 Z M11.2,5.5 L12.1,4.6 L13.6,6.9 L15.1,4.6 L16,5.5 L14.4,8 L16,10.5 L15.1,11.4 L13.6,9.1 L12.1,11.4 L11.2,10.5 L12.8,8 Z";
        private const string GlyphPlay = "M3,2 L12,8 L3,14 Z";
        private const string GlyphPause = "M3,2 L6,2 L6,14 L3,14 Z M9,2 L12,2 L12,14 L9,14 Z";
        private const string GlyphPrev = "M2,2 L4,2 L4,14 L2,14 Z M13,2 L5.5,8 L13,14 Z";
        private const string GlyphNext = "M2,2 L9.5,8 L2,14 Z M11,2 L13,2 L13,14 L11,14 Z";

        private Style CreateCleanSliderStyle(string accentHex, bool centeredTrack)
        {
            string fillBg = centeredTrack ? "Transparent" : accentHex;
            string centerTick = centeredTrack
                ? "<Border Width='2' Height='11' CornerRadius='1' Background='#66FFFFFF' HorizontalAlignment='Center' VerticalAlignment='Center'/>"
                : "";
            string xaml =
                "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Slider'>" +
                "<Setter Property='Focusable' Value='False'/>" +
                "<Setter Property='Cursor' Value='Hand'/>" +
                "<Setter Property='Template'>" +
                "<Setter.Value>" +
                "<ControlTemplate TargetType='Slider'>" +
                "<Grid VerticalAlignment='Center' Height='22'>" +
                "<Border Height='5' CornerRadius='2.5' Background='#28FFFFFF' VerticalAlignment='Center'/>" +
                centerTick +
                "<Track x:Name='PART_Track' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>" +
                "<Track.DecreaseRepeatButton>" +
                "<RepeatButton Command='Slider.DecreaseLarge'>" +
                "<RepeatButton.Template><ControlTemplate TargetType='RepeatButton'>" +
                "<Border Height='5' CornerRadius='2.5' Background='" + fillBg + "'/>" +
                "</ControlTemplate></RepeatButton.Template>" +
                "</RepeatButton>" +
                "</Track.DecreaseRepeatButton>" +
                "<Track.IncreaseRepeatButton>" +
                "<RepeatButton Command='Slider.IncreaseLarge'>" +
                "<RepeatButton.Template><ControlTemplate TargetType='RepeatButton'>" +
                "<Border Height='5' Background='Transparent'/>" +
                "</ControlTemplate></RepeatButton.Template>" +
                "</RepeatButton>" +
                "</Track.IncreaseRepeatButton>" +
                "<Track.Thumb>" +
                "<Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'>" +
                "<Ellipse Width='14' Height='14' Fill='White' Stroke='#44000000' StrokeThickness='1'/>" +
                "</ControlTemplate></Thumb.Template></Thumb>" +
                "</Track.Thumb>" +
                "</Track>" +
                "</Grid>" +
                "</ControlTemplate>" +
                "</Setter.Value>" +
                "</Setter>" +
                "</Style>";
            return (Style)System.Windows.Markup.XamlReader.Parse(xaml);
        }

        private void BuildUi()
        {
            var outerMargin = new Border();
            outerMargin.Padding = new Thickness(12);

            var rootCard = new Border();
            rootCard.Background = BrushFromHex("#F4161920");
            rootCard.BorderBrush = BrushFromHex("#2EFFFFFF");
            rootCard.BorderThickness = new Thickness(1);
            rootCard.CornerRadius = new CornerRadius(18);
            rootCard.Padding = new Thickness(16);
            rootCard.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 24,
                ShadowDepth = 6,
                Opacity = 0.55
            };

            var stack = new StackPanel();

            var header = new Grid();
            header.Background = Brushes.Transparent;
            header.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { DragMove(); } catch { }
                }
            };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            header.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            _titleText = new TextBlock
            {
                Text = "BudBuddy",
                Foreground = Brushes.White,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                FontFamily = new FontFamily("Segoe UI"),
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetRow(_titleText, 0);
            Grid.SetColumn(_titleText, 0);
            header.Children.Add(_titleText);

            var subRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 0) };
            _statusBadge = new Border
            {
                Background = BrushFromHex("#1FFFFFFF"),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(7, 2, 8, 2),
                Margin = new Thickness(0, 0, 7, 0)
            };
            var badgeStack = new StackPanel { Orientation = Orientation.Horizontal };
            _statusDot = new Ellipse
            {
                Width = 7,
                Height = 7,
                Fill = BrushFromHex("#8E8E93"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            };
            _statusBadgeText = new TextBlock
            {
                Text = "Scanning...",
                Foreground = BrushFromHex("#D6DCE6"),
                FontSize = 11,
                FontWeight = FontWeights.Medium
            };
            badgeStack.Children.Add(_statusDot);
            badgeStack.Children.Add(_statusBadgeText);
            _statusBadge.Child = badgeStack;
            subRow.Children.Add(_statusBadge);

            _subtitleText = new TextBlock
            {
                Text = "",
                Foreground = BrushFromHex("#8E96A4"),
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            subRow.Children.Add(_subtitleText);
            Grid.SetRow(subRow, 1);
            Grid.SetColumn(subRow, 0);
            Grid.SetColumnSpan(subRow, 2);
            header.Children.Add(subRow);

            var hdrBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
            var iconBtnStyle = CreateFlatButtonStyle("#14FFFFFF", "#2AFFFFFF", "#18FFFFFF", 8);

            _pinButton = new Button
            {
                Content = "Pin",
                Style = iconBtnStyle,
                FontSize = 10.5,
                Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(0, 0, 5, 0),
                ToolTip = "Keep window pinned open"
            };
            _pinButton.Click += delegate
            {
                _settings.PinWindowOpen = !_settings.PinWindowOpen;
                _settings.Save();
                UpdatePinVisual();
            };
            hdrBtns.Children.Add(_pinButton);

            _gearButton = new Button
            {
                Content = "Settings",
                Style = iconBtnStyle,
                FontSize = 10.5,
                Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(0, 0, 5, 0),
                ToolTip = "Toggle settings"
            };
            _gearButton.Click += delegate
            {
                _settingsDrawer.Visibility = _settingsDrawer.Visibility == Visibility.Visible
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            };
            hdrBtns.Children.Add(_gearButton);

            var closeBtn = new Button
            {
                Content = "✕",
                Style = iconBtnStyle,
                FontSize = 11,
                Width = 26,
                Height = 24,
                ToolTip = "Hide to tray"
            };
            closeBtn.Click += delegate { Hide(); };
            hdrBtns.Children.Add(closeBtn);

            Grid.SetColumn(hdrBtns, 1);
            header.Children.Add(hdrBtns);
            stack.Children.Add(header);

            var batCard = new Border
            {
                Background = BrushFromHex("#12FFFFFF"),
                BorderBrush = BrushFromHex("#1AFFFFFF"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(10, 12, 10, 12),
                Margin = new Thickness(0, 12, 0, 0)
            };
            var batGrid = new Grid();
            batGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            batGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            batGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            batGrid.Children.Add(BuildPodColumn(0, "LEFT", out _leftVisualHost, out _leftRingHost, out _leftPctText, out _leftSubText));
            batGrid.Children.Add(BuildPodColumn(1, "RIGHT", out _rightVisualHost, out _rightRingHost, out _rightPctText, out _rightSubText));
            batGrid.Children.Add(BuildPodColumn(2, "CASE", out _caseVisualHost, out _caseRingHost, out _casePctText, out _caseSubText));

            batCard.Child = batGrid;
            stack.Children.Add(batCard);

            var actionGrid = new Grid { Margin = new Thickness(0, 10, 0, 0) };
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _connectBtn = new Button
            {
                Style = CreateFlatButtonStyle("#FF0A84FF", "#FF2E97FF", "#33FFFFFF", 11),
                Padding = new Thickness(10, 9, 10, 9)
            };
            _connectBtnText = new TextBlock { Text = "Connect", FontSize = 12, FontWeight = FontWeights.SemiBold };
            _connectBtn.Content = _connectBtnText;
            _connectBtn.Click += delegate { if (ConnectDisconnectClicked != null) ConnectDisconnectClicked(); };
            Grid.SetColumn(_connectBtn, 0);
            actionGrid.Children.Add(_connectBtn);

            _stereoBtn = new Button
            {
                Content = "Stereo HQ",
                Style = CreateFlatButtonStyle("#18FFFFFF", "#2BFFFFFF", "#22FFFFFF", 11),
                FontSize = 11.5,
                FontWeight = FontWeights.Medium,
                Padding = new Thickness(8, 9, 8, 9),
                ToolTip = "Use A2DP Stereo + PC Mic (prevents muffled call audio)"
            };
            _stereoBtn.Click += delegate { if (StereoModeClicked != null) StereoModeClicked(); };
            Grid.SetColumn(_stereoBtn, 2);
            actionGrid.Children.Add(_stereoBtn);

            _callBtn = new Button
            {
                Content = "Call Mic",
                Style = CreateFlatButtonStyle("#18FFFFFF", "#2BFFFFFF", "#22FFFFFF", 11),
                FontSize = 11.5,
                FontWeight = FontWeights.Medium,
                Padding = new Thickness(8, 9, 8, 9),
                ToolTip = "Switch output & mic to AirPods Hands-Free"
            };
            _callBtn.Click += delegate { if (CallModeClicked != null) CallModeClicked(); };
            Grid.SetColumn(_callBtn, 4);
            actionGrid.Children.Add(_callBtn);

            stack.Children.Add(actionGrid);

            _speakersBtn = new Button
            {
                Content = "Switch Output to PC Speakers",
                Style = CreateFlatButtonStyle("#10FFFFFF", "#20FFFFFF", "#14FFFFFF", 9),
                FontSize = 11,
                Foreground = BrushFromHex("#B8C0CC"),
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 7, 0, 0)
            };
            _speakersBtn.Click += delegate { if (SpeakersModeClicked != null) SpeakersModeClicked(); };
            stack.Children.Add(_speakersBtn);

            var audioCard = new Border
            {
                Background = BrushFromHex("#12FFFFFF"),
                BorderBrush = BrushFromHex("#1AFFFFFF"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 10, 0, 0)
            };
            var audioStack = new StackPanel();

            var volRow = new Grid();
            volRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            volRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            volRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });

            _muteBtn = new Button
            {
                Style = CreateFlatButtonStyle("#16FFFFFF", "#28FFFFFF", "#18FFFFFF", 8),
                Width = 30,
                Height = 26,
                Margin = new Thickness(0, 0, 8, 0),
                ToolTip = "Mute / Unmute"
            };
            _muteIconPath = MakeGlyph(GlyphSpeaker, 14, 13, "#FFFFFFFF");
            _muteBtn.Content = _muteIconPath;
            _muteBtn.Click += delegate { if (MuteToggled != null) MuteToggled(); };
            Grid.SetColumn(_muteBtn, 0);
            volRow.Children.Add(_muteBtn);

            _volumeSlider = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Style = CreateCleanSliderStyle("#FF0A84FF", false),
                VerticalAlignment = VerticalAlignment.Center
            };
            _volumeSlider.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
            {
                if (_updatingUi) return;
                _volumeValText.Text = string.Format("{0:0}%", e.NewValue);
                if (VolumeChanged != null) VolumeChanged(e.NewValue / 100.0);
            };
            Grid.SetColumn(_volumeSlider, 1);
            volRow.Children.Add(_volumeSlider);

            _volumeValText = new TextBlock
            {
                Text = "100%",
                Foreground = BrushFromHex("#D6DCE6"),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_volumeValText, 2);
            volRow.Children.Add(_volumeValText);
            audioStack.Children.Add(volRow);

            var balRow = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            balRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) });
            balRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            balRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });

            var balLabel = new TextBlock
            {
                Text = "L / R",
                Foreground = BrushFromHex("#8E96A4"),
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(balLabel, 0);
            balRow.Children.Add(balLabel);

            _balanceSlider = new Slider
            {
                Minimum = -1.0,
                Maximum = 1.0,
                Value = 0.0,
                SmallChange = 0.05,
                LargeChange = 0.2,
                Style = CreateCleanSliderStyle("#FF30D158", true),
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = "Click Center label to reset"
            };
            _balanceSlider.ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e)
            {
                if (_updatingUi) return;
                double b = Math.Abs(e.NewValue) < 0.06 ? 0.0 : e.NewValue;
                _balanceValText.Text = FormatBalance(b);
                if (BalanceChanged != null) BalanceChanged(b);
            };
            Grid.SetColumn(_balanceSlider, 1);
            balRow.Children.Add(_balanceSlider);

            _balanceValText = new TextBlock
            {
                Text = "Center",
                Foreground = BrushFromHex("#8E96A4"),
                FontSize = 10.5,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "Click to center balance"
            };
            _balanceValText.MouseLeftButtonDown += delegate
            {
                _balanceSlider.Value = 0.0;
            };
            Grid.SetColumn(_balanceValText, 2);
            balRow.Children.Add(_balanceValText);
            audioStack.Children.Add(balRow);

            audioCard.Child = audioStack;
            stack.Children.Add(audioCard);

            var mediaCard = new Border
            {
                Background = BrushFromHex("#12FFFFFF"),
                BorderBrush = BrushFromHex("#1AFFFFFF"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(12, 9, 12, 9),
                Margin = new Thickness(0, 9, 0, 0)
            };
            var mediaGrid = new Grid();
            mediaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            mediaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var mediaInfoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            _mediaTitleText = new TextBlock
            {
                Text = "No active media",
                Foreground = Brushes.White,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _mediaArtistText = new TextBlock
            {
                Text = "Windows Media Controls ready",
                Foreground = BrushFromHex("#8E96A4"),
                FontSize = 10.5,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 1, 0, 0)
            };
            mediaInfoStack.Children.Add(_mediaTitleText);
            mediaInfoStack.Children.Add(_mediaArtistText);
            Grid.SetColumn(mediaInfoStack, 0);
            mediaGrid.Children.Add(mediaInfoStack);

            var mediaBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var mediaBtnStyle = CreateFlatButtonStyle("#18FFFFFF", "#30FFFFFF", "#18FFFFFF", 14);

            var prevBtn = new Button { Content = MakeGlyph(GlyphPrev, 11, 11, "#FFFFFFFF"), Style = mediaBtnStyle, Width = 28, Height = 28, Margin = new Thickness(0, 0, 5, 0) };
            prevBtn.Click += delegate { if (PrevClicked != null) PrevClicked(); };
            mediaBtns.Children.Add(prevBtn);

            _playPauseBtn = new Button { Style = mediaBtnStyle, Width = 32, Height = 32, Margin = new Thickness(0, 0, 5, 0) };
            _playPausePath = MakeGlyph(GlyphPlay, 12, 12, "#FFFFFFFF");
            _playPauseBtn.Content = _playPausePath;
            _playPauseBtn.Click += delegate { if (PlayPauseClicked != null) PlayPauseClicked(); };
            mediaBtns.Children.Add(_playPauseBtn);

            var nextBtn = new Button { Content = MakeGlyph(GlyphNext, 11, 11, "#FFFFFFFF"), Style = mediaBtnStyle, Width = 28, Height = 28 };
            nextBtn.Click += delegate { if (NextClicked != null) NextClicked(); };
            mediaBtns.Children.Add(nextBtn);

            Grid.SetColumn(mediaBtns, 1);
            mediaGrid.Children.Add(mediaBtns);
            mediaCard.Child = mediaGrid;
            stack.Children.Add(mediaCard);

            _settingsDrawer = new Border
            {
                Visibility = Visibility.Collapsed,
                Background = BrushFromHex("#10FFFFFF"),
                BorderBrush = BrushFromHex("#18FFFFFF"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 9, 0, 0)
            };
            var setStack = new StackPanel();

            _chkAutoPopup = CreateSettingCheckbox("Auto-popup when case lid opens", _settings.AutoPopupOnCaseOpen);
            _chkAutoPopup.Click += delegate { _settings.AutoPopupOnCaseOpen = _chkAutoPopup.IsChecked == true; _settings.Save(); if (SettingsChanged != null) SettingsChanged(); };
            setStack.Children.Add(_chkAutoPopup);

            _chkStereoLock = CreateSettingCheckbox("Auto-switch to Stereo HQ on connect", _settings.KeepStereoLockOnConnect);
            _chkStereoLock.Click += delegate { _settings.KeepStereoLockOnConnect = _chkStereoLock.IsChecked == true; _settings.Save(); if (SettingsChanged != null) SettingsChanged(); };
            setStack.Children.Add(_chkStereoLock);

            _chkAutoPause = CreateSettingCheckbox("Auto-pause media when removed from ear", _settings.AutoPauseWhenRemoved);
            _chkAutoPause.Click += delegate { _settings.AutoPauseWhenRemoved = _chkAutoPause.IsChecked == true; _settings.Save(); if (SettingsChanged != null) SettingsChanged(); };
            setStack.Children.Add(_chkAutoPause);

            _chkStartup = CreateSettingCheckbox("Launch BudBuddy at Windows startup", false);
            _chkStartup.Click += delegate { if (StartupToggled != null) StartupToggled(_chkStartup.IsChecked == true); };
            setStack.Children.Add(_chkStartup);

            var linkRow = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            linkRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            linkRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            linkRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            linkRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            linkRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var linkStyle = CreateFlatButtonStyle("#14FFFFFF", "#26FFFFFF", "#18FFFFFF", 8);
            var btLinkBtn = new Button { Content = "Bluetooth Settings", Style = linkStyle, FontSize = 10.5, Padding = new Thickness(6, 5, 6, 5) };
            btLinkBtn.Click += delegate { if (OpenBluetoothSettingsClicked != null) OpenBluetoothSettingsClicked(); };
            Grid.SetColumn(btLinkBtn, 0);
            linkRow.Children.Add(btLinkBtn);

            var sndLinkBtn = new Button { Content = "Sound Settings", Style = linkStyle, FontSize = 10.5, Padding = new Thickness(6, 5, 6, 5) };
            sndLinkBtn.Click += delegate { if (OpenSoundSettingsClicked != null) OpenSoundSettingsClicked(); };
            Grid.SetColumn(sndLinkBtn, 2);
            linkRow.Children.Add(sndLinkBtn);

            var quitBtn = new Button
            {
                Content = "Quit",
                Style = CreateFlatButtonStyle("#28FF453A", "#44FF453A", "#44FF453A", 8),
                FontSize = 10.5,
                Padding = new Thickness(10, 5, 10, 5)
            };
            quitBtn.Click += delegate { if (QuitClicked != null) QuitClicked(); };
            Grid.SetColumn(quitBtn, 4);
            linkRow.Children.Add(quitBtn);
            setStack.Children.Add(linkRow);

            var noteText = new TextBlock
            {
                Text = "BudBuddy • ANC / Transparency: Press & hold an AirPod stem to cycle noise modes (Windows blocks user-mode L2CAP PSM 0x1001 without a kernel driver).",
                Foreground = BrushFromHex("#828B99"),
                FontSize = 10,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 0)
            };
            setStack.Children.Add(noteText);

            _settingsDrawer.Child = setStack;
            stack.Children.Add(_settingsDrawer);

            rootCard.Child = stack;
            outerMargin.Child = rootCard;
            Content = outerMargin;

            UpdatePinVisual();
        }

        private CheckBox CreateSettingCheckbox(string label, bool initial)
        {
            return new CheckBox
            {
                Content = label,
                IsChecked = initial,
                Foreground = BrushFromHex("#D6DCE6"),
                FontSize = 11.5,
                Margin = new Thickness(0, 3, 0, 3),
                Cursor = Cursors.Hand
            };
        }

        private UIElement BuildPodColumn(int col, string label, out Border visualHost, out Border ringHost, out TextBlock pctText, out TextBlock subText)
        {
            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            Grid.SetColumn(stack, col);

            var artGrid = new Grid { Width = 72, Height = 72, HorizontalAlignment = HorizontalAlignment.Center };
            ringHost = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            visualHost = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            artGrid.Children.Add(ringHost);
            artGrid.Children.Add(visualHost);
            stack.Children.Add(artGrid);

            pctText = new TextBlock
            {
                Text = "—",
                Foreground = Brushes.White,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0)
            };
            stack.Children.Add(pctText);

            subText = new TextBlock
            {
                Text = label,
                Foreground = BrushFromHex("#8E96A4"),
                FontSize = 10.5,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 1, 0, 0)
            };
            stack.Children.Add(subText);

            return stack;
        }

        private static string FormatBalance(double b)
        {
            if (Math.Abs(b) < 0.06) return "Center";
            if (b < 0) return string.Format("L {0:0}%", Math.Abs(b) * 100);
            return string.Format("R {0:0}%", b * 100);
        }

        private void UpdatePinVisual()
        {
            if (_settings.PinWindowOpen)
            {
                _pinButton.Background = BrushFromHex("#330A84FF");
                _pinButton.BorderBrush = BrushFromHex("#880A84FF");
                _pinButton.Content = "Pinned";
            }
            else
            {
                _pinButton.Background = BrushFromHex("#14FFFFFF");
                _pinButton.BorderBrush = BrushFromHex("#18FFFFFF");
                _pinButton.Content = "Pin";
            }
        }

        public void PositionNearTray()
        {
            UpdateLayout();
            var wa = SystemParameters.WorkArea;
            double w = ActualWidth > 0 ? ActualWidth : Width;
            double h = ActualHeight > 0 ? ActualHeight : 430;
            Left = Math.Max(wa.Left + 8, wa.Right - w - 8);
            Top = Math.Max(wa.Top + 8, wa.Bottom - h - 8);
        }

        public void ShowFlyout(bool autoPopup)
        {
            _isAutoPopup = autoPopup;
            _autoHideTimer.Stop();

            if (!IsVisible)
            {
                Opacity = 0;
                Show();
                PositionNearTray();
                var anim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150));
                BeginAnimation(UIElement.OpacityProperty, anim);
            }
            else
            {
                PositionNearTray();
            }

            if (!autoPopup)
            {
                Activate();
            }
            else if (!_settings.PinWindowOpen)
            {
                _autoHideTimer.Start();
            }
        }

        public void UpdateState(
            PairedAirPodsDevice paired,
            AirPodsTelemetry telemetry,
            int? cachedCaseBat,
            AudioStateSnapshot audio,
            MediaSnapshot media,
            bool startupEnabled,
            bool isBusyConnect)
        {
            _updatingUi = true;
            try
            {
                _chkAutoPopup.IsChecked = _settings.AutoPopupOnCaseOpen;
                _chkAutoPause.IsChecked = _settings.AutoPauseWhenRemoved;
                _chkStereoLock.IsChecked = _settings.KeepStereoLockOnConnect;
                _chkStartup.IsChecked = startupEnabled;

                string name = paired != null && !string.IsNullOrEmpty(paired.FriendlyName)
                    ? paired.FriendlyName
                    : (telemetry != null ? telemetry.ModelName : "BudBuddy");
                _titleText.Text = name;

                bool connected = paired != null && paired.IsBluetoothConnected;
                if (connected && audio != null && audio.IsCallModeActive)
                {
                    _statusDot.Fill = BrushFromHex("#FF9F0A");
                    _statusBadgeText.Text = "Connected • Call Mode";
                }
                else if (connected)
                {
                    _statusDot.Fill = BrushFromHex("#30D158");
                    _statusBadgeText.Text = "Connected • Stereo";
                }
                else if (telemetry != null)
                {
                    _statusDot.Fill = BrushFromHex("#0A84FF");
                    _statusBadgeText.Text = "Nearby (Standby)";
                }
                else
                {
                    _statusDot.Fill = BrushFromHex("#8E8E93");
                    _statusBadgeText.Text = "Disconnected";
                }

                if (telemetry != null)
                {
                    int ageSec = (int)Math.Max(0, (DateTime.UtcNow - telemetry.TimestampUtc).TotalSeconds);
                    _subtitleText.Text = string.Format("{0} • {1} dBm{2}",
                        telemetry.ModelName,
                        telemetry.RssiDbm,
                        ageSec > 5 ? string.Format(" ({0}s ago)", ageSec) : "");
                }
                else if (paired != null)
                {
                    _subtitleText.Text = AirPodsCatalog.Lookup(paired.ProductId).DisplayName;
                }
                else
                {
                    _subtitleText.Text = "No paired AirPods found";
                }

                AirPodsModelKind kind = telemetry != null
                    ? telemetry.ModelKind
                    : (paired != null ? AirPodsCatalog.Lookup(paired.ProductId).Kind : AirPodsModelKind.AirPodsPro);

                int? lBat = telemetry != null ? telemetry.LeftBattery : null;
                bool lChg = telemetry != null && telemetry.LeftCharging;
                bool lEar = telemetry != null && telemetry.LeftInEar;
                _leftRingHost.Child = AirPodsArtwork.BuildBatteryRing(lBat, lChg, 68);
                _leftVisualHost.Child = AirPodsArtwork.BuildPodVisual(true, lBat.HasValue, kind);
                _leftPctText.Text = lBat.HasValue ? string.Format("{0}%{1}", lBat.Value, lChg ? " ⚡" : "") : "—";
                _leftSubText.Text = lChg ? "LEFT • Charging" : (lEar ? "LEFT • In Ear" : (lBat.HasValue ? "LEFT • Active" : "LEFT • Standby"));

                int? rBat = telemetry != null ? telemetry.RightBattery : null;
                bool rChg = telemetry != null && telemetry.RightCharging;
                bool rEar = telemetry != null && telemetry.RightInEar;
                _rightRingHost.Child = AirPodsArtwork.BuildBatteryRing(rBat, rChg, 68);
                _rightVisualHost.Child = AirPodsArtwork.BuildPodVisual(false, rBat.HasValue, kind);
                _rightPctText.Text = rBat.HasValue ? string.Format("{0}%{1}", rBat.Value, rChg ? " ⚡" : "") : "—";
                _rightSubText.Text = rChg ? "RIGHT • Charging" : (rEar ? "RIGHT • In Ear" : (rBat.HasValue ? "RIGHT • Active" : "RIGHT • Standby"));

                int? cBat = telemetry != null ? telemetry.CaseBattery : null;
                int? cDisplay = cBat.HasValue ? cBat : cachedCaseBat;
                bool cChg = telemetry != null && telemetry.CaseCharging;
                bool lidOpen = telemetry != null && telemetry.LidOpen;
                _caseRingHost.Child = AirPodsArtwork.BuildBatteryRing(cDisplay, cChg, 68);
                _caseVisualHost.Child = AirPodsArtwork.BuildCaseVisual(cDisplay.HasValue, lidOpen, cChg, cDisplay);
                _casePctText.Text = cDisplay.HasValue ? string.Format("{0}%{1}", cDisplay.Value, cChg ? " ⚡" : "") : "—";
                _caseSubText.Text = cChg ? "CASE • Charging" : (lidOpen ? "CASE • Lid Open" : (cDisplay.HasValue ? "CASE • Last Seen" : "CASE • Closed"));

                _connectBtn.IsEnabled = paired != null && !isBusyConnect;
                if (isBusyConnect)
                {
                    _connectBtnText.Text = connected ? "Disconnecting..." : "Connecting...";
                }
                else
                {
                    _connectBtnText.Text = connected ? "Disconnect" : "Connect AirPods";
                    _connectBtn.Background = BrushFromHex(connected ? "#28FF453A" : "#FF0A84FF");
                }

                _stereoBtn.IsEnabled = connected;
                _callBtn.IsEnabled = connected && paired != null && !string.IsNullOrEmpty(paired.HfpCaptureEndpointId);
                _stereoBtn.BorderBrush = BrushFromHex(audio != null && audio.IsStereoActive && audio.IsDefaultOutputAirPods ? "#FF30D158" : "#22FFFFFF");
                _callBtn.BorderBrush = BrushFromHex(audio != null && audio.IsCallModeActive ? "#FFFF9F0A" : "#22FFFFFF");

                if (audio != null && !string.IsNullOrEmpty(audio.AlternateOutputName))
                {
                    _speakersBtn.IsEnabled = true;
                    _speakersBtn.Content = audio.IsDefaultOutputAirPods
                        ? string.Format("Switch Output to {0}", audio.AlternateOutputName)
                        : string.Format("Active Output: {0}", audio.ActiveOutputName ?? audio.AlternateOutputName);
                }
                else
                {
                    _speakersBtn.IsEnabled = false;
                    _speakersBtn.Content = "No alternate speaker active";
                }

                if (audio != null)
                {
                    if (!_volumeSlider.IsMouseCaptureWithin)
                    {
                        _volumeSlider.Value = audio.VolumePercent;
                        _volumeValText.Text = string.Format("{0:0}%", audio.VolumePercent);
                    }
                    _muteIconPath.Data = Geometry.Parse(audio.IsMuted ? GlyphMuted : GlyphSpeaker);
                    _muteIconPath.Fill = BrushFromHex(audio.IsMuted ? "#FFFF453A" : "#FFFFFFFF");

                    double maxCh = Math.Max(audio.LeftChannelScalar, audio.RightChannelScalar);
                    double bal = 0.0;
                    if (maxCh > 0.02)
                    {
                        if (audio.LeftChannelScalar >= audio.RightChannelScalar)
                        {
                            bal = -(1.0 - (audio.RightChannelScalar / audio.LeftChannelScalar));
                        }
                        else
                        {
                            bal = 1.0 - (audio.LeftChannelScalar / audio.RightChannelScalar);
                        }
                    }
                    if (!_balanceSlider.IsMouseCaptureWithin)
                    {
                        _balanceSlider.Value = bal;
                        _balanceValText.Text = FormatBalance(bal);
                    }
                }

                if (media != null && media.HasSession && (!string.IsNullOrEmpty(media.Title) || !string.IsNullOrEmpty(media.Artist)))
                {
                    _mediaTitleText.Text = string.IsNullOrEmpty(media.Title) ? "Playing Media" : media.Title;
                    _mediaArtistText.Text = string.IsNullOrEmpty(media.Artist)
                        ? (media.SourceApp ?? "")
                        : (string.IsNullOrEmpty(media.SourceApp) ? media.Artist : string.Format("{0} • {1}", media.Artist, media.SourceApp));
                    _playPausePath.Data = Geometry.Parse(media.IsPlaying ? GlyphPause : GlyphPlay);
                }
                else
                {
                    _mediaTitleText.Text = "No active media";
                    _mediaArtistText.Text = "Play / Pause controls ready";
                    _playPausePath.Data = Geometry.Parse(GlyphPlay);
                }
            }
            finally
            {
                _updatingUi = false;
            }
        }
    }
}
