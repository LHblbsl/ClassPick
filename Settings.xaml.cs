using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Diagnostics;

namespace testdemo
{
    

    public partial class Settings : Window
    {
        // Windows API声明
        [DllImport("user32.dll")]
        private static extern IntPtr GetDesktopWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindowDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool BitBlt(IntPtr hdcDest, int nXDest, int nYDest, int nWidth,
            int nHeight, IntPtr hdcSrc, int nXSrc, int nYSrc, int dwRop);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);
        private bool _isScrollingProgrammatically = false;
        // 修改为使用System.Windows.Media.Color
        public static System.Windows.Media.Color ThemeColor { get; private set; } = System.Windows.Media.Color.FromArgb(128, 0, 0, 255);

        // 标题相关变量
        private double _originalTitleHeight = 300;
        private double _minTitleHeight = 60;
        private double _scrollOffset = 0;
        private double _shrinkThreshold = 20;
        private double _totalShrinkDistance = 240;
        private double _originalContentMarginTop = 350;

        private double _secondWindowScale = 1.0;
        private bool _secondWindowDraggable = true;
        // 自动颜色匹配相关
        private DispatcherTimer _colorMatchTimer;
        private bool _isAutoColorEnabled = false;
        private const int MIN_INTERVAL = 1; // 最小间隔1秒

        private Dictionary<int, StudentInfo> _studentList = new Dictionary<int, StudentInfo>();
        private bool _hasData = false;

        private static Dictionary<int, StudentInfo> _sharedStudentList = new Dictionary<int, StudentInfo>();
        private AppSettings _appSettings;
        private double _mainWindowScale = 1.0;

  
        public Settings()
        {
            InitializeComponent();
            Loaded += Window_Loaded;
            // 预加载静态背景
            var staticBg = new BitmapImage(new Uri("背景.png", UriKind.RelativeOrAbsolute));
            staticBg.Freeze(); // 提高性能
            // 初始化颜色匹配定时器
            _colorMatchTimer = new DispatcherTimer();
            _colorMatchTimer.Tick += ColorMatchTimer_Tick;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                ApplySettingsToUI();
                CheckAutoStartStatus(); // 检查当前自启动状态
            }));
            // 加载设置
            LoadAppSettings();
        }
        private void ApplySettingsToUI()
        {
            // 主窗口缩放设置
            MainWindowScaleInput.Text = (_appSettings.MainWindowScale * 100).ToString("0");
            _mainWindowScale = _appSettings.MainWindowScale;

            // 立即应用设置
            ApplyMainWindowScale();

            // 主题颜色
            RedInput.Text = _appSettings.ThemeColor.R.ToString();
            GreenInput.Text = _appSettings.ThemeColor.G.ToString();
            BlueInput.Text = _appSettings.ThemeColor.B.ToString();

            // 自动颜色设置
            IntervalInput.Text = _appSettings.AutoColorInterval.ToString();
            _isAutoColorEnabled = _appSettings.AutoColorEnabled;
            AutoColorButton.Content = _isAutoColorEnabled ? "停止" : "启用";

            if (_isAutoColorEnabled)
            {
                StartAutoColorMatch();
            }

            // 学生名单
            _studentList = _appSettings.StudentList ?? new Dictionary<int, StudentInfo>();
            _hasData = _studentList.Count > 0;
            ViewListButton.IsEnabled = _hasData;

            // 自启动设置
            AutoStartToggle.IsChecked = _appSettings.AutoStartEnabled;

            // 应用主题颜色
            ApplyColorFromSettings();

            // 二号窗口缩放设置
            WindowScaleInput.Text = (_appSettings.SecondWindowScale * 100).ToString("0");
            _secondWindowScale = _appSettings.SecondWindowScale;

            // 二号窗口拖动设置
            WindowDragToggle.IsChecked = _appSettings.SecondWindowDraggable;
            _secondWindowDraggable = _appSettings.SecondWindowDraggable;

            // 立即应用设置
            ApplySecondWindowScale();
            ApplySecondWindowDragSetting();
        }
        private void LoadAppSettings()
        {
            _appSettings = DataService.LoadSettings();

            // 应用设置到UI
            Dispatcher.BeginInvoke(new Action(() =>
            {
                // 主题颜色
                RedInput.Text = _appSettings.ThemeColor.R.ToString();
                GreenInput.Text = _appSettings.ThemeColor.G.ToString();
                BlueInput.Text = _appSettings.ThemeColor.B.ToString();

                // 自动颜色设置
                IntervalInput.Text = _appSettings.AutoColorInterval.ToString();
                _isAutoColorEnabled = _appSettings.AutoColorEnabled;
                AutoColorButton.Content = _isAutoColorEnabled ? "停止" : "启用";

                if (_isAutoColorEnabled)
                {
                    StartAutoColorMatch();
                }

                // 学生名单 - 确保正确加载
                _studentList = _appSettings.StudentList ?? new Dictionary<int, StudentInfo>();
                _hasData = _studentList.Count > 0;
                ViewListButton.IsEnabled = _hasData;

                // 立即通知第二个窗口更新数据
                if (_hasData)
                {
                    foreach (Window window in Application.Current.Windows)
                    {
                        if (window is SecondWindow secondWindow)
                        {
                            secondWindow.LoadStudentData(_studentList);
                            break;
                        }
                    }
                }

                // 应用主题颜色
                ApplyColorFromSettings();
                // 二号窗口缩放设置
                WindowScaleInput.Text = (_appSettings.SecondWindowScale * 100).ToString("0");
                _secondWindowScale = _appSettings.SecondWindowScale;

                // 二号窗口拖动设置
                WindowDragToggle.IsChecked = _appSettings.SecondWindowDraggable;
                _secondWindowDraggable = _appSettings.SecondWindowDraggable;

                // 立即应用设置
                ApplySecondWindowScale();
                ApplySecondWindowDragSetting();

                Console.WriteLine($"加载设置完成 - 缩放: {_secondWindowScale}, 拖动: {_secondWindowDraggable}");
        
        // 主窗口缩放设置
        MainWindowScaleInput.Text = (_appSettings.MainWindowScale * 100).ToString("0");
                _mainWindowScale = _appSettings.MainWindowScale;

                // 立即应用设置
                ApplyMainWindowScale();

                Console.WriteLine($"加载设置完成 - 主窗口缩放: {_mainWindowScale}");
            }));
        }

        // 应用主题颜色
        private void ApplyColorFromSettings()
        {
            var color = _appSettings.ThemeColor.ToMediaColor();
            ThemeColor = System.Windows.Media.Color.FromArgb(128, color.R, color.G, color.B);
            ContentBorder.Background = new SolidColorBrush(ThemeColor);

            // 通知其他窗口更新颜色
            foreach (Window window in Application.Current.Windows)
            {
                if (window is MainWindow mainWindow)
                {
                    mainWindow.UpdateThemeColor(ThemeColor);
                }
                else if (window is SecondWindow secondWindow)
                {
                    secondWindow.UpdateThemeColor(ThemeColor);
                }
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // 初始化标题高度
            TitleImage.Height = _originalTitleHeight;
            // 初始化内容区域位置
            ContentBorder.Margin = new Thickness(50, _originalContentMarginTop, 50, 50);

            // 获取模板中的DragThumb并添加事件处理
            if (MainScrollViewer.Template.FindName("DragThumb", MainScrollViewer) is Thumb dragThumb)
            {
                dragThumb.DragDelta += DragThumb_DragDelta;
            }
            InitializeVideoBackground();
        }
        private void InitializeVideoBackground()
        {
            try
            {
                // 检查视频文件是否存在
                string videoPath = "Lucy.mp4";

                // 首先检查相对路径
                if (!File.Exists(videoPath))
                {
                    // 如果相对路径不存在，尝试应用程序目录
                    videoPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Lucy.mp4");

                    if (!File.Exists(videoPath))
                    {
                        throw new FileNotFoundException("视频文件未找到");
                    }
                }

                // 设置视频源
                VideoBackground.Source = new Uri(videoPath, UriKind.RelativeOrAbsolute);
                VideoBackground.LoadedBehavior = MediaState.Manual;
                VideoBackground.Play();

                Console.WriteLine("视频背景初始化成功");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"视频背景初始化失败: {ex.Message}");

                // 切换到静态背景
                VideoBackground.Visibility = Visibility.Collapsed;
                if (FindName("StaticBackground") is System.Windows.Controls.Image staticBackground)
                {
                    staticBackground.Visibility = Visibility.Visible;
                }
            }
        }

        private void VideoBackground_MediaEnded(object sender, RoutedEventArgs e)
        {
            try
            {
                // 视频播放结束时重新开始播放，实现循环播放
                VideoBackground.Position = TimeSpan.Zero;
                VideoBackground.Play();

                Console.WriteLine("视频循环播放");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"视频循环播放失败: {ex.Message}");

                // 如果视频播放失败，切换到静态背景
                VideoBackground.Visibility = Visibility.Collapsed;
                if (FindName("StaticBackground") is System.Windows.Controls.Image staticBackground)
                {
                    staticBackground.Visibility = Visibility.Visible;
                }
            }
        }

        private void VideoBackground_MediaFailed(object sender, ExceptionRoutedEventArgs e)
        {
            Console.WriteLine($"视频加载失败: {e.ErrorException?.Message}");

            // 视频播放失败时切换到静态背景
            Dispatcher.Invoke(() =>
            {
                VideoBackground.Visibility = Visibility.Collapsed;

                if (FindName("StaticBackground") is System.Windows.Controls.Image staticBackground)
                {
                    staticBackground.Visibility = Visibility.Visible;
                }
            });
        }
        private void ApplyColorButton_Click(object sender, RoutedEventArgs e)
        {
            if (byte.TryParse(RedInput.Text, out byte r) &&
                byte.TryParse(GreenInput.Text, out byte g) &&
                byte.TryParse(BlueInput.Text, out byte b))
            {
                _appSettings.ThemeColor = new ColorData(r, g, b);
                ThemeColor = System.Windows.Media.Color.FromArgb(128, r, g, b);
                ContentBorder.Background = new SolidColorBrush(ThemeColor);

                // 保存设置
                SaveAppSettings();

                // 更新其他窗口
                foreach (Window window in Application.Current.Windows)
                {
                    if (window is MainWindow mainWindow)
                    {
                        mainWindow.UpdateThemeColor(ThemeColor);
                    }
                    else if (window is SecondWindow secondWindow)
                    {
                        secondWindow.UpdateThemeColor(ThemeColor);
                    }
                }
            }
        }

        private void AutoColorButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isAutoColorEnabled)
            {
                StopAutoColorMatch();
                AutoColorButton.Content = "启用";
                _appSettings.AutoColorEnabled = false;
            }
            else
            {
                if (StartAutoColorMatch())
                {
                    AutoColorButton.Content = "停止";
                    _appSettings.AutoColorEnabled = true;
                }
            }
            SaveAppSettings();
        }

        private bool StartAutoColorMatch()
        {
            if (!int.TryParse(IntervalInput.Text, out int interval) || interval < MIN_INTERVAL)
            {
                MessageBox.Show($"请输入有效的间隔时间(≥{MIN_INTERVAL}秒)");
                return false;
            }

            _colorMatchTimer.Interval = TimeSpan.FromSeconds(interval);
            _colorMatchTimer.Start();
            _isAutoColorEnabled = true;

            // 保存设置
            _appSettings.AutoColorInterval = interval;
            SaveAppSettings();

            // 立即执行一次颜色匹配
            Dispatcher.BeginInvoke(new Action(() => ColorMatchTimer_Tick(null, null)));

            return true;
        }

        private void StopAutoColorMatch()
        {
            _colorMatchTimer.Stop();
            _isAutoColorEnabled = false;
        }

        private void ColorMatchTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                var screenColor = GetDominantScreenColor();
                var themeColor = CalculateThemeColor(screenColor);

                Dispatcher.Invoke(() =>
                {
                    RedInput.Text = themeColor.R.ToString();
                    GreenInput.Text = themeColor.G.ToString();
                    BlueInput.Text = themeColor.B.ToString();
                    ApplyColorButton_Click(null, null);
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"颜色匹配出错: {ex.Message}");
            }
        }

        private System.Drawing.Color GetDominantScreenColor()
        {
            // 使用Windows API获取屏幕截图
            IntPtr hdcSrc = GetWindowDC(GetDesktopWindow());
            IntPtr hdcDest = CreateCompatibleDC(hdcSrc);

            int width = (int)SystemParameters.PrimaryScreenWidth;
            int height = (int)SystemParameters.PrimaryScreenHeight;

            IntPtr hBitmap = CreateCompatibleBitmap(hdcSrc, width, height);
            IntPtr hOld = SelectObject(hdcDest, hBitmap);

            BitBlt(hdcDest, 0, 0, width, height, hdcSrc, 0, 0, 0x00CC0020); // SRCCOPY

            SelectObject(hdcDest, hOld);
            DeleteDC(hdcDest);
            ReleaseDC(GetDesktopWindow(), hdcSrc);

            // 将位图转换为System.Drawing.Bitmap
            using (var bitmap = System.Drawing.Image.FromHbitmap(hBitmap))
            {
                DeleteObject(hBitmap);

                // 取中心区域(50%)计算平均色
                int sampleWidth = width / 2;
                int sampleHeight = height / 2;
                int sampleX = width / 4;
                int sampleY = height / 4;

                return GetAverageColor(bitmap, new System.Drawing.Rectangle(
                    sampleX, sampleY, sampleWidth, sampleHeight));
            }
        }

        private unsafe System.Drawing.Color GetAverageColor(System.Drawing.Bitmap bmp, System.Drawing.Rectangle area)
        {
            long r = 0, g = 0, b = 0;
            int pixelCount = area.Width * area.Height;

            var data = bmp.LockBits(
                area,
                System.Drawing.Imaging.ImageLockMode.ReadOnly,
                System.Drawing.Imaging.PixelFormat.Format32bppArgb
            );

            byte* ptr = (byte*)data.Scan0;

            for (int i = 0; i < data.Height; i++)
            {
                for (int j = 0; j < data.Width; j++)
                {
                    b += ptr[0];
                    g += ptr[1];
                    r += ptr[2];
                    ptr += 4;
                }
                ptr += data.Stride - (data.Width * 4);
            }

            bmp.UnlockBits(data);

            return System.Drawing.Color.FromArgb(
                (int)(r / pixelCount),
                (int)(g / pixelCount),
                (int)(b / pixelCount));
        }

        private System.Drawing.Color CalculateThemeColor(System.Drawing.Color screenColor)
        {
            // 转换为HSL
            RGBToHSL(screenColor.R, screenColor.G, screenColor.B,
                out double h, out double s, out double l);

            // 规则1: 增加饱和度30%（但不超过100%）
            double newS = Math.Min(1.0, s * 1.3);

            // 规则2: 明度差≥40%（比背景更亮或更暗）
            double newL = l > 0.5 ?
                Math.Max(0, l - 0.4) :  // 比背景暗40%
                Math.Min(1.0, l + 0.4); // 比背景亮40%

            // 转换回RGB
            HSLToRGB(h, newS, newL, out int r, out int g, out int b);

            return System.Drawing.Color.FromArgb(r, g, b);
        }

        // HSL转换方法
        private static void RGBToHSL(int r, int g, int b, out double h, out double s, out double l)
        {
            double dr = r / 255.0;
            double dg = g / 255.0;
            double db = b / 255.0;

            double max = Math.Max(dr, Math.Max(dg, db));
            double min = Math.Min(dr, Math.Min(dg, db));

            l = (max + min) / 2.0;

            if (Math.Abs(max - min) < 0.0001)
            {
                h = s = 0;
            }
            else
            {
                s = l > 0.5 ? (max - min) / (2.0 - max - min) : (max - min) / (max + min);

                double delta = max - min;
                if (dr == max) h = (dg - db) / delta;
                else if (dg == max) h = 2.0 + (db - dr) / delta;
                else h = 4.0 + (dr - dg) / delta;

                h *= 60;
                if (h < 0) h += 360;
            }
        }

        private static void HSLToRGB(double h, double s, double l, out int r, out int g, out int b)
        {
            double dr, dg, db;

            if (s == 0)
            {
                dr = dg = db = l;
            }
            else
            {
                double q = l < 0.5 ? l * (1 + s) : l + s - l * s;
                double p = 2 * l - q;

                dr = HueToRGB(p, q, h + 120);
                dg = HueToRGB(p, q, h);
                db = HueToRGB(p, q, h - 120);
            }

            r = (int)(dr * 255);
            g = (int)(dg * 255);
            b = (int)(db * 255);
        }

        private static double HueToRGB(double p, double q, double t)
        {
            if (t < 0) t += 360;
            if (t > 360) t -= 360;

            if (t < 60) return p + (q - p) * t / 60;
            if (t < 180) return q;
            if (t < 240) return p + (q - p) * (240 - t) / 60;
            return p;
        }

      

        protected override void OnClosed(EventArgs e)
        {
            StopAutoColorMatch();
            base.OnClosed(e);
            SaveAppSettings(); // 确保最后的状态被保存
            StopAutoColorMatch();
            base.OnClosed(e);
        }

        private void DragThumb_DragDelta(object sender, DragDeltaEventArgs e)
        {
            // 根据拖动距离调整滚动位置
            MainScrollViewer.ScrollToVerticalOffset(MainScrollViewer.VerticalOffset - e.VerticalChange);
        }
        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "文本文件|*.txt",
                Title = "选择学生名单文件"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                FilePathTextBox.Text = openFileDialog.FileName;
            }
        }

        // 导入按钮点击事件
        private void ImportButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(FilePathTextBox.Text))
            {
                MessageBox.Show("请先选择文件");
                return;
            }

            try
            {
                ImportStudentList(FilePathTextBox.Text);
                MessageBox.Show($"成功导入 {_studentList.Count} 名学生");
                ViewListButton.IsEnabled = true;
                _hasData = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导入失败: {ex.Message}");
            }
        }

        // 导入学生名单方法
        // 导入学生名单方法
        // 导入学生名单方法（修改后的版本）
        // Settings.xaml.cs 中的 ImportStudentList 方法修改
        private async void ImportStudentList(string filePath)
        {
            try
            {
                var tempStudentList = new Dictionary<int, StudentInfo>();
                int successCount = 0;
                int errorCount = 0;
                StringBuilder errorMessages = new StringBuilder();

                var lines = File.ReadAllLines(filePath);

                for (int i = 0; i < lines.Length; i++)
                {
                    var line = lines[i].Trim();
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    try
                    {
                        var parts = line.Split('_');
                        if (parts.Length < 3)
                            throw new FormatException("格式错误：应为 学号_姓名_QQ号");

                        if (!int.TryParse(parts[0].Trim(), out int studentId) || studentId < 1 || studentId > 99)
                            throw new FormatException($"学号格式错误: {parts[0]}");

                        if (tempStudentList.ContainsKey(studentId))
                            throw new Exception($"重复的学号: {studentId}");

                        string name = parts[1].Trim();
                        string qqNumber = parts[2].Trim();

                        tempStudentList[studentId] = new StudentInfo(name, qqNumber);
                        successCount++;
                    }
                    catch (Exception ex)
                    {
                        errorCount++;
                        errorMessages.AppendLine($"第 {i + 1} 行错误: {ex.Message}");
                    }
                }

                // 成功导入后更新设置
                _studentList = tempStudentList;
                _appSettings.StudentList = _studentList;

                // 立即保存设置
                SaveAppSettings();

                // 显示结果
                string resultMessage = $"成功导入 {successCount} 名学生";
                if (errorCount > 0)
                {
                    resultMessage += $"，失败 {errorCount} 名\n{errorMessages}";
                }

                MessageBox.Show(resultMessage);
                ViewListButton.IsEnabled = successCount > 0;
                _hasData = successCount > 0;

                // 通知其他窗口更新
                UpdateOtherWindows();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导入失败: {ex.Message}");
            }
        }

        private void UpdateOtherWindows()
        {
            foreach (Window window in Application.Current.Windows)
            {
                if (window is SecondWindow secondWindow)
                {
                    secondWindow.LoadStudentData(_studentList);
                }
            }
        }
        // 获取QQ头像（异步方法）
        private async Task<System.Windows.Media.ImageSource> GetQQAvatarAsync(string qqNumber)
        {
            try
            {
                // 使用QQ头像API
                string apiUrl = $"https://q1.qlogo.cn/g?b=qq&nk={qqNumber}&s=100";

                using (var httpClient = new HttpClient())
                {
                    var response = await httpClient.GetAsync(apiUrl);
                    if (response.IsSuccessStatusCode)
                    {
                        var stream = await response.Content.ReadAsStreamAsync();
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.StreamSource = stream;
                        bitmap.EndInit();
                        return bitmap;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取QQ头像失败: {ex.Message}");
            }

            // 如果获取失败，返回默认头像
            return CreateDefaultAvatar();
        }

        // 创建默认头像
        private System.Windows.Media.ImageSource CreateDefaultAvatar()
        {
            // 创建一个简单的默认头像
            var drawingVisual = new DrawingVisual();
            using (var drawingContext = drawingVisual.RenderOpen())
            {
                // 绘制一个简单的圆形头像
                drawingContext.DrawEllipse(
                    System.Windows.Media.Brushes.LightGray,
                    new System.Windows.Media.Pen(System.Windows.Media.Brushes.DarkGray, 1),
                    new System.Windows.Point(20, 20),
                    20, 20);

                // 添加一个人形图标
                var geometry = new GeometryGroup();
                geometry.Children.Add(new EllipseGeometry(new System.Windows.Point(20, 15), 5, 5)); // 头
                geometry.Children.Add(new RectangleGeometry(new System.Windows.Rect(17, 20, 6, 10))); // 身体

                drawingContext.DrawGeometry(
                    System.Windows.Media.Brushes.DarkGray,
                    new System.Windows.Media.Pen(System.Windows.Media.Brushes.DarkGray, 1),
                    geometry);
            }

            var bitmap = new RenderTargetBitmap(40, 40, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(drawingVisual);
            return bitmap;
        }
        // 查看名单按钮点击事件
        private void ViewListButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_hasData || _studentList.Count == 0)
            {
                MessageBox.Show("没有可查看的学生名单");
                return;
            }

            // 创建并显示名单窗口
            var studentListWindow = new StudentListWindow(_studentList);
            studentListWindow.Owner = this;
            studentListWindow.ShowDialog();
        }
      

        // 在Settings.xaml.cs中添加
        public void LoadStudentDataFromSettings()
        {
            _studentList = _appSettings.StudentList ?? new Dictionary<int, StudentInfo>();
            _hasData = _studentList.Count > 0;
            ViewListButton.IsEnabled = _hasData;

            if (_hasData)
            {
                foreach (Window window in Application.Current.Windows)
                {
                    if (window is SecondWindow secondWindow)
                    {
                        secondWindow.LoadStudentData(_studentList);
                        break;
                    }
                }
            }
        }
        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "JSON 文件|*.json",
                    Title = "导出配置",
                    FileName = $"settings_{DateTime.Now:yyyyMMdd_HHmmss}.json"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    // 确保当前设置是最新的
                    UpdateAppSettingsFromUI();

                    // 序列化为JSON
                    var options = new JsonSerializerOptions
                    {
                        WriteIndented = true,
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    };

                    string json = JsonSerializer.Serialize(_appSettings, options);
                    File.WriteAllText(saveFileDialog.FileName, json);

                    MessageBox.Show("配置导出成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导出配置失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ImportConfigButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                OpenFileDialog openFileDialog = new OpenFileDialog
                {
                    Filter = "JSON 文件|*.json",
                    Title = "导入配置"
                };

                if (openFileDialog.ShowDialog() == true)
                {
                    string json = File.ReadAllText(openFileDialog.FileName);

                    // 反序列化JSON
                    var options = new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    };

                    var importedSettings = JsonSerializer.Deserialize<AppSettings>(json, options);

                    if (importedSettings != null)
                    {
                        // 确认是否要覆盖当前设置
                        var result = MessageBox.Show("是否要导入配置？这将覆盖当前的所有设置。",
                            "确认导入", MessageBoxButton.YesNo, MessageBoxImage.Question);

                        if (result == MessageBoxResult.Yes)
                        {
                            _appSettings = importedSettings;
                            ApplySettingsToUI();
                            SaveAppSettings();

                            MessageBox.Show("配置导入成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                    else
                    {
                        MessageBox.Show("配置文件格式不正确", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导入配置失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 添加一个方法来从UI更新设置
        private void UpdateAppSettingsFromUI()
        {
            // 更新主题颜色
            if (byte.TryParse(RedInput.Text, out byte r) &&
                byte.TryParse(GreenInput.Text, out byte g) &&
                byte.TryParse(BlueInput.Text, out byte b))
            {
                _appSettings.ThemeColor = new ColorData(r, g, b);
            }

            // 更新自动颜色设置
            if (int.TryParse(IntervalInput.Text, out int interval))
            {
                _appSettings.AutoColorInterval = interval;
            }

            _appSettings.AutoColorEnabled = _isAutoColorEnabled;

            // 学生名单已经实时更新，不需要额外处理
        }

        // 手动更改配置按钮点击事件
        private void ManualConfigButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 打开配置文件所在的文件夹
                string settingsPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "testdemo");

                if (!Directory.Exists(settingsPath))
                {
                    Directory.CreateDirectory(settingsPath);
                }

                Process.Start(new ProcessStartInfo(settingsPath) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"无法打开配置文件夹: {ex.Message}");
            }
        }

        // 重启应用按钮点击事件
        private void RestartButton_Click(object sender, RoutedEventArgs e)
        {
            // 保存当前设置
            SaveAppSettings();

            // 启动新实例
            System.Diagnostics.Process.Start(Application.ResourceAssembly.Location);

            // 关闭当前实例
            Application.Current.Shutdown();
        }

        // 退出程序按钮点击事件
        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            // 保存设置后退出
            SaveAppSettings();
            Application.Current.Shutdown();
        }
        private void CheckAutoStartStatus()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key != null)
                    {
                        string appName = "testdemo";
                        object value = key.GetValue(appName);
                        bool isCurrentlyEnabled = value != null && value.ToString() == Process.GetCurrentProcess().MainModule.FileName;

                        // 更新UI状态
                        AutoStartToggle.IsChecked = isCurrentlyEnabled;

                        // 如果设置文件中的值与注册表不一致，更新设置文件
                        if (_appSettings.AutoStartEnabled != isCurrentlyEnabled)
                        {
                            _appSettings.AutoStartEnabled = isCurrentlyEnabled;
                            SaveAppSettings();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"检查自启动状态失败: {ex.Message}");
            }
        }

        // 添加自启动切换事件处理方法
        private void AutoStartToggle_Checked(object sender, RoutedEventArgs e)
        {
            SetAutoStart(true);
            _appSettings.AutoStartEnabled = true;
            SaveAppSettings();
        }

        private void AutoStartToggle_Unchecked(object sender, RoutedEventArgs e)
        {
            SetAutoStart(false);
            _appSettings.AutoStartEnabled = false;
            SaveAppSettings();
        }

        // 设置自启动的方法
        private void SetAutoStart(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key != null)
                    {
                        string appName = "testdemo";

                        if (enable)
                        {
                            // 获取当前程序的完整路径
                            string appPath = Process.GetCurrentProcess().MainModule.FileName;
                            key.SetValue(appName, appPath);
                        }
                        else
                        {
                            // 移除自启动项
                            key.DeleteValue(appName, false);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"设置自启动失败: {ex.Message}");

                // 恢复UI状态
                AutoStartToggle.IsChecked = !enable;
                _appSettings.AutoStartEnabled = !enable;
            }
        }
      
        // 添加字段来跟踪当前选中的导航项
        private Button _currentNavButton;

        private async void NavButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null) return;

            // 更新当前选中的按钮
            _currentNavButton = button;

            // 移动指示器到选中按钮的位置
            MoveIndicatorToButton(button);

            // 根据按钮名称滚动到对应板块
            FrameworkElement targetSection = null;
            switch (button.Name)
            {
                case "NavPersonalize": targetSection = PersonalizeSection; break;
                case "NavFunctions": targetSection = FunctionsSection; break;
                case "NavAbout": targetSection = AboutSection; break;
            }

            if (targetSection != null)
            {
                try
                {
                    // 设置标志，避免滚动事件触发导航更新
                    _isScrollingProgrammatically = true;

                    // 计算滚动位置
                    var transform = targetSection.TransformToVisual(MainScrollViewer);
                    var position = transform.Transform(new System.Windows.Point(0, 0));

                    // 直接滚动到目标位置
                    MainScrollViewer.ScrollToVerticalOffset(position.Y);

                    // 短暂延迟后重置标志
                    await Task.Delay(100);
                    _isScrollingProgrammatically = false;
                }
                catch (Exception ex)
                {
                    _isScrollingProgrammatically = false;
                    Console.WriteLine($"导航错误: {ex.Message}");
                }
            }
        }

        // 移动指示器到指定按钮
        private void MoveIndicatorToButton(Button button)
        {
            try
            {
                // 计算按钮在导航栏容器中的相对位置
                var buttonPosition = button.TranslatePoint(new System.Windows.Point(0, 0), NavBarContainer);

                // 设置指示器位置（居中于按钮）
                double indicatorX = buttonPosition.X + (button.ActualWidth - NavIndicator.ActualWidth) / 2;
                IndicatorTransform.X = indicatorX;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"移动指示器错误: {ex.Message}");
            }
        }

        // 平滑滚动方法
        private async Task SmoothScrollTo(double targetOffset)
        {
            double currentOffset = MainScrollViewer.VerticalOffset;
            double distance = targetOffset - currentOffset;
            double duration = 500; // 500毫秒
            double steps = 20;
            double stepTime = duration / steps;
            double stepDistance = distance / steps;

            for (int i = 0; i < steps; i++)
            {
                currentOffset += stepDistance;
                MainScrollViewer.ScrollToVerticalOffset(currentOffset);
                await Task.Delay((int)stepTime);
            }

            // 确保最终位置准确
            MainScrollViewer.ScrollToVerticalOffset(targetOffset);
        }

        // 在滚动事件中更新指示器位置
        private void MainScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (TitleImage == null || ContentBorder == null) return;

            _scrollOffset = e.VerticalOffset;

            // 计算标题新高度和内容区域新位置
            double newTitleHeight;
            double newContentMarginTop;

            if (_scrollOffset <= _shrinkThreshold)
            {
                // 未达到滚动阈值，保持原始状态
                newTitleHeight = _originalTitleHeight;
                newContentMarginTop = _originalContentMarginTop;
            }
            else if (_scrollOffset >= _shrinkThreshold + _totalShrinkDistance)
            {
                // 滚动超过总距离，保持最小状态
                newTitleHeight = _minTitleHeight;
                newContentMarginTop = 110; // 最小上边距
            }
            else
            {
                // 中间过渡状态
                double progress = (_scrollOffset - _shrinkThreshold) / _totalShrinkDistance;
                newTitleHeight = _originalTitleHeight - progress * (_originalTitleHeight - _minTitleHeight);
                newContentMarginTop = _originalContentMarginTop - progress * (_originalContentMarginTop - 110);
            }

            // 应用新高度和位置
            TitleImage.Height = newTitleHeight;
            ContentBorder.Margin = new Thickness(50, newContentMarginTop, 50, 50);

            // 如果不是程序触发的滚动，则更新导航指示器
            if (!_isScrollingProgrammatically)
            {
                UpdateNavIndicatorFromScroll();
            }
        }

        // 修改 UpdateNavIndicatorFromScroll 方法
        private void UpdateNavIndicatorFromScroll()
        {
            try
            {
                // 获取各板块的位置
                double personalOffset = GetSectionOffset(PersonalizeSection);
                double functionsOffset = GetSectionOffset(FunctionsSection);
                double aboutOffset = GetSectionOffset(AboutSection);

                // 获取视口高度
                double viewportHeight = MainScrollViewer.ViewportHeight;
                double scrollPosition = _scrollOffset + viewportHeight / 2; // 屏幕中间位置

                // 判断当前显示的板块
                Button targetButton = null;

                if (scrollPosition >= aboutOffset)
                {
                    targetButton = NavAbout;
                }
                else if (scrollPosition >= functionsOffset)
                {
                    targetButton = NavFunctions;
                }
                else if (scrollPosition >= personalOffset)
                {
                    targetButton = NavPersonalize;
                }

                if (targetButton != null && targetButton != _currentNavButton)
                {
                    _currentNavButton = targetButton;
                    MoveIndicatorToButton(targetButton);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"更新导航指示器错误: {ex.Message}");
            }
        }

        // 获取板块的垂直偏移量
        private double GetSectionOffset(FrameworkElement section)
        {
            var transform = section.TransformToVisual(MainScrollViewer);
            return transform.Transform(new System.Windows.Point(0, 0)).Y;
        }
        // 添加头像编辑按钮点击事件
        private void EditAvatarButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_hasData || _studentList.Count == 0)
            {
                MessageBox.Show("请先导入学生名单");
                return;
            }

            var editorWindow = new AvatarEditorWindow(_studentList);
            editorWindow.Owner = this;

            if (editorWindow.ShowDialog() == true)
            {
                // 保存设置
                SaveAppSettings();

                // 通知其他窗口更新
                UpdateOtherWindows();

                MessageBox.Show("头像设置已应用");
            }
        }

        // 更新头像设置的方法
        public void UpdateAvatarSettings(Dictionary<int, StudentInfo> updatedList)
        {
            try
            {
                _studentList = updatedList;
                _appSettings.StudentList = _studentList;

                // 立即保存设置
                SaveAppSettings();

                Console.WriteLine($"头像设置已保存 - 学生数量: {_studentList.Count}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存头像设置失败: {ex.Message}");
            }
        }

        // 修改 StudentInfo 类以支持头像可见性
        // Settings.xaml.cs 中的 SaveAppSettings 方法修改
        public void SaveAppSettings()
        {
            try
            {
                // 确保所有设置都正确更新
                if (int.TryParse(IntervalInput.Text, out int interval))
                {
                    _appSettings.AutoColorInterval = interval;
                }

                // 更新主题颜色
                if (byte.TryParse(RedInput.Text, out byte r) &&
                    byte.TryParse(GreenInput.Text, out byte g) &&
                    byte.TryParse(BlueInput.Text, out byte b))
                {
                    _appSettings.ThemeColor = new ColorData(r, g, b);
                }

                // 确保学生名单不为null
                if (_appSettings.StudentList == null)
                {
                    _appSettings.StudentList = new Dictionary<int, StudentInfo>();
                }

                // 保存设置到文件
                DataService.SaveSettings(_appSettings);

                Console.WriteLine($"设置已保存 - 学生数量: {_appSettings.StudentList.Count}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存设置失败: {ex.Message}");
            }
        }
        // 添加按钮点击事件处理
        private void EditNoUpButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_hasData || _studentList.Count == 0)
            {
                MessageBox.Show("请先导入学生名单");
                return;
            }

            var excludeWindow = new ExcludeFromUpWindow(_studentList, _appSettings.ExcludedFromUpPool);
            excludeWindow.Owner = this;

            if (excludeWindow.ShowDialog() == true)
            {
                // 更新排除列表
                _appSettings.ExcludedFromUpPool = excludeWindow.GetExcludedStudents();

                // 保存设置
                SaveAppSettings();

                // 通知其他窗口更新
                UpdateOtherWindows();

                MessageBox.Show($"已排除 {_appSettings.ExcludedFromUpPool.Count} 名学生参与UP抽选");
            }
        }
        // 在 Settings.xaml.cs 中添加重设保底按钮点击事件
        private void ResetUpPoolButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 确认操作
                var result = MessageBox.Show("确定要重设当前UP池吗？这将随机选择4名新学生作为UP。",
                    "确认重设", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    ResetCurrentUpPool();
                    MessageBox.Show("UP池已重设完成！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"重设UP池失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 重设当前UP池的方法
        private void ResetCurrentUpPool()
        {
            try
            {
                // 获取所有学生ID
                var allStudentIds = _studentList.Keys.ToList();

                if (allStudentIds.Count == 0)
                {
                    MessageBox.Show("没有可用的学生数据，请先导入学生名单。");
                    return;
                }

                if (allStudentIds.Count < 4)
                {
                    MessageBox.Show("学生数量不足4人，无法设置UP池。");
                    return;
                }

                // 随机选择4个不重复的学生
                var random = new Random();
                var newUpPool = new List<int>();
                var availableIds = new List<int>(allStudentIds);

                while (newUpPool.Count < 4 && availableIds.Count > 0)
                {
                    int randomIndex = random.Next(availableIds.Count);
                    int selectedId = availableIds[randomIndex];

                    newUpPool.Add(selectedId);
                    availableIds.RemoveAt(randomIndex);

                    Console.WriteLine($"选中UP学生: {_studentList[selectedId].Name}({selectedId})");
                }

                // 保存到当前UP池文件
                SaveUpPoolToFile(newUpPool, GetCurrentUpPoolFilePath());

                // 通知SecondWindow更新
                UpdateSecondWindowUpPool(newUpPool);

                Console.WriteLine($"UP池重设完成: {string.Join(", ", newUpPool.Select(id => $"{_studentList[id].Name}({id})"))}");
            }
            catch (Exception ex)
            {
                throw new Exception($"重设UP池时发生错误: {ex.Message}", ex);
            }
        }

        // 保存UP池到文件
        private void SaveUpPoolToFile(List<int> upPool, string filePath)
        {
            try
            {
                string directory = Path.GetDirectoryName(filePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(upPool, options);
                File.WriteAllText(filePath, json);

                Console.WriteLine($"UP池已保存到: {filePath}");
            }
            catch (Exception ex)
            {
                throw new Exception($"保存UP池文件失败: {ex.Message}", ex);
            }
        }

        // 获取当前UP池文件路径
        private string GetCurrentUpPoolFilePath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "testdemo", "current_up_pool.json");
        }

        // 通知SecondWindow更新UP池
        private void UpdateSecondWindowUpPool(List<int> newUpPool)
        {
            foreach (Window window in Application.Current.Windows)
            {
                if (window is SecondWindow secondWindow)
                {
                    // 使用反射调用SecondWindow的内部方法来更新UP池
                    var method = typeof(SecondWindow).GetMethod("UpdateCurrentUpPool",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    if (method != null)
                    {
                        method.Invoke(secondWindow, new object[] { newUpPool });
                    }
                    else
                    {
                        // 如果反射失败，尝试其他方式通知
                        secondWindow.LoadStudentData(_studentList); // 重新加载数据可能触发UP池更新
                    }
                    break;
                }
            }
        }
        // 添加重置位置按钮点击事件
        private void ResetPositionButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                foreach (Window window in Application.Current.Windows)
                {
                    if (window is SecondWindow secondWindow)
                    {
                        secondWindow.ResetToDefaultPosition();
                        MessageBox.Show("二号窗口位置已重置");
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"重置位置失败: {ex.Message}");
            }
        }
        // 添加应用缩放按钮点击事件
        private void ApplyScaleButton_Click(object sender, RoutedEventArgs e)
        {
            if (double.TryParse(WindowScaleInput.Text, out double scalePercent) &&
                scalePercent >= 50 && scalePercent <= 200)
            {
                _secondWindowScale = scalePercent / 100.0;
                _appSettings.SecondWindowScale = _secondWindowScale;

                // 立即应用缩放到二号窗口
                ApplySecondWindowScale();

                SaveAppSettings();
                MessageBox.Show($"二号窗口缩放已设置为 {scalePercent}%");
            }
            else
            {
                MessageBox.Show("请输入有效的缩放比例 (50-200)");
            }
        }

        // 添加窗口拖动切换事件
        private void WindowDragToggle_Checked(object sender, RoutedEventArgs e)
        {
            _secondWindowDraggable = true;
            _appSettings.SecondWindowDraggable = true;
            ApplySecondWindowDragSetting();
            SaveAppSettings();
        }

        private void WindowDragToggle_Unchecked(object sender, RoutedEventArgs e)
        {
            _secondWindowDraggable = false;
            _appSettings.SecondWindowDraggable = false;
            ApplySecondWindowDragSetting();
            SaveAppSettings();
        }

        // 应用二号窗口缩放
        // 应用二号窗口缩放
        private void ApplySecondWindowScale()
        {
            bool found = false;
            foreach (Window window in Application.Current.Windows)
            {
                if (window is SecondWindow secondWindow)
                {
                    // 立即应用缩放
                    secondWindow.ApplyScale(_secondWindowScale);
                    found = true;
                    Console.WriteLine($"二号窗口缩放已立即应用: {_secondWindowScale}");
                    break;
                }
            }

            if (!found)
            {
                Console.WriteLine("SecondWindow未找到，缩放设置已保存将在下次创建时应用");
            }
        }

        // 应用二号窗口拖动设置
        // 修改 ApplySecondWindowDragSetting 方法
        // 应用二号窗口拖动设置
        // 应用二号窗口拖动设置
        private void ApplySecondWindowDragSetting()
        {
            bool found = false;
            foreach (Window window in Application.Current.Windows)
            {
                if (window is SecondWindow secondWindow)
                {
                    // 立即应用拖动设置 - 使用新的 SetDraggable 方法
                    secondWindow.SetDraggable(_secondWindowDraggable);
                    found = true;
                    break;
                }
            }

            // 如果没有找到SecondWindow实例，保存设置以便下次创建时使用
            if (!found)
            {
                Console.WriteLine("SecondWindow未找到，设置已保存将在下次创建时应用");
            }
            else
            {
                Console.WriteLine($"二号窗口拖动设置已立即应用: {_secondWindowDraggable}");
            }
        }
        // 添加主窗口缩放应用方法
        private void ApplyMainWindowScale()
        {
            foreach (Window window in Application.Current.Windows)
            {
                if (window is MainWindow mainWindow)
                {
                    // 应用缩放到主窗口
                    ApplyScaleToMainWindow(mainWindow, _mainWindowScale);
                    Console.WriteLine($"主窗口缩放已立即应用: {_mainWindowScale}");
                    break;
                }
            }
        }

        // 添加主窗口缩放的具体实现
        private void ApplyScaleToMainWindow(MainWindow mainWindow, double scale)
        {
            // 获取主窗口的变换组或创建新的
            var transformGroup = mainWindow.RenderTransform as TransformGroup;
            if (transformGroup == null)
            {
                transformGroup = new TransformGroup();
                mainWindow.RenderTransform = transformGroup;
                mainWindow.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
            }

            // 移除现有的缩放变换
            var scaleTransform = transformGroup.Children.OfType<ScaleTransform>().FirstOrDefault();
            if (scaleTransform != null)
            {
                transformGroup.Children.Remove(scaleTransform);
            }

            // 添加新的缩放变换
            scaleTransform = new ScaleTransform(scale, scale);
            transformGroup.Children.Add(scaleTransform);
        }

        // 添加主窗口缩放按钮点击事件
        private void ApplyMainWindowScaleButton_Click(object sender, RoutedEventArgs e)
        {
            if (double.TryParse(MainWindowScaleInput.Text, out double scalePercent) &&
                scalePercent >= 50 && scalePercent <= 200)
            {
                _mainWindowScale = scalePercent / 100.0;
                _appSettings.MainWindowScale = _mainWindowScale;

                // 立即应用缩放到主窗口
                ApplyMainWindowScale();

                SaveAppSettings();
                MessageBox.Show($"主窗口缩放已设置为 {scalePercent}%");
            }
            else
            {
                MessageBox.Show("请输入有效的缩放比例 (50-200)");
            }
        }
       
    }
}