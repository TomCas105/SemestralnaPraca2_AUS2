using SP2_AUS2_Database.Views;
using System.Windows;

namespace SP2_AUS2_GUI
{
    /// <summary>
    /// Interaction logic for TestDetailWindow.xaml
    /// </summary>
    public partial class TestDetailWindow : Window
    {
        public TestDetailWindow(PCRTest_View test)
        {
            InitializeComponent();
            DataContext = test;
        }
    }
}
