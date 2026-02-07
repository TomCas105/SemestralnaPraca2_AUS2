using Microsoft.Win32;
using SP2_AUS2_Database;
using SP2_AUS2_Database.Views;
using SP2_AUS2_Library;
using SP2_AUS2_Tester;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;

namespace SP2_AUS2_GUI
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private Database database;

        public MainWindow()
        {
            InitializeComponent();

            database = new();

            UpdateWindow();

            Closing += MainWindow_Closing;
        }

        private void MainWindow_Closing(object? sender, CancelEventArgs e)
        {
            database.CloseDatabase();
        }

        private void UpdateWindow()
        {
            PersonsListGrid.ItemsSource = null;
            TestsListGrid.ItemsSource = null;

            if (!database.FileIsOpen)
            {
                TextBlock_Person.Text = $"Pacienti (0)";
                TextBlock_PCRTest.Text = $"PCR Testy (0)";
                return;
            }

            var _persons = database.GetAllPersons();
            PersonsListGrid.ItemsSource = _persons;
            TextBlock_Person.Text = $"Pacienti ({_persons.Count})";

            var _tests = database.GetAllPCRTests();
            TestsListGrid.ItemsSource = _tests;
            TextBlock_PCRTest.Text = $"PCR Testy ({_tests.Count})";
        }

        private void CreateNewFile(object sender, RoutedEventArgs e)
        {
            (string, string)[] _inputFields = {
                ("Veľkosť bloku primárneho súboru pre pacientov", "1024"),
                ("Veľkosť bloku preplňujúceho súboru pre pacientov", "256"),
                ("Veľkosť bloku primárneho súboru pre PCR testy", "1024"),
                ("Veľkosť bloku preplňujúceho súboru pre PCR testy", "256")
            };

            InputWindow _inputWindow = new(_inputFields);
            _inputWindow.ShowDialog();

            if (!_inputWindow.result)
            {
                return;
            }

            string[] _inputValues = _inputWindow.InputValues;
            int.TryParse(_inputValues[0], out int _personBlockSize);
            int.TryParse(_inputValues[1], out int _personOverflowBlockSize);
            int.TryParse(_inputValues[2], out int _pcrTestBlockSize);
            int.TryParse(_inputValues[3], out int _pcrTestOverflowBlockSize);

            SaveFileDialog _dialog = new()
            {
                Filter = "database files (*.database)|*.database",
                Title = "Uložiť binárny súbor."
            };

            if (_dialog.ShowDialog() == true)
            {
                string _filePath = _dialog.FileName;

                if (!database.CreateNewDatabase(_filePath, _personBlockSize, _personOverflowBlockSize, _pcrTestBlockSize, _pcrTestOverflowBlockSize))
                {
                    MessageBox.Show($"Súbor sa nepodarilo vytvoriť.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                }

                UpdateWindow();
            }
        }

        private void OpenFile(object sender, RoutedEventArgs e)
        {
            OpenFileDialog _dialog = new()
            {
                Filter = "database files (*.database)|*.database",
                Title = "Otvoriť binárny súbor."
            };

            if (_dialog.ShowDialog() == true)
            {
                string _filePath = _dialog.FileName;

                if (!database.OpenDatabase(_filePath))
                {
                    MessageBox.Show($"Súbor sa nepodarilo otvoriť.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                }

                UpdateWindow();
            }
        }

        private void CloseFile(object sender, RoutedEventArgs e)
        {
            database.CloseDatabase();
            UpdateWindow();
        }

        private void GenerateData(object sender, RoutedEventArgs e)
        {
            if (!database.FileIsOpen)
            {
                MessageBox.Show($"Nie je otvorený žiaden súbor.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            (string, string)[] _inputFields = {
                ("Počet pacientov", "1000"),
                ("Počet testov", "1000")
            };
            InputWindow _inputWindow = new(_inputFields);
            _inputWindow.ShowDialog();

            if (!_inputWindow.result)
            {
                return;
            }

            string[] _inputValues = _inputWindow.InputValues;
            int.TryParse(_inputValues[0], out int _personCount);
            int.TryParse(_inputValues[1], out int _testCount);

            database.GenerateData(_personCount, _testCount);
            UpdateWindow();
        }

        private void ClearAllData(object sender, RoutedEventArgs e)
        {
            database.ClearAllData();
            UpdateWindow();
        }

        private void Task1_InsertPCRTest(object sender, RoutedEventArgs e)
        {
            if (!database.FileIsOpen)
            {
                MessageBox.Show("Nie je otvorený žiaden súbor.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            (string, string)[] _inputFields = {
                ("ID osoby", "0000000001"),
                ("Dátum testu (deň.mesiac.rok)", $"{DateTime.Today:d.M.yyyy}"),
                ("Čas testu (hodina:minúta:sekunda)", $"{TimeOnly.FromDateTime(DateTime.Now):H:mm:ss}"),
                ("Výsledok testu je pozitívny? (áno/nie)", "nie"),
                ("Hodnota testu", "0.0"),
                ("Poznámka (max. 11 znakov)", "")
            };

            InputWindow _inputWindow = new(_inputFields);
            _inputWindow.ShowDialog();

            if (!_inputWindow.result)
            {
                return;
            }

            string[] _inputValues = _inputWindow.InputValues;
            DateOnly.TryParseExact(_inputValues[1], "d.M.yyyy", out var _date);
            TimeOnly.TryParseExact(_inputValues[2], "H:mm:ss", out var _time);
            bool _isPositive = _inputValues[3].Equals("áno");
            double.TryParse(_inputValues[4], out double _value);

            if (database.Task1_InsertPCRTest(_inputValues[0], _date, _time, _isPositive, _value, _inputValues[5]))
            {
                UpdateWindow();
            }
            else
            {
                MessageBox.Show("PCR test sa nepodarilo vložiť.", "Výsledok", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void Task2_GetPersonWithTests(object sender, RoutedEventArgs e)
        {
            if (!database.FileIsOpen)
            {
                MessageBox.Show("Nie je otvorený žiaden súbor.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            (string, string)[] _inputFields = {
                ("ID osoby", "0000000001")
            };

            InputWindow _inputWindow = new(_inputFields);
            _inputWindow.ShowDialog();

            if (!_inputWindow.result)
            {
                return;
            }

            string[] _inputValues = _inputWindow.InputValues;
            var _personWithTests = database.Task2_GetPersonWithTests(_inputValues[0]);

            if (_personWithTests.Item1 != null)
            {
                PersonDetailWindow _window = new(_personWithTests.Item1, _personWithTests.Item2);
                _window.ShowDialog();
            }
            else
            {
                MessageBox.Show("pacient nebol najdený.", "Výsledok", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void Task3_GetPCRTestWithPerson(object sender, RoutedEventArgs e)
        {
            if (!database.FileIsOpen)
            {
                MessageBox.Show("Nie je otvorený žiaden súbor.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            (string, string)[] _inputFields = {
                ("číslo testu", "1")
            };

            InputWindow _inputWindow = new(_inputFields);
            _inputWindow.ShowDialog();

            if (!_inputWindow.result)
            {
                return;
            }

            string[] _inputValues = _inputWindow.InputValues;
            int.TryParse(_inputValues[0], out int _number);

            var _testWithPerson = database.Task3_GetPCRTestWithPerson(_number);

            if (_testWithPerson != null)
            {
                TestDetailWindow _window = new(_testWithPerson);
                _window.ShowDialog();
            }
            else
            {
                MessageBox.Show("PCR test nebol najdený.", "Výsledok", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void Task4_InsertPerson(object sender, RoutedEventArgs e)
        {
            if (!database.FileIsOpen)
            {
                MessageBox.Show("Nie je otvorený žiaden súbor.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            (string, string)[] _inputFields = {
                ("Krstné meno (max. 15 znakov)", DatabaseTools.GetRandomMaleName()),
                ("Priezvisko (max. 14 znakov)", DatabaseTools.GetRandomLastName()),
                ("Dátum narodenia (deň.mesiac.rok)", $"{DateTime.Today:d.M.yyyy}")
            };

            InputWindow _inputWindow = new(_inputFields);
            _inputWindow.ShowDialog();

            if (!_inputWindow.result)
            {
                return;
            }

            string[] _inputValues = _inputWindow.InputValues;
            DateOnly.TryParseExact(_inputValues[2], "d.M.yyyy", out var _date);

            database.Task4_InsertPerson(_inputValues[0], _inputValues[1], _date);
            UpdateWindow();
        }

        private void Task5_DeletePCRTest(object sender, RoutedEventArgs e)
        {
            if (!database.FileIsOpen)
            {
                MessageBox.Show("Nie je otvorený žiaden súbor.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            (string, string)[] _inputFields = {
                ("číslo testu", "1")
            };
            InputWindow _inputWindow = new(_inputFields);
            _inputWindow.ShowDialog();
            if (!_inputWindow.result)
            {
                return;
            }
            string[] _inputValues = _inputWindow.InputValues;
            int.TryParse(_inputValues[0], out int _number);
            var _result = database.Task5_DeletePCRTest(_number);
            UpdateWindow();

            if (_result)
            {
                MessageBox.Show($"PCR test bol úspešne vymazaný.", "Výsledok", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("PCR test nebol najdený.", "Výsledok", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void Task6_DeletePerson(object sender, RoutedEventArgs e)
        {
            if (!database.FileIsOpen)
            {
                MessageBox.Show("Nie je otvorený žiaden súbor.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            (string, string)[] _inputFields = {
                ("ID osoby", "0000000001")
            };

            InputWindow _inputWindow = new(_inputFields);
            _inputWindow.ShowDialog();

            if (!_inputWindow.result)
            {
                return;
            }

            string[] _inputValues = _inputWindow.InputValues;

            var _result = database.Task6_DeletePerson(_inputValues[0]);
            UpdateWindow();

            if (_result)
            {
                MessageBox.Show($"pacient bol úspešne vymazaný spolu s PCR testami.", "Výsledok", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Pacient nebol najdený.", "Výsledok", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void Task7_UpdatePerson(object sender, RoutedEventArgs e)
        {
            if (!database.FileIsOpen)
            {
                MessageBox.Show("Nie je otvorený žiaden súbor.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            (string, string)[] _inputFields = {
                ("ID osoby", "0000000001")
            };

            InputWindow _inputWindow = new(_inputFields);
            _inputWindow.ShowDialog();

            if (!_inputWindow.result)
            {
                return;
            }

            string[] _inputValues = _inputWindow.InputValues;

            var _person = database.Task7_GetPerson(_inputValues[0]);

            if (_person != null)
            {
                (string, string)[] _inputFields2 = {
                ("Krstné meno (max. 15 znakov)", _person.FirstName),
                ("Priezvisko (max. 14 znakov)", _person.LastName),
                ("Dátum narodenia (deň.mesiac.rok)", $"{_person.DateOfBirth:d.M.yyyy}")
            };

                InputWindow _inputWindow2 = new(_inputFields2);
                _inputWindow2.ShowDialog();

                if (!_inputWindow2.result)
                {
                    return;
                }

                string[] _inputValues2 = _inputWindow2.InputValues;
                DateOnly.TryParseExact(_inputValues2[2], "d.M.yyyy", out var _date);

                _person.FirstName = _inputValues2[0];
                _person.LastName = _inputValues2[1];
                _person.DateOfBirth = _date;

                database.Task7_UpdatePerson(_person);

                UpdateWindow();
            }
            else
            {
                MessageBox.Show("Pacient nebol najdený.", "Výsledok", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void Task8_UpdatePCRTest(object sender, RoutedEventArgs e)
        {
            if (!database.FileIsOpen)
            {
                MessageBox.Show("Nie je otvorený žiaden súbor.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            (string, string)[] _inputFields = {
                ("číslo testu", "1")
            };

            InputWindow _inputWindow = new(_inputFields);
            _inputWindow.ShowDialog();

            if (!_inputWindow.result)
            {
                return;
            }

            string[] _inputValues = _inputWindow.InputValues;
            int.TryParse(_inputValues[0], out int _number);

            var _test = database.Task8_GetPCRTest(_number);

            if (_test != null)
            {
                (string, string)[] _inputFields2 = {
                    ("Dátum testu (deň.mesiac.rok)", $"{_test.Date:d.M.yyyy}"),
                    ("Čas testu (hodina:minúta:sekunda)", $"{_test.Time:H:mm:ss}"),
                    ("Výsledok testu je pozitívny? (áno/nie)", _test.ResultDetailDisplay),
                    ("Hodnota testu", $"{_test.ValueDisplay}"),
                    ("Poznámka (max. 11 znakov)", _test.Comment)
                };

                InputWindow _inputWindow2 = new(_inputFields2);
                _inputWindow2.ShowDialog();

                if (!_inputWindow2.result)
                {
                    return;
                }

                string[] _inputValues2 = _inputWindow2.InputValues;
                DateOnly.TryParseExact(_inputValues2[0], "d.M.yyyy", out var _date);
                TimeOnly.TryParseExact(_inputValues2[1], "H:mm:ss", out var _time);
                bool _isPositive = _inputValues2[2].Equals("áno");
                double.TryParse(_inputValues2[3], out double _value);

                _test.Date = _date;
                _test.Time = _time;
                _test.Result = _isPositive;
                _test.Value = _value;
                _test.Comment = _inputValues2[4];

                database.Task8_UpdatePCRTest(_test);

                UpdateWindow();
            }
            else
            {
                MessageBox.Show("PCR test nebol najdený.", "Výsledok", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void ShowAllPersons(object sender, RoutedEventArgs e)
        {
            if (!database.FileIsOpen)
            {
                MessageBox.Show("Nie je otvorený žiaden súbor.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            List<Person_View> _allPersons = database.GetAllPersons();

            PersonsWindow _window = new(_allPersons);
            _window.TextBlock_Persons.Text = "Počet osôb: " + _allPersons.Count;
            _window.ShowDialog();
        }

        private void ShowAllPCRTests(object sender, RoutedEventArgs e)
        {
            if (!database.FileIsOpen)
            {
                MessageBox.Show("Nie je otvorený žiaden súbor.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            List<PCRTest_View> _allTests = database.GetAllPCRTests();

            TestsWindow _window = new(_allTests);
            _window.TextBlock_Tests.Text = "Počet PCR testov: " + _allTests.Count;
            _window.ShowDialog();
        }

        private void TestRandomOperations(object sender, RoutedEventArgs e)
        {

            if (!database.FileIsOpen)
            {
                MessageBox.Show("Nie je otvorený žiaden súbor.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            (string, string)[] _inputFields = {
                ("Počiatočný počet osôb", "1000"),
                ("Počet operácií", "10000")
            };
            InputWindow _inputWindow = new(_inputFields);
            _inputWindow.ShowDialog();

            if (!_inputWindow.result)
            {
                return;
            }

            string[] _inputValues = _inputWindow.InputValues;
            int.TryParse(_inputValues[0], out int _personCount);
            int.TryParse(_inputValues[1], out int _operationCount);

            //DatabaseTester.RunTester(database, _personCount, _operationCount);
            UpdateWindow();
        }

        private void ShowPrimaryFile(object sender, RoutedEventArgs e)
        {
            if (!database.FileIsOpen)
            {
                MessageBox.Show("Nie je otvorený žiaden súbor.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            HeapFileWindow _window = new(database, true);
            _window.ShowDialog();
        }

        private void ShowOverflowFile(object sender, RoutedEventArgs e)
        {
            if (!database.FileIsOpen)
            {
                MessageBox.Show("Nie je otvorený žiaden súbor.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            HeapFileWindow _window = new(database, false);
            _window.ShowDialog();
        }

        private void ShowGroupViews(object sender, RoutedEventArgs e)
        {
            if (!database.FileIsOpen)
            {
                MessageBox.Show("Nie je otvorený žiaden súbor.", "Chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            GroupsViewWindow _window = new GroupsViewWindow(database);
            _window.ShowDialog();
        }

        private void TestsListGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (TestsListGrid.SelectedItem is PCRTest_View _test)
            {
                var _tv = database.Task3_GetPCRTestWithPerson(_test.Number);

                if (_tv == null)
                {
                    return;
                }

                var detailWindow = new TestDetailWindow(_test);
                detailWindow.ShowDialog();
            }
        }

        private void PersonsListGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (PersonsListGrid.SelectedItem is Person_View _person)
            {
                var _pv = database.Task2_GetPersonWithTests(_person.ID);

                if (_pv.Item1 == null)
                {
                    return;
                }

                var detailWindow = new PersonDetailWindow(_pv.Item1, _pv.Item2);
                detailWindow.ShowDialog();
            }
        }
    }
}