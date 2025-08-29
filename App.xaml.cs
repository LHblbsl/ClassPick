using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System;

namespace testdemo
{
    public partial class App : Application
    {
        // 将字段声明为可为null
        private MainWindow? _mainWindow;
        private SecondWindow? _secondWindow;
        public static AppSettings CurrentSettings { get; private set; }
        private Settings? _settingsWindow;
        private NumberSettingsWindow? _numberSettingsWindow;
        // 添加一个公共属性来暴露 SecondWindow 实例
        public SecondWindow? SecondWindowInstance => _secondWindow;

        // 启动页窗口
        private SplashScreenWindow? _splashScreen;

        private void Application_Startup(object sender, StartupEventArgs e)
        {
            // 先显示启动页
            ShowSplashScreen();

            // 注册全局事件处理器来修复ScrollViewer问题
            EventManager.RegisterClassHandler(typeof(ScrollViewer),
                FrameworkElement.LoadedEvent,
                new RoutedEventHandler(OnScrollViewerLoaded));

            // 等待蓝条动画完成后开始初始化
            if (_splashScreen != null)
            {
                _splashScreen.OnProgressCompleted += () =>
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        InitializeMainApplication();
                    }));
                };
            }
        }

        private void ShowSplashScreen()
        {
            _splashScreen = new SplashScreenWindow();
            _splashScreen.Show();
        }

        private void InitializeMainApplication()
        {
            // 更新启动页日志
            _splashScreen?.UpdateLog("正在加载设置...");

            // 加载设置
            var settings = DataService.LoadSettings();
            App.CurrentSettings = settings;

            // 确保StudentList不为null
            // 确保StudentList不为null，并且正确加载头像可见性设置
            if (settings.StudentList == null)
            {
                settings.StudentList = new Dictionary<int, StudentInfo>();
            }
            else
            {
                // 确保所有学生的头像可见性设置正确加载
                foreach (var student in settings.StudentList)
                {
                    if (student.Value != null)
                    {
                        // 确保 IsAvatarVisible 有默认值
                        student.Value.IsAvatarVisible = student.Value.IsAvatarVisible;
                    }
                }
            }

            _splashScreen?.UpdateLog("正在初始化主窗口...");

            // 初始化主窗口
            _mainWindow = new MainWindow();

            // 应用主题颜色到主窗口
            _mainWindow.UpdateThemeColor(settings.ThemeColor.ToMediaColor());

            _splashScreen?.UpdateLog("正在初始化抽奖窗口...");

            // 初始化第二个窗口，并立即加载学生数据
            _secondWindow = new SecondWindow(_mainWindow);
            _secondWindow.UpdateThemeColor(settings.ThemeColor.ToMediaColor());
            _secondWindow.LoadStudentData(settings.StudentList);

            // 历史记录已经在 DrawHistoryManager 构造函数中自动加载
            _secondWindow.LoadStudentData(settings.StudentList);

            _splashScreen?.UpdateLog("正在初始化设置窗口...");

            // 初始化设置窗口
            _settingsWindow = new Settings();
            _settingsWindow.LoadStudentDataFromSettings();

            // 事件订阅
            if (_mainWindow != null)
            {
                _mainWindow.OnStartClicked -= ShowSecondWindow;
                _mainWindow.OnStartClicked += ShowSecondWindow;

                _mainWindow.OnSettingsClicked -= ShowSettingsWindow;
                _mainWindow.OnSettingsClicked += ShowSettingsWindow;
            }

            _splashScreen?.UpdateLog("启动完成...");

            // 延迟关闭启动页并显示主窗口
            DispatcherTimer closeTimer = new DispatcherTimer();
            closeTimer.Interval = TimeSpan.FromMilliseconds(500);
            closeTimer.Tick += (s, args) =>
            {
                closeTimer.Stop();
                CloseSplashScreenAndShowMainWindow();
            };
            closeTimer.Start();
        }

        private void CloseSplashScreenAndShowMainWindow()
        {
            if (_splashScreen != null)
            {
                // 启动退出动画
                _splashScreen.StartExitAnimation(() =>
                {
                    _splashScreen.Close();
                    _mainWindow?.Show();
                });
            }
            else
            {
                _mainWindow?.Show();
            }
        }

        private void OnScrollViewerLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is ScrollViewer scrollViewer &&
                scrollViewer.Name == "historyScrollViewer")
            {
                // 延迟执行，确保模板已加载
                scrollViewer.Dispatcher.BeginInvoke(new System.Action(() =>
                {
                    FixScrollViewerTemplate(scrollViewer);
                }), DispatcherPriority.ApplicationIdle);
            }
        }

        private void FixScrollViewerTemplate(ScrollViewer scrollViewer)
        {
            try
            {
                // 获取垂直滚动条
                var scrollBar = scrollViewer.Template?.FindName("PART_VerticalScrollBar", scrollViewer) as ScrollBar;
                if (scrollBar != null)
                {
                    // 获取主题颜色
                    var themeColor = CurrentSettings?.ThemeColor.ToMediaColor() ?? Colors.Blue;
                    var darkerColor = Color.FromArgb(150, themeColor.R, themeColor.G, themeColor.B);

                    // 找到Thumb并设置颜色
                    scrollBar.ApplyTemplate();
                    var track = scrollBar.Template?.FindName("PART_Track", scrollBar) as Track;
                    if (track?.Thumb != null)
                    {
                        track.Thumb.Background = new SolidColorBrush(darkerColor);
                    }
                }
            }
            catch
            {
                // 静默处理异常，避免影响主程序运行
            }
        }

        public static void SaveAppSettings()
        {
            DataService.SaveSettings(CurrentSettings);
        }

        private void ShowSecondWindow()
        {
            if (_secondWindow != null)
            {
                // 直接使用已经创建的实例，不要重新创建
                _secondWindow.SetState(SecondWindow.WindowState.Start);
            }
        }

        private void ShowSettingsWindow()
        {
            if (_settingsWindow == null || !_settingsWindow.IsVisible)
            {
                _settingsWindow = new Settings();
                _settingsWindow.Show();
            }
            else
            {
                _settingsWindow.Activate();
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _splashScreen?.Close();
            _secondWindow?.Close();
            _settingsWindow?.Close();
            _numberSettingsWindow?.Close();
            base.OnExit(e);
        }
    }

    // 启动页窗口类
    public class SplashScreenWindow : Window
    {
        private TextBlock _logText;
        private Border _progressContainer;
        private Border _progressBackground;
        private Border _progressBar;
        private Image _logoImage;

        // 添加进度完成事件
        public event Action OnProgressCompleted;

        public SplashScreenWindow()
        {
            // 设置窗口属性 - 修复透明窗口问题
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.White; // 改为白色背景
            Width = 400;
            Height = 500;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            ShowInTaskbar = false;
            SizeToContent = SizeToContent.Manual;

            // 创建主网格
            var grid = new Grid();
            grid.Background = Brushes.White;

            // 创建圆角矩形边框
            var border = new Border();
            border.CornerRadius = new CornerRadius(40);
            border.Background = Brushes.White;
            border.BorderThickness = new Thickness(0);
            border.Margin = new Thickness(0);

            // 创建内部容器
            var stackPanel = new StackPanel();
            stackPanel.VerticalAlignment = VerticalAlignment.Center;
            stackPanel.HorizontalAlignment = HorizontalAlignment.Center;
            stackPanel.Margin = new Thickness(30);

            // 创建图片
            _logoImage = new Image();
            try
            {
                _logoImage.Source = new BitmapImage(new Uri("pack://application:,,,/start.png"));
            }
            catch
            {

            }
            _logoImage.Width = 300;
            _logoImage.Height = 314;
            _logoImage.Stretch = Stretch.Uniform;
            _logoImage.Margin = new Thickness(0, 0, 0, 20);

            // 创建进度条容器
            _progressContainer = new Border();
            _progressContainer.Height = 20;
            _progressContainer.Margin = new Thickness(0, 0, 0, 10);
            _progressContainer.HorizontalAlignment = HorizontalAlignment.Center;

            // 进度条背景（灰色长条）
            _progressBackground = new Border();
            _progressBackground.Background = Brushes.LightGray;
            _progressBackground.CornerRadius = new CornerRadius(10);
            _progressBackground.Height = 10;
            _progressBackground.Width = 0;
            _progressBackground.HorizontalAlignment = HorizontalAlignment.Center;
            _progressBackground.VerticalAlignment = VerticalAlignment.Center;

            // 进度条前景（浅蓝色胶囊）
            _progressBar = new Border();
            _progressBar.Background = new SolidColorBrush(Color.FromRgb(173, 216, 230));
            _progressBar.CornerRadius = new CornerRadius(5);
            _progressBar.Height = 10;
            _progressBar.Width = 0;
            _progressBar.HorizontalAlignment = HorizontalAlignment.Left;
            _progressBar.VerticalAlignment = VerticalAlignment.Center;

            _progressBackground.Child = _progressBar;
            _progressContainer.Child = _progressBackground;

            // 创建日志文本
            _logText = new TextBlock();
            _logText.Text = "正在启动...";
            _logText.Foreground = Brushes.Gray;
            _logText.FontSize = 12;
            _logText.HorizontalAlignment = HorizontalAlignment.Center;
            _logText.TextAlignment = TextAlignment.Center;
            _logText.Margin = new Thickness(0, 10, 0, 0);

            stackPanel.Children.Add(_logoImage);
            stackPanel.Children.Add(_progressContainer);
            stackPanel.Children.Add(_logText);

            border.Child = stackPanel;
            grid.Children.Add(border);
            Content = grid;

            // 窗口居中
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            // 延迟启动动画，确保窗口完全加载
            Loaded += (s, e) =>
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    StartProgressAnimation();
                }), DispatcherPriority.ApplicationIdle);
            };
        }

        private void StartProgressAnimation()
        {
            // 第一阶段：圆点扩张为灰色长条
            var expandAnimation = new DoubleAnimation(0, 250, TimeSpan.FromMilliseconds(400));
            expandAnimation.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };

            expandAnimation.Completed += (s, e) =>
            {
                // 第二阶段：浅蓝色进度条填充
                var progressAnimation = new DoubleAnimation(0, 250, TimeSpan.FromMilliseconds(1200)); // 延长进度条动画时间
                progressAnimation.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut };
                progressAnimation.Completed += (s2, e2) =>
                {
                    // 进度条完成后触发事件
                    OnProgressCompleted?.Invoke();
                };
                _progressBar.BeginAnimation(Border.WidthProperty, progressAnimation);
            };

            _progressBackground.BeginAnimation(Border.WidthProperty, expandAnimation);
        }

        public void UpdateLog(string message)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                _logText.Text = message;
            }));
        }

        public void StartExitAnimation(Action onCompleted)
        {
            // 创建变换组
            var transformGroup = new TransformGroup();
            transformGroup.Children.Add(new TranslateTransform());
            this.RenderTransform = transformGroup;
            this.RenderTransformOrigin = new Point(0.5, 0.5);

            // 第一阶段：向下减速运动
            var downAnimation = new DoubleAnimation(0, 50, TimeSpan.FromMilliseconds(300));
            downAnimation.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };

            downAnimation.Completed += (s, e) =>
            {
                // 第二阶段：向上加速飞出屏幕
                var upAnimation = new DoubleAnimation(50, -600, TimeSpan.FromMilliseconds(400));
                upAnimation.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn };
                upAnimation.Completed += (s2, e2) => onCompleted?.Invoke();

                var translateTransform = (TranslateTransform)transformGroup.Children[0];
                translateTransform.BeginAnimation(TranslateTransform.YProperty, upAnimation);
            };

            var translateTransform = (TranslateTransform)transformGroup.Children[0];
            translateTransform.BeginAnimation(TranslateTransform.YProperty, downAnimation);
        }
    }
}