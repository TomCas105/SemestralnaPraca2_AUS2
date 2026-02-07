using SP2_AUS2_Database;
using SP2_AUS2_Tester;
using System;
using System.IO;

internal class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        RunMultiTest();
    }

    private static void RunMultiTest()
    {
        SaveFileDialog _dialog = new()
        {
            Filter = "database files (*.database)|*.database",
            Title = "Otvoriť binárny súbor."
        };

        if (_dialog.ShowDialog() == DialogResult.OK)
        {
            string _filePath = _dialog.FileName;

            int _tests = 100;

            int _testsTotal = 0;
            int _testsPassed = 0;

            if (false)
            {
                for (int i = 0; i < _tests; i++)
                {
                    _testsTotal++;
                    var _path = Path.ChangeExtension(_filePath, null) + "_" + i.ToString() + Path.GetExtension(_filePath);

                    Console.WriteLine($"File {i}: {_path}");
                    Database database = new Database();
                    database.CreateNewDatabase(_path, 1024, 512, 1024, 512);
                    if (DatabaseTester.RunTester(database, 100, 6, true))
                    {
                        _testsPassed++;
                    }
                    database.CloseDatabase();

                    /*
                    if (LinearHashFileTester.RunTester2(1000, _filePath + i, true))
                    {
                        _testsPassed++;
                    }
                    */
                    //HeapTester.RunHeapTester(1000, _filePath +i, true);
                }
                for (int i = 0; i < _tests; i++)
                {
                    _testsTotal++;
                    var _path = Path.ChangeExtension(_filePath, null) + "_" + i.ToString() + Path.GetExtension(_filePath);
                    
                    Console.WriteLine($"File {i}: {_path}");
                    Database database = new Database();
                    database.OpenDatabase(_path);
                    if (DatabaseTester.RunTester(database, 100, 6, false))
                    {
                        _testsPassed++;
                    }
                    database.CloseDatabase();
                    
                    /*
                    if (LinearHashFileTester.RunTester2(1000, _filePath + i, false))
                    {
                        _testsPassed++;
                    }
                    */
                    //HeapTester.RunHeapTester(1000, _filePath +i, false);
                }
                Console.WriteLine($"TESTS PASSED: {_testsPassed} / {_testsTotal}");
            }
            else
            {
                int i = 0;

                while (i < _tests)
                {
                    _testsTotal++;
                    if (LinearHashFileTester.RunTester2(1000, _filePath + i, true))
                    {
                        _testsPassed++;
                    }
                    else
                    {
                        break;
                    }

                    Console.WriteLine($"TESTS PASSED: {_testsPassed} / {_tests * 2}");

                    _testsTotal++;
                    if (LinearHashFileTester.RunTester2(1000, _filePath + i, false))
                    {
                        _testsPassed++;
                    }
                    else
                    {
                        break;
                    }

                    Console.WriteLine($"TESTS PASSED: {_testsPassed} / {_tests * 2}");

                    i++;
                }
            }
        }
    }
}