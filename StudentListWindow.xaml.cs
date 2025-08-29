using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace testdemo
{
    public partial class StudentListWindow : Window
    {
        public StudentListWindow(Dictionary<int, StudentInfo> studentList)
        {
            InitializeComponent();
            LoadStudentList(studentList);
        }

        // StudentListWindow.xaml.cs 修改
        private void LoadStudentList(Dictionary<int, StudentInfo> studentList)
        {
            StudentListPanel.Children.Clear();

            foreach (var student in studentList.OrderBy(s => s.Key))
            {
                var border = new Border
                {
                    Style = (Style)FindResource("CapsuleItem")
                };

                var stackPanel = new StackPanel { Orientation = Orientation.Horizontal };

                // 添加学号
                stackPanel.Children.Add(new TextBlock
                {
                    Text = student.Key.ToString("00"),
                    FontWeight = FontWeights.Bold,
                    Foreground = System.Windows.Media.Brushes.White,
                    Width = 30,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(5, 0, 5, 0)
                });

                // 添加QQ头像
                var avatarImage = new Image
                {
                    Width = 40,
                    Height = 40,
                    Source = student.Value.Avatar, // 这里会调用 Avatar 的 getter
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(5, 0, 10, 0)
                };
                stackPanel.Children.Add(avatarImage);

                // 添加姓名和QQ号
                var infoStack = new StackPanel
                {
                    Margin = new Thickness(10, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };

                infoStack.Children.Add(new TextBlock
                {
                    Text = student.Value.Name,
                    Foreground = System.Windows.Media.Brushes.White,
                    FontWeight = FontWeights.Bold,
                    FontSize = 14
                });

                infoStack.Children.Add(new TextBlock
                {
                    Text = $"QQ: {student.Value.QQNumber}",
                    Foreground = System.Windows.Media.Brushes.White,
                    FontSize = 12,
                    Opacity = 0.8
                });

                stackPanel.Children.Add(infoStack);
                border.Child = stackPanel;
                StudentListPanel.Children.Add(border);
            }
        }
    }
}