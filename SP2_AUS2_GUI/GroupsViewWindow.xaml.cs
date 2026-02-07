using SP2_AUS2_Database;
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
    /// Interaction logic for GroupsViewWindow.xaml
    /// </summary>
    public partial class GroupsViewWindow : Window
    {

        private Database database;

        public GroupsViewWindow(Database database)
        {
            InitializeComponent();

            this.database = database;

            UpdateWindow();
        }
        private void UpdateWindow()
        {
            GroupsListGrid.ItemsSource = null;

            var _groupsList = database.GetGroupViews(true);
            GroupsListGrid.ItemsSource = _groupsList;

            TextBlock_Groups.Text = $"Počet skupín: {_groupsList.Count:n0}" +
                $"\nSplit Pointer: {database.GetSplitPointer(true)}";
        }
    }
}
