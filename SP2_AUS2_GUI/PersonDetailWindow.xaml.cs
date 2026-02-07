using SP2_AUS2_Database.Views;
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

namespace SP2_AUS2_GUI
{
    /// <summary>
    /// Interaction logic for PersonDetailWindow.xaml
    /// </summary>
    public partial class PersonDetailWindow : Window
    {
        public PersonDetailWindow(Person_View person, List<PCRTest_View> tests)
        {
            InitializeComponent();
            DataContext = person;
            TestsListGrid.ItemsSource = tests;
            TextBlock_PCRTest.Text = "Počet PCR testov: " + tests.Count();
        }
    }
}
