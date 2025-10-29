using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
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
    /// Interaction logic for PointsWindow.xaml
    /// </summary>
    public partial class PointsWindow : Window
    {
        public int StationNumber;
        public string OperatorId;
        public Dictionary<string, int> StationPoints; //список точек других станций    //инициализируем из родителького окна перед вызовом

        public PointsWindow()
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
            Button curBtn = sender as Button;
            string tag = curBtn.Tag.ToString();
            if (!StationPoints.ContainsKey(tag))
            {
                //we don't have this point - we neet to add it
                StationPoints.Add(tag, StationNumber);
                curBtn.Background = Brushes.LimeGreen;
            }
            else
            {
                //we already have this point - we neet to exclude it
                StationPoints.Remove(tag);
                curBtn.Background = Brushes.Transparent;
            }
            UpdateGUIListPoints();
            CheckNoSelectedPoints();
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
}
*/
namespace WeldingOpLogin
{
    public partial class PointsWindow : Window
    {
        public int StationNumber;
        public string OperatorId;
        internal Dictionary<string, int> StationPoints;

        public PointsWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, EventArgs e)
        {
            foreach (var point in ((MainWindow)Owner).GlobalStationPoints)
            {
                Button button = FindName("gBtn" + point.Key) as Button;
                if (button != null && point.Value != StationNumber)
                {
                    button.IsEnabled = false;
                    button.Background = Brushes.Gray;
                    button.Content = "#" + button.Content + "\n ст." + point.Value;
                    button.FontSize = 24;
                    button.HorizontalContentAlignment = HorizontalAlignment.Center;
                }
            }
        }

        private void BtnPointPressed(object sender, RoutedEventArgs e)
        {
            Button curBtn = sender as Button;
            string tag = curBtn.Tag.ToString();

            if (!((MainWindow)Owner).GlobalStationPoints.ContainsKey(tag))
            {
                ((MainWindow)Owner).GlobalStationPoints[tag] = StationNumber;
                curBtn.Background = Brushes.LimeGreen;
            }
            else
            {
                curBtn.Background = Brushes.Transparent;
            }

            UpdateGUIListPoints();
        }

        private void UpdateGUIListPoints()
        {
            gLabelPoints.Content = string.Join(", ", ((MainWindow)Owner).GlobalStationPoints.Where(p => p.Value == StationNumber).Select(p => p.Key));
        }

        private void GBtnSave_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }

        private void GBtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}

