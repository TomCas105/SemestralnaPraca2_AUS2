using SP2_AUS2_Database.Views;
using System.Windows;

namespace SP2_AUS2_GUI
{
    /// <summary>
    /// Interaction logic for TestsWindow.xaml
    /// </summary>
    public partial class TestsWindow : Window
    {
        public TestsWindow(List<PCRTest_View> tests)
        {
            InitializeComponent();
            TestsDataGrid.ItemsSource = tests;
        }
    }
}
