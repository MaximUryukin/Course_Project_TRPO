using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
/*
namespace WeldingOpLogin
{
    /// <summary>
    /// Interaction logic for LockringPointsWindow.xaml
    /// </summary>
    public partial class LockringPointsWindow : Window
    {
        public int StationNumber;
        public string OperatorId;
        public Dictionary<string, int> StationPoints; //список точек других станций    //инициализируем из родителького окна перед вызовом
        internal Action<bool?> SaveOperationCompleted;

        public LockringPointsWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            //подстветим номер станции
            gLabelPointNumber.Content = StationNumber.ToString();
            gLabelOperID.Content = OperatorId;

            //подсветим точки, уже выбранные на других станциях
            //debug - добавить try catch
            foreach (var point in StationPoints)
            {
                Button curButton = this.FindName("gBtn" + point.Key) as Button;
                if (point.Value != StationNumber)
                {
                    //точка присвоена другой станции
                    curButton.IsEnabled = false;
                    curButton.Background = Brushes.Gray;
                    curButton.Content = "#" + curButton.Content + "\n ст." + point.Value;
                    curButton.FontSize = 24;
                    curButton.HorizontalContentAlignment = HorizontalAlignment.Center;
                }
            }
        }

        private void BtnPointPressed(object sender, RoutedEventArgs e)
        {
            Button clickedButton = sender as Button;
            string tag = clickedButton.Tag.ToString();

            if (!StationPoints.ContainsKey(tag)) // Если кнопка ещё не выбрана
            {
                // Выбираем точку
                StationPoints.Add(tag, StationNumber);
                SetButtonsState(tag, true); // Включаем зеленый фон для всех кнопок с этим тегом
            }
            else
            {
                // Отменяем выбор
                StationPoints.Remove(tag);
                SetButtonsState(tag, false); // Возвращаем исходное состояние фона
            }

            UpdateGUIListPoints();          // Обновляем GUI-список выбранных точек
            CheckNoSelectedPoints();       // Проверяем наличие хотя бы одной выбранной точки
        }

        private void SetButtonsState(string tag, bool isSelected)
        {
            IEnumerable<Button> buttonsWithTag = FindAllButtonsByTag(tag); // Получаем список кнопок с данным тегом

            foreach (Button btn in buttonsWithTag)
            {
                if (isSelected)
                {
                    btn.Background = Brushes.LimeGreen;
                }
                else
                {
                    btn.Background = Brushes.White;
                }
            }
        }

        private IEnumerable<Button> FindAllButtonsByTag(string tag)
        {
            List<Button> result = new List<Button>();
            DependencyObject rootElement = VisualTreeHelper.GetChild(this, 0);

            FindElementsInVisualTree(rootElement, tag, result);
            return result;
        }

        // Рекурсивный обход дерева визуальных объектов
        private static void FindElementsInVisualTree(DependencyObject parent, string targetTag, ICollection<Button> foundButtons)
        {
            var childrenCount = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < childrenCount; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is Button button && button.Tag?.ToString() == targetTag)
                {
                    foundButtons.Add(button);
                }

                FindElementsInVisualTree(child, targetTag, foundButtons);
            }
        }

        private bool CheckNoSelectedPoints()
        {
            bool noPoint = true;
            foreach (var point in StationPoints)
            {
                if (point.Value == StationNumber)
                {
                    noPoint = false;
                }
            }
            gLabelSetPointsMsg.Visibility = noPoint ? Visibility.Visible : Visibility.Collapsed;
            return noPoint;
        }

        private void UpdateGUIListPoints()
        {
            gLabelPoints.Content = MainWindow.GetStringListPoints(StationNumber, StationPoints);
        }

        private void GBtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!CheckNoSelectedPoints())
                this.DialogResult = true;
        }

        private void GBtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}*/

namespace WeldingOpLogin
{

    public partial class LockringPointsWindow : Window
    {
        public int StationNumber;
        public string OperatorId;
        public Dictionary<string, int> StationPoints; // Список точек других станций

        // Используем событие для передачи результата
        public event Action<bool?, Dictionary<string, int>> SaveOperationCompleted;

        public LockringPointsWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Подсветим номер станции
            gLabelPointNumber.Content = StationNumber.ToString();
            gLabelOperID.Content = OperatorId;

            // Подсветим точки, уже выбранные на других станциях
            foreach (var point in ((MainWindow)Owner).GlobalStationPoints)
            {
                Button curButton = this.FindName("gBtn" + point.Key) as Button;
                if (curButton != null && point.Value != StationNumber)
                {
                    // Точка присвоена другой станции
                    curButton.IsEnabled = false;
                    curButton.Background = Brushes.Gray;
                    curButton.Content = "#" + curButton.Content + "\nст." + point.Value;
                    curButton.FontSize = 16;
                    curButton.HorizontalContentAlignment = HorizontalAlignment.Center;
                }
            }
        }

        private void BtnPointPressed(object sender, RoutedEventArgs e)
        {
            Button clickedButton = sender as Button;
            string tag = clickedButton.Tag.ToString();

            if (!StationPoints.ContainsKey(tag)) // Если кнопка ещё не выбрана
            {
                // Выбираем точку
                StationPoints.Add(tag, StationNumber);
                SetButtonsState(tag, true); // Включаем зелёный фон для всех кнопок с этим тегом
            }
            else
            {
                // Отменяем выбор
                StationPoints.Remove(tag);
                SetButtonsState(tag, false); // Возвращаем исходное состояние фона
            }

            UpdateGUIListPoints();          // Обновляем GUI-список выбранных точек
            CheckNoSelectedPoints();       // Проверяем наличие хотя бы одной выбранной точки
        }

        private void SetButtonsState(string tag, bool isSelected)
        {
            IEnumerable<Button> buttonsWithTag = FindAllButtonsByTag(tag); // Получаем список кнопок с данным тегом

            foreach (Button btn in buttonsWithTag)
            {
                if (isSelected)
                {
                    btn.Background = Brushes.LimeGreen;
                }
                else
                {
                    btn.Background = Brushes.White;
                }
            }
        }

        private IEnumerable<Button> FindAllButtonsByTag(string tag)
        {
            List<Button> result = new List<Button>();
            DependencyObject rootElement = VisualTreeHelper.GetChild(this, 0);

            FindElementsInVisualTree(rootElement, tag, result);
            return result;
        }

        // Рекурсивный обход дерева визуальных объектов
        private static void FindElementsInVisualTree(DependencyObject parent, string targetTag, ICollection<Button> foundButtons)
        {
            var childrenCount = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < childrenCount; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is Button button && button.Tag?.ToString() == targetTag)
                {
                    foundButtons.Add(button);
                }

                FindElementsInVisualTree(child, targetTag, foundButtons);
            }
        }

        private bool CheckNoSelectedPoints()
        {
            bool noPoint = true;
            foreach (var point in StationPoints)
            {
                if (point.Value == StationNumber)
                {
                    noPoint = false;
                }
            }
            gLabelSetPointsMsg.Visibility = noPoint ? Visibility.Visible : Visibility.Collapsed;
            return noPoint;
        }

        private void UpdateGUIListPoints()
        {
            gLabelPoints.Content = MainWindow.GetStringListPoints(StationNumber, StationPoints);
        }

        private void GBtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!CheckNoSelectedPoints()) // проверяем наличие хотя бы одной выбранной точки
            {
                // Передаем результат через событие
                SaveOperationCompleted?.Invoke(true, StationPoints);
                this.DialogResult = true;
            }
        }

        private void GBtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}
