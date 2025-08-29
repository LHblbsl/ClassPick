using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace testdemo
{
    public partial class ExcludeFromUpWindow : Window
    {
        public List<StudentExclusionItem> StudentItems { get; private set; }
        private Dictionary<int, StudentInfo> _studentList;

        public ExcludeFromUpWindow(Dictionary<int, StudentInfo> studentList, List<int> excludedStudents)
        {
            InitializeComponent();
            _studentList = studentList;

            // 初始化学生项
            StudentItems = studentList
                .OrderBy(kv => kv.Key)
                .Select(kv => new StudentExclusionItem
                {
                    StudentId = kv.Key,
                    StudentName = kv.Value.Name,
                    IsExcluded = excludedStudents.Contains(kv.Key)
                })
                .ToList();

            StudentsListBox.ItemsSource = StudentItems;
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        public List<int> GetExcludedStudents()
        {
            return StudentItems
                .Where(item => item.IsExcluded)
                .Select(item => item.StudentId)
                .ToList();
        }
    }

    public class StudentExclusionItem
    {
        public int StudentId { get; set; }
        public string StudentName { get; set; }
        public bool IsExcluded { get; set; }

        public override string ToString()
        {
            return $"{StudentId:00} - {StudentName}";
        }
    }
}