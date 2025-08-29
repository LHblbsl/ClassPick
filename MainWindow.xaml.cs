using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Collections.Generic;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Windows.Controls;
using System.Windows.Media;


namespace testdemo
{
    public class CenterConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double containerWidth)
            {
                return (containerWidth - containerWidth * 0.6) / 2;
            }
            return 0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public partial class MainWindow : Window
    {
        // 在类顶部添加DPI相关的字段
        private Matrix _dpiTransform;
        private double _dpiScaleFactor = 1.0;
        // 在MainWindow类中添加属性
        public bool IsSecondWindowAnimating { get; set; } = false;
        // 在MainWindow类中添加私有字段
        private SecondWindow _secondWindow;
        // 窗口属性
        private int _windowHeight = 90;
        private int _rectangleLength = 120;
        private int _expandedLength = 210;
        private int _padding = 12;
        private double _imageScale = 0.7;
        private bool _enableSnap = true;
        private const double SNAP_DISTANCE = 100;
        private const double DRAG_THRESHOLD = 10;
        private const double SNAP_POSITION_TOLERANCE = 10;
        private const int DRAG_DETECTION_DELAY = 0;

        // 状态变量
        private bool _isDragging = false;
        private bool _isHovered = false;
        private bool _isSnapped = true;
        private bool _isAnimating = false;
        private bool _isExpanded = false;
        private Point _dragStartPoint;
        private Point _windowStartPosition;
        private Point _firstMousePoint;
        private bool _isClick = false;
        private bool _isMouseOverWindow = false;
        private DateTime _dragDetectionStartTime;

        // 动画相关
        private Storyboard? _resizeStoryboard;
        private Action? _animationCompletedCallback;

        // 颜色设置
        private byte _normalRed = 0;
        private byte _normalGreen = 0;
        private byte _normalBlue = 255;
        private byte _hoverRed = 30;
        private byte _hoverGreen = 30;
        private byte _hoverBlue = 255;
        private byte _draggingRed = 60;
        private byte _draggingGreen = 60;
        private byte _draggingBlue = 255;
        private byte _alpha = 128;
        private byte _snappedAlpha = 100;

        // 动画资源
        private Storyboard? _colorStoryboard;
        private Storyboard? _shrinkStoryboard;
        private Storyboard? _growStoryboard;
        private Storyboard? _moveStoryboard;

        // 图像动画相关
        private Storyboard _imageShrinkStoryboard;  // 图像缩小动画
        private Storyboard _imageRestoreStoryboard; // 图像恢复动画
        private const double IMAGE_SHRINK_SCALE = 0.5; // 缩小比例
        private const double IMAGE_SHRINK_OPACITY = 0.1; // 缩小后的透明度
        private const double IMAGE_ANIMATION_DELAY = 0.2; // 等待延迟（秒）
                                                          // 在MainWindow类中添加
        private Image historyImage;
        private Image countImage;
        public void UpdateThemeColor(Color color)
        {
            // 更新主窗口颜色
            capsuleBorder.Background = new SolidColorBrush(color);

            // 更新SecondWindow颜色
            if (_secondWindow != null)
            {
                _secondWindow.UpdateThemeColor(color);
            }

            // 强制刷新当前状态颜色
            TransitionToColor(GetCurrentColor(_isHovered, _isDragging));

            // 通知设置窗口更新（如果打开的话）
            foreach (Window window in Application.Current.Windows)
            {
                if (window is Settings settingsWindow)
                {
                    // 这里可以添加更新设置窗口颜色的逻辑
                }
            }
        }
        // 定义一个事件（用于通知其他窗口）
        private Action _onStartClicked;
        public event Action OnStartClicked
        {
            add { _onStartClicked += value; }
            remove { _onStartClicked -= value; }
        }
        // 开始.png的点击事件
        // 新增：设置按钮点击事件
        private Action _onSettingsClicked;
        public event Action OnSettingsClicked
        {
            add { _onSettingsClicked += value; }
            remove { _onSettingsClicked -= value; }
        }
        public MainWindow()
        {
            InitializeComponent();
            // 获取DPI信息
            // 获取DPI信息
            var source = PresentationSource.FromVisual(this);
            if (source != null && source.CompositionTarget != null)
            {
                _dpiTransform = source.CompositionTarget.TransformToDevice;
                _dpiScaleFactor = _dpiTransform.M11; // 水平DPI缩放因子
            }
            historyImage = (Image)FindName("historyImage");
            countImage = (Image)FindName("countImage");
            //通过 App 实例获取 SecondWindow
            _secondWindow = (Application.Current as App)?.SecondWindowInstance;


            // 订阅开始按钮点击事件
            this.OnStartClicked += () =>
            {
                if (_secondWindow != null)
                {
                    // 切换到 Start 模式（这会触发随机抽取）
                    _secondWindow.SetState(SecondWindow.WindowState.Start);
                }
            };
            //颜色修改
            capsuleBorder.Background = new SolidColorBrush(Settings.ThemeColor);


            Resources.Add("CenterConverter", new CenterConverter());

            InitializeAnimations();
            InitializeCapsuleWindow();

            // 初始位置：固定在左侧
            this.Left = -_rectangleLength;
            this.Top = SystemParameters.PrimaryScreenHeight * 0.65;
            _isSnapped = true;

            // 确保初始状态是半透明
            capsuleBorder.Background = new SolidColorBrush(
                Color.FromArgb(_alpha, _normalRed, _normalGreen, _normalBlue));

            // 启动时自动吸附到左侧
            Loaded += (s, e) =>
            {
                if (_enableSnap)
                {
                    SnapToLeftEdge(true);
                }
            };

        }

        private void InitializeAnimations()
        {
            // 确保资源加载，避免null引用
            _colorStoryboard = FindResource("ColorTransitionStoryboard") as Storyboard;
            _shrinkStoryboard = FindResource("ShrinkStoryboard") as Storyboard;
            _growStoryboard = FindResource("GrowStoryboard") as Storyboard;

            // 初始化移动动画
            _moveStoryboard = new Storyboard();
            _moveStoryboard.Completed += (s, e) =>
            {
                _isAnimating = false;
                _animationCompletedCallback?.Invoke();
                _animationCompletedCallback = null;
            };

            // 初始化 resize 动画
            _resizeStoryboard = new Storyboard();
            _resizeStoryboard.Completed += (s, e) =>
            {
                _isAnimating = false;
                _animationCompletedCallback?.Invoke();
                _animationCompletedCallback = null;
            };

            // 初始化图像缩小动画
            _imageShrinkStoryboard = new Storyboard();
            _imageShrinkStoryboard.Duration = TimeSpan.FromSeconds(0.3);

            // 缩放动画（带弹性）
            DoubleAnimationUsingKeyFrames scaleXAnim = new DoubleAnimationUsingKeyFrames();
            scaleXAnim.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            scaleXAnim.KeyFrames.Add(new EasingDoubleKeyFrame(
                IMAGE_SHRINK_SCALE,
                KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.3)),
                new QuinticEase { EasingMode = EasingMode.EaseOut }
            ));
            Storyboard.SetTarget(scaleXAnim, imageScaleTransform);
            Storyboard.SetTargetProperty(scaleXAnim, new PropertyPath(ScaleTransform.ScaleXProperty));

            DoubleAnimationUsingKeyFrames scaleYAnim = new DoubleAnimationUsingKeyFrames();
            scaleYAnim.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            scaleYAnim.KeyFrames.Add(new EasingDoubleKeyFrame(
                IMAGE_SHRINK_SCALE,
                KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.3)),
                new QuinticEase { EasingMode = EasingMode.EaseOut }
            ));
            Storyboard.SetTarget(scaleYAnim, imageScaleTransform);
            Storyboard.SetTargetProperty(scaleYAnim, new PropertyPath(ScaleTransform.ScaleYProperty));

            // 透明度动画
            DoubleAnimation opacityAnim = new DoubleAnimation(
                1,
                IMAGE_SHRINK_OPACITY,
                TimeSpan.FromSeconds(0.3)
            );
            opacityAnim.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            Storyboard.SetTarget(opacityAnim, capsuleImage);
            Storyboard.SetTargetProperty(opacityAnim, new PropertyPath(OpacityProperty));

            _imageShrinkStoryboard.Children.Add(scaleXAnim);
            _imageShrinkStoryboard.Children.Add(scaleYAnim);
            _imageShrinkStoryboard.Children.Add(opacityAnim);

            // 初始化图像恢复动画
            _imageRestoreStoryboard = new Storyboard();
            _imageRestoreStoryboard.Duration = TimeSpan.FromSeconds(0.4);

            // 缩放恢复动画（带弹性）
            DoubleAnimationUsingKeyFrames restoreScaleXAnim = new DoubleAnimationUsingKeyFrames();
            restoreScaleXAnim.KeyFrames.Add(new EasingDoubleKeyFrame(IMAGE_SHRINK_SCALE, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            restoreScaleXAnim.KeyFrames.Add(new EasingDoubleKeyFrame(
                1.5,  // 超过原大小10%模拟弹性
                KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.2)),
                new QuinticEase { EasingMode = EasingMode.EaseOut }
            ));
            restoreScaleXAnim.KeyFrames.Add(new EasingDoubleKeyFrame(
                1,
                KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.4)),
                new QuinticEase { EasingMode = EasingMode.EaseIn }
            ));
            Storyboard.SetTarget(restoreScaleXAnim, imageScaleTransform);
            Storyboard.SetTargetProperty(restoreScaleXAnim, new PropertyPath(ScaleTransform.ScaleXProperty));

            DoubleAnimationUsingKeyFrames restoreScaleYAnim = new DoubleAnimationUsingKeyFrames();
            restoreScaleYAnim.KeyFrames.Add(new EasingDoubleKeyFrame(IMAGE_SHRINK_SCALE, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            restoreScaleYAnim.KeyFrames.Add(new EasingDoubleKeyFrame(
                1.1,
                KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.2)),
                new QuinticEase { EasingMode = EasingMode.EaseOut }
            ));
            restoreScaleYAnim.KeyFrames.Add(new EasingDoubleKeyFrame(
                1,
                KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.4)),
                new QuinticEase { EasingMode = EasingMode.EaseIn }
            ));
            Storyboard.SetTarget(restoreScaleYAnim, imageScaleTransform);
            Storyboard.SetTargetProperty(restoreScaleYAnim, new PropertyPath(ScaleTransform.ScaleYProperty));

            // 透明度恢复动画
            DoubleAnimation restoreOpacityAnim = new DoubleAnimation(
                IMAGE_SHRINK_OPACITY,
                1,
                TimeSpan.FromSeconds(0.4)
            );
            restoreOpacityAnim.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            Storyboard.SetTarget(restoreOpacityAnim, capsuleImage);
            Storyboard.SetTargetProperty(restoreOpacityAnim, new PropertyPath(OpacityProperty));

            _imageRestoreStoryboard.Children.Add(restoreScaleXAnim);
            _imageRestoreStoryboard.Children.Add(restoreScaleYAnim);
            _imageRestoreStoryboard.Children.Add(restoreOpacityAnim);
        }
        protected override void OnClosed(EventArgs e)
        {
            // 关闭 SecondWindow
            _secondWindow?.Close();
            base.OnClosed(e);
        }
        private void InitializeCapsuleWindow()
        {
            Height = _windowHeight + _padding * 2;
            Width = _rectangleLength + _windowHeight + _padding * 2;

            capsuleBorder.Height = _windowHeight;
            capsuleBorder.Width = _rectangleLength + _windowHeight;
            capsuleBorder.CornerRadius = new CornerRadius(_windowHeight / 2);

            // 设置图像缩放
            imageScaleTransform.ScaleX = _imageScale;
            imageScaleTransform.ScaleY = _imageScale;

            // 设置初始矩形宽度
            leftRectangle.Width = new GridLength(_rectangleLength);

            // 固定图片在右侧
            Grid.SetColumn(rightImageContainer, 1);
        }



        #region 事件处理
        // 图片鼠标抬起时触发恢复动画
        private void StartImage_MouseDown(object sender, MouseButtonEventArgs e)
        {
            // 如果SecondWindow正在动画中，阻止点击
            if (IsSecondWindowAnimating)
            {
                e.Handled = true;
                return;
            }

            // 触发事件（通知订阅者）
            _onStartClicked?.Invoke();

            // 清除之前的动画
            startImageScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            startImageScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);

            // 立即执行缩小动画（按下去）
            var shrinkAnimX = new DoubleAnimation(1, 0.8, TimeSpan.FromSeconds(0.2));
            var shrinkAnimY = new DoubleAnimation(1, 0.8, TimeSpan.FromSeconds(0.2));
            shrinkAnimX.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            shrinkAnimY.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };

            // 缩小动画完成后自动执行恢复动画（弹回来）
            shrinkAnimX.Completed += (s, args) =>
            {
                var growAnimX = new DoubleAnimation(0.8, 1, TimeSpan.FromSeconds(0.3));
                var growAnimY = new DoubleAnimation(0.8, 1, TimeSpan.FromSeconds(0.3));
                growAnimX.EasingFunction = FindResource("ElasticEaseOut") as IEasingFunction;
                growAnimY.EasingFunction = FindResource("ElasticEaseOut") as IEasingFunction;

                startImageScale.BeginAnimation(ScaleTransform.ScaleXProperty, growAnimX);
                startImageScale.BeginAnimation(ScaleTransform.ScaleYProperty, growAnimY);
            };

            startImageScale.BeginAnimation(ScaleTransform.ScaleXProperty, shrinkAnimX);
            startImageScale.BeginAnimation(ScaleTransform.ScaleYProperty, shrinkAnimY);
        }

        // 移除或修改 Image_MouseUp 方法，因为现在不需要等待鼠标松开了
        private void Image_MouseUp(object sender, MouseButtonEventArgs e)
        {
            // 对于开始按钮，我们不再需要在这里处理恢复动画
            if (sender is Image image && image.Name != "startImage")
            {
                // 只处理设置按钮的恢复动画
                ScaleTransform scale = settingImageScale;

                var growAnimX = new DoubleAnimation(scale.ScaleX, 1, TimeSpan.FromSeconds(0.3));
                var growAnimY = new DoubleAnimation(scale.ScaleY, 1, TimeSpan.FromSeconds(0.3));
                growAnimX.EasingFunction = FindResource("ElasticEaseOut") as IEasingFunction;
                growAnimY.EasingFunction = FindResource("ElasticEaseOut") as IEasingFunction;

                scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);

                scale.BeginAnimation(ScaleTransform.ScaleXProperty, growAnimX);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, growAnimY);
            }
        }

        private void SettingImage_MouseDown(object sender, MouseButtonEventArgs e)
        {
            // 设置按钮也采用同样的自动弹回逻辑
            var shrinkAnimX = new DoubleAnimation(1, 0.8, TimeSpan.FromSeconds(0.2));
            var shrinkAnimY = new DoubleAnimation(1, 0.8, TimeSpan.FromSeconds(0.2));
            shrinkAnimX.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            shrinkAnimY.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };

            // 缩小动画完成后自动执行恢复动画
            shrinkAnimX.Completed += (s, args) =>
            {
                var growAnimX = new DoubleAnimation(0.8, 1, TimeSpan.FromSeconds(0.3));
                var growAnimY = new DoubleAnimation(0.8, 1, TimeSpan.FromSeconds(0.3));
                growAnimX.EasingFunction = FindResource("ElasticEaseOut") as IEasingFunction;
                growAnimY.EasingFunction = FindResource("ElasticEaseOut") as IEasingFunction;

                settingImageScale.BeginAnimation(ScaleTransform.ScaleXProperty, growAnimX);
                settingImageScale.BeginAnimation(ScaleTransform.ScaleYProperty, growAnimY);
            };

            settingImageScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            settingImageScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);

            settingImageScale.BeginAnimation(ScaleTransform.ScaleXProperty, shrinkAnimX);
            settingImageScale.BeginAnimation(ScaleTransform.ScaleYProperty, shrinkAnimY);

            // 触发设置窗口显示事件
            _onSettingsClicked?.Invoke();
        }
        // 在MainWindow类中添加以下方法
        private void HistoryImage_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (_isAnimating) return;

            var storyboard = (Storyboard)FindResource("ImageClickAnimation");
            Storyboard.SetTarget(storyboard, historyImage);
            storyboard.Completed += (s, args) =>
            {
                // 这里将来实现历史按钮的功能
                MessageBox.Show("历史功能暂未实现");
            };
            storyboard.Begin();
        }

        private void CountImage_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (_isAnimating) return;

            var storyboard = (Storyboard)FindResource("ImageClickAnimation");
            Storyboard.SetTarget(storyboard, countImage);
            storyboard.Completed += (s, args) =>
            {
                // 这里将来实现人数按钮的功能
                MessageBox.Show("人数功能暂未实现");
            };
            storyboard.Begin();
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (_isExpanded || _isAnimating)
                return;

            if (e.LeftButton == MouseButtonState.Pressed && !_isDragging)
            {
                _isClick = true;
                _isDragging = false;
                _dragStartPoint = e.GetPosition(this);
                _windowStartPosition = new Point(this.Left, this.Top);
                _firstMousePoint = e.GetPosition(this);
                _dragDetectionStartTime = DateTime.Now;

                this.CaptureMouse();
            }
        }

        private void Window_MouseMove(object sender, MouseEventArgs e)
        {
            if (_isExpanded || _isAnimating)
                return;

            _isMouseOverWindow = true;

            if (_isDragging && e.LeftButton == MouseButtonState.Pressed)
            {
                UpdateDragPosition(e);
                return;
            }

            if (_isClick && e.LeftButton == MouseButtonState.Pressed)
            {
                TimeSpan elapsed = DateTime.Now - _dragDetectionStartTime;
                if (elapsed.TotalMilliseconds >= DRAG_DETECTION_DELAY)
                {
                    Point secondMousePoint = e.GetPosition(this);

                    double distance = Math.Sqrt(
                        Math.Pow(secondMousePoint.X - _firstMousePoint.X, 2) +
                        Math.Pow(secondMousePoint.Y - _firstMousePoint.Y, 2));

                    if (distance > DRAG_THRESHOLD)
                    {
                        StartDragging();
                    }
                }
            }
        }

        private void Window_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_isExpanded || _isAnimating)
                return;

            if (_isDragging)
            {
                EndDragging();
            }
            else if (_isClick)
            {
                HandleWindowClick();
                _isClick = false;
                this.ReleaseMouseCapture();
            }
        }

        private void CapsuleImage_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (_isExpanded && !_isAnimating)
            {
                e.Handled = true;
                ShrinkWindow();
            }
        }

        private void CapsuleBorder_MouseEnter(object sender, MouseEventArgs e)
        {
            if (!_isDragging && !_isAnimating)
            {
                _isHovered = true;
                TransitionToColor(GetCurrentColor(true, false));
            }
        }

        private void CapsuleBorder_MouseLeave(object sender, MouseEventArgs e)
        {
            if (!_isDragging && !_isAnimating)
            {
                System.Threading.Tasks.Task.Delay(100).ContinueWith(_ =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        if (!_isMouseOverWindow)
                        {
                            _isHovered = false;
                            TransitionToColor(GetCurrentColor(false, false));
                        }
                    });
                });
            }
            _isMouseOverWindow = false;
        }

        #endregion

        #region 拖动相关方法

        private void StartDragging()
        {
            _isDragging = true;
            _isClick = false;
            _isSnapped = false;

            _moveStoryboard?.Stop();
            _resizeStoryboard?.Stop();

            _shrinkStoryboard?.Begin();
            TransitionToColor(GetCurrentColor(_isHovered, true));
        }

        private void UpdateDragPosition(MouseEventArgs e)
        {
            // 获取鼠标在屏幕上的位置（考虑DPI缩放）
            Point mouseScreenPos = PointToScreen(e.GetPosition(this));

            // 应用DPI缩放修正
            double scaledDragStartX = _dragStartPoint.X * _dpiScaleFactor;
            double scaledDragStartY = _dragStartPoint.Y * _dpiScaleFactor;

            // 计算新位置（考虑DPI缩放）
            double newLeft = mouseScreenPos.X - scaledDragStartX;
            double newTop = mouseScreenPos.Y - scaledDragStartY;

            // 边界检查
            double screenWidth = SystemParameters.PrimaryScreenWidth;
            double screenHeight = SystemParameters.PrimaryScreenHeight;

            newLeft = Math.Max(0 - _rectangleLength,
                              Math.Min(newLeft, screenWidth - 20));
            newTop = Math.Max(0,
                             Math.Min(newTop, screenHeight - this.Height));

            this.Left = newLeft;
            this.Top = newTop;
        }

        private void EndDragging()
        {
            _isDragging = false;
            this.ReleaseMouseCapture();

            _growStoryboard?.Begin();
            TransitionToColor(GetCurrentColor(_isHovered, false));

            if (_enableSnap)
            {
                SnapToLeftEdge(false);
            }
        }

        private void HandleWindowClick()
        {
            if (!_isExpanded && !_isAnimating)
            {
                ExpandWindow();
            }
        }

        #endregion

        #region 展开/收缩相关方法

        private void ExpandWindow()
        {
            _isExpanded = true;
            _isAnimating = true;

            _shrinkStoryboard?.Stop();
            _growStoryboard?.Stop();
            _resizeStoryboard?.Stop();

            double currentWidth = leftRectangle.Width.Value;
            double targetWidth = currentWidth + _expandedLength;
            double currentBorderWidth = capsuleBorder.Width;
            double targetBorderWidth = targetWidth + _windowHeight;
            double currentWindowWidth = this.Width;
            double targetWindowWidth = targetBorderWidth + _padding * 2;

            // 先执行图像缩小动画
            _imageShrinkStoryboard.Begin();

            // 创建宽度动画
            DoubleAnimation borderWidthAnim = new DoubleAnimation(
                currentBorderWidth,
                targetBorderWidth,
                TimeSpan.FromSeconds(0.5)
            );
            borderWidthAnim.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            Storyboard.SetTarget(borderWidthAnim, capsuleBorder);
            Storyboard.SetTargetProperty(borderWidthAnim, new PropertyPath(Border.WidthProperty));

            // 创建窗口宽度动画
            DoubleAnimation windowWidthAnim = new DoubleAnimation(
                currentWindowWidth,
                targetWindowWidth,
                TimeSpan.FromSeconds(0.5)
            );
            windowWidthAnim.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            Storyboard.SetTarget(windowWidthAnim, this);
            Storyboard.SetTargetProperty(windowWidthAnim, new PropertyPath(WidthProperty));

            // 清空并添加动画
            _resizeStoryboard.Children.Clear();
            _resizeStoryboard.Children.Add(borderWidthAnim);
            _resizeStoryboard.Children.Add(windowWidthAnim);

            // 动画完成后更新实际宽度并恢复图像
            _animationCompletedCallback = () =>
            {
                leftRectangle.Width = new GridLength(targetWidth);

                // 显示开始.png和设置.png
                startImage.Visibility = Visibility.Visible;
                settingImage.Visibility = Visibility.Visible;

                // 等待延迟后执行恢复动画
                System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(IMAGE_ANIMATION_DELAY))
                    .ContinueWith(_ => Dispatcher.Invoke(() =>
                    {
                        _imageRestoreStoryboard.Begin();
                        _isExpanded = true;
                        _isAnimating = false;
                    }));
            };

            _resizeStoryboard.Begin();
        }

        private void ShrinkWindow()
        {
            _isAnimating = true;

            _resizeStoryboard?.Stop();

            double currentWidth = leftRectangle.Width.Value;
            double targetWidth = currentWidth - _expandedLength;
            double currentBorderWidth = capsuleBorder.Width;
            double targetBorderWidth = targetWidth + _windowHeight;
            double currentWindowWidth = this.Width;
            double targetWindowWidth = targetBorderWidth + _padding * 2;

            // 先执行图像缩小动画
            _imageShrinkStoryboard.Begin();

            // 创建宽度动画
            DoubleAnimation borderWidthAnim = new DoubleAnimation(
                currentBorderWidth,
                targetBorderWidth,
                TimeSpan.FromSeconds(0.5)
            );
            borderWidthAnim.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            Storyboard.SetTarget(borderWidthAnim, capsuleBorder);
            Storyboard.SetTargetProperty(borderWidthAnim, new PropertyPath(Border.WidthProperty));

            // 创建窗口宽度动画
            DoubleAnimation windowWidthAnim = new DoubleAnimation(
                currentWindowWidth,
                targetWindowWidth,
                TimeSpan.FromSeconds(0.5)
            );
            windowWidthAnim.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            Storyboard.SetTarget(windowWidthAnim, this);
            Storyboard.SetTargetProperty(windowWidthAnim, new PropertyPath(WidthProperty));

            // 清空并添加动画
            _resizeStoryboard.Children.Clear();
            _resizeStoryboard.Children.Add(borderWidthAnim);
            _resizeStoryboard.Children.Add(windowWidthAnim);

            // 动画完成后更新实际宽度并恢复图像
            _animationCompletedCallback = () =>
            {
                leftRectangle.Width = new GridLength(targetWidth);

                // 隐藏开始.png和设置.png
                startImage.Visibility = Visibility.Collapsed;
                settingImage.Visibility = Visibility.Collapsed;
                // 等待延迟后执行恢复动画
                System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(IMAGE_ANIMATION_DELAY))
                    .ContinueWith(_ => Dispatcher.Invoke(() =>
                    {
                        _imageRestoreStoryboard.Begin();
                        _isExpanded = false;
                        _isAnimating = false;
                    }));
            };

            _resizeStoryboard.Begin();
        }

        #endregion

        #region 吸附逻辑（只吸附到左侧）

        private void SnapToLeftEdge(bool immediate)
        {
            if (_isAnimating || _isDragging || _isExpanded) return;

            // 固定吸附到左侧位置（考虑DPI缩放）
            double targetX = -(_rectangleLength * _dpiScaleFactor);

         

            double distanceToTarget = Math.Abs(this.Left - targetX);

            if (distanceToTarget <= SNAP_POSITION_TOLERANCE * _dpiScaleFactor)
            {
                this.Left = targetX;
                _isSnapped = true;
                return;
            }

            _isAnimating = true;

            if (immediate)
            {
                this.Left = targetX;
                _isSnapped = true;
                _isAnimating = false;
            }
            else
            {
                AnimateWindowPosition(targetX, this.Top);

                _animationCompletedCallback = () =>
                {
                    _isSnapped = true;
                    _isAnimating = false;
                };
            }
        }

        private void AnimateWindowPosition(double targetX, double targetY)
        {
            if (_moveStoryboard == null)
            {
                _moveStoryboard = new Storyboard();
            }
            else
            {
                _moveStoryboard.Stop();
            }

            _moveStoryboard.Completed += (s, e) =>
            {
                _isAnimating = false;
                _animationCompletedCallback?.Invoke();
            };

            DoubleAnimation xAnim = new DoubleAnimation(
                this.Left,
                targetX,
                TimeSpan.FromSeconds(0.3)
            );
            xAnim.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            Storyboard.SetTarget(xAnim, this);
            Storyboard.SetTargetProperty(xAnim, new PropertyPath(LeftProperty));

            DoubleAnimation yAnim = new DoubleAnimation(
                this.Top,
                targetY,
                TimeSpan.FromSeconds(0.3)
            );
            yAnim.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            Storyboard.SetTarget(yAnim, this);
            Storyboard.SetTargetProperty(yAnim, new PropertyPath(TopProperty));

            _moveStoryboard.Children.Add(xAnim);
            _moveStoryboard.Children.Add(yAnim);
            _moveStoryboard.Begin();
        }

        #endregion

        #region 辅助方法

        // 在 MainWindow.cs 中添加这个方法
        // 在 MainWindow.cs 中添加这个方法
        public StudentInfo GetStudentInfo(int studentId)
        {
            // 从App实例中获取学生信息
            if (App.CurrentSettings.StudentList.ContainsKey(studentId))
            {
                return App.CurrentSettings.StudentList[studentId];
            }
            return null;
        }

        private Color ChangeColorBrightness(Color color, float factor)
        {
            float r = (float)color.R;
            float g = (float)color.G;
            float b = (float)color.B;

            // 调整亮度
            r = Math.Min(255, Math.Max(0, r + r * factor));
            g = Math.Min(255, Math.Max(0, g + g * factor));
            b = Math.Min(255, Math.Max(0, b + b * factor));

            return Color.FromArgb(color.A, (byte)r, (byte)g, (byte)b);
        }
        private Color GetCurrentColor(bool isHover, bool isDragging)
        {
            // 使用Settings中的主题颜色作为基准
            Color baseColor = Settings.ThemeColor;

            if (isDragging)
            {
                // 拖动时变浅（增加亮度）
                return ChangeColorBrightness(baseColor, 0.2f);
            }
            else if (isHover)
            {
                // 悬停时变深（减少亮度）
                return ChangeColorBrightness(baseColor, -0.15f);
            }
            else if (_isSnapped)
            {
                // 吸附状态使用半透明主题色
                baseColor.A = _snappedAlpha;
                return baseColor;
            }
            else
            {
                // 默认状态使用主题色
                return baseColor;
            }
        }

        private void TransitionToColor(Color targetColor)
        {
            if (_colorStoryboard == null) return;

            Color currentColor = ((SolidColorBrush)capsuleBorder.Background).Color;
            _colorStoryboard.Stop();

            ColorAnimation colorAnim = (ColorAnimation)_colorStoryboard.Children[0];
            colorAnim.From = currentColor;
            colorAnim.To = targetColor;

            _colorStoryboard.Begin();
        }

        #endregion
        // 添加方法用于设置开始按钮状态
        public void SetStartButtonEnabled(bool enabled)
        {
            Dispatcher.Invoke(() =>
            {
                if (startImage != null)
                {
                    // 设置可用性
                    startImage.IsHitTestVisible = enabled;

                    // 设置透明度
                    double targetOpacity = enabled ? 1.0 : 0.5;

                    // 创建透明度动画
                    DoubleAnimation opacityAnimation = new DoubleAnimation(
                        startImage.Opacity,
                        targetOpacity,
                        TimeSpan.FromSeconds(0.3)
                    );
                    opacityAnimation.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };

                    startImage.BeginAnimation(OpacityProperty, opacityAnimation);
                }
            });
        }
    }
}