using SP2_AUS2_Database;
using SP2_AUS2_Library;
using System.Windows;
using System.Windows.Input;

namespace SP2_AUS2_GUI
{
    /// <summary>
    /// Interaction logic for HeapFileWindow.xaml
    /// </summary>
    public partial class HeapFileWindow : Window
    {
        private Database database;
        private bool isMain;

        public HeapFileWindow(Database database, bool isMain)
        {
            InitializeComponent();

            this.database = database;
            this.isMain = isMain;

            UpdateWindow();
        }

        private void UpdateWindow()
        {
            BlocksListGrid.ItemsSource = null;

            var _blockList = database.GetHeapFileBlocks(isMain);
            BlocksListGrid.ItemsSource = _blockList;

            string _partiallyEmptyBlocks = "";
            database.GetHeapFilePartiallyEmptyBlocks(isMain).ForEach(block =>
            {
                _partiallyEmptyBlocks += block + " ";
            });

            string _emptyBlocks = "";
            database.GetHeapFileEmptyBlocks(isMain).ForEach(block =>
            {
                _emptyBlocks += block + " ";
            });

            TextBlock_Blocks.Text = $"Počet blokov: {database.GetHeapFileBlockCount(isMain):n0}" +
                $"\nBlocking factor: {database.GetHeapFileBlockingFactor(isMain):n0}" +
                $"\nVeľkosť záznamu: {database.GetHeapFileRecordSize(isMain):n0}B" +
                $"\nVeľkosť bloku: {database.GetHeapFileBlockSize(isMain):n0}B" +
                $"\nVeľkosť súboru: {database.GetHeapFileSize(isMain):n0}B" +
                $"\nČiastočne voľné bloky: {_partiallyEmptyBlocks}" +
                $"\nVoľné bloky: {_emptyBlocks}";
        }

        private void BlocksListGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (BlocksListGrid.SelectedItem is Block_View<Person> _block)
            {
                var detailWindow = new BlockDetailWindow(new(_block));
                detailWindow.ShowDialog();
            }
        }
    }
}
