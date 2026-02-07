using SP2_AUS2_Database.Views;
using System.Windows;

namespace SP2_AUS2_GUI
{
    /// <summary>
    /// Interaction logic for PersonsWindow.xaml
    /// </summary>
    public partial class PersonsWindow : Window
    {
        public PersonsWindow(List<Person_View> persons)
        {
            InitializeComponent();
            PersonsDataGrid.ItemsSource = persons;
        }
    }
}
