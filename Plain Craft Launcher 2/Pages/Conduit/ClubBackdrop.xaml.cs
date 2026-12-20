using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PCL.Core.App;

namespace PCL;

public partial class ClubBackdrop : UserControl
{
    private static readonly string[] Pictures =
        ["campus-wide.jpg", "campus-walk.jpg", "campus-dorm.jpg", "campus-court.jpg", "campus-gym.jpg", "campus-water.jpg"];
    private readonly DispatcherTimer _carousel = new() { Interval = TimeSpan.FromSeconds(15) };
    private readonly BitmapImage[] _images = new BitmapImage[Pictures.Length];
    private int _index;

    public ClubBackdrop()
    {
        InitializeComponent();
        Loaded += (_, _) => Refresh();
        Unloaded += (_, _) => Pause();
        IsVisibleChanged += (_, _) => { if (IsVisible && IsLoaded) Refresh(); else Pause(); };
        _carousel.Tick += (_, _) => ShowNext();
    }

    private void Refresh()
    {
        Visibility = Config.Preference.Background.ClubHomeSlideshow ? Visibility.Visible : Visibility.Collapsed;
        if (!IsVisible) { Pause(); return; }
        CurrentImage.Source ??= Picture(_index);
        _carousel.Start();
        StartBreathing();
    }

    private void Pause()
    {
        _carousel.Stop();
        // 停止缩放动画，隐藏时不占用渲染线程
        Zoom.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        Zoom.BeginAnimation(ScaleTransform.ScaleYProperty, null);
    }

    /// <summary>
    /// 极慢的呼吸缩放（1.00→1.04，单程 18 秒）。仅在硬件渲染（Tier 2）下启用，并限制为 24 帧，
    /// 软件渲染或远程桌面时保持静止，避免模糊层逐帧重绘造成卡顿。
    /// </summary>
    private void StartBreathing()
    {
        if (RenderCapability.Tier >> 16 < 2) return;
        var breathe = new DoubleAnimation(1.0, 1.04, TimeSpan.FromSeconds(18))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Timeline.SetDesiredFrameRate(breathe, 24);
        Zoom.BeginAnimation(ScaleTransform.ScaleXProperty, breathe);
        Zoom.BeginAnimation(ScaleTransform.ScaleYProperty, breathe);
    }

    private BitmapImage Picture(int index)
    {
        if (_images[index] is { } cached) return cached;
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = new Uri($"pack://application:,,,/Plain Craft Launcher 2;component/Images/Wzbc/{Pictures[index]}");
        image.DecodePixelWidth = 1600;
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();
        image.Freeze();
        return _images[index] = image;
    }

    private void ShowNext()
    {
        PreviousImage.Source = CurrentImage.Source;
        _index = (_index + 1) % Pictures.Length;
        CurrentImage.Source = Picture(_index);
        // 新图在旧图之上淡入，旧图保持不透明，交叉过程中不会露出底色闪烁
        PreviousImage.Opacity = 1;
        var fade = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(1.6))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Timeline.SetDesiredFrameRate(fade, 30);
        CurrentImage.BeginAnimation(OpacityProperty, fade);
    }
}
