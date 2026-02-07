using SP2_AUS2_Database.Views;
using System.Windows;

namespace SP2_AUS2_GUI
{
    /// <summary>
    /// Interaction logic for BlockDetailWindow.xaml
    /// </summary>
    public partial class BlockDetailWindow : Window
    {
        public BlockDetailWindow(Block_View block)
        {
            InitializeComponent();
            TextBlock_Persons.Text = $"Blok: {block.BlockIndex:n0}\nVeľkosť bloku: {block.ByteSizeToString:n0}\nPočet platných záznamov: {block.ValidCount:n0}";
            PersonsListGrid.ItemsSource = block.Records;
        }
    }
}
