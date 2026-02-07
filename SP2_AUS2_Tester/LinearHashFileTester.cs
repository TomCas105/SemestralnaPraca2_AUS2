using SP2_AUS2_Database;
using SP2_AUS2_Library;
using System.IO;

namespace SP2_AUS2_Tester
{
    public class LinearHashFileTester
    {
        private static Random rnd = Random.Shared;

        public static void RunTester(int recordCount, string path, bool init)
        {
            var _hashFile = init ? new LinearHashFile<PCRTest>(path, 1024, 256)
                             : LinearHashFile<PCRTest>.LoadFrom(path);

            var _records = new List<PCRTest>();

            if (init)
            {
                // INSERT PHASE
                for (int i = 1; i <= recordCount; i++)
                {
                    var date = DateOnly.FromDateTime(DateTime.Today.AddDays(-rnd.Next(0, 3650)));
                    var time = new TimeOnly(rnd.Next(0, 24), rnd.Next(0, 60), rnd.Next(0, 60));
                    bool result = rnd.Next(0, 2) == 1;
                    double value = rnd.NextDouble() * 50.0;
                    string personId = rnd.Next(1, 999999999).ToString();
                    string comment = $"CMT{i}";

                    var test = new PCRTest(Random.Shared.Next(), personId, date, time, result, value, comment);

                    _hashFile.Insert(test);
                    _records.Add(test);
                }

                Console.WriteLine($"\nInsert complete, records: {_hashFile.Test_GetAll().Count} / {recordCount}");
            }
            else
            {
                _records = _hashFile.Test_GetAll();
                recordCount = _records.Count;

                Console.WriteLine($"\nLoaded {_records.Count} PCRTest records from file.");
            }

            // DUPLICATE CHECK
            Dictionary<int, int> dupeCounts = new();

            foreach (var r in _records)
            {
                if (!dupeCounts.ContainsKey(r.Number))
                    dupeCounts[r.Number] = 0;

                dupeCounts[r.Number]++;
            }

            Console.WriteLine("\nDuplicate Number values:");
            foreach (var kvp in dupeCounts)
                if (kvp.Value > 1)
                    Console.WriteLine($"PCRTest Number={kvp.Key}, Count={kvp.Value}");

            Console.WriteLine($"Primary blocks:   {_hashFile.mainFile.BlockCount}");
            Console.WriteLine($"Overflow blocks:  {_hashFile.overflowFile.BlockCount}");
            Console.WriteLine($"Split pointer:    {_hashFile.SplitPointer}");

            // RELOAD
            _records = _hashFile.Test_GetAll();
            recordCount = _records.Count;

            Console.WriteLine($"\nReloaded {_records.Count} PCRTests.");

            _hashFile.Close();
            _hashFile = LinearHashFile<PCRTest>.LoadFrom(path);
            Console.WriteLine($"\nLinearHashFile reopened file. Number of records: {_hashFile.Test_GetAll().Count}");

            // GET ALL
            int found = 0;
            foreach (var r in _records)
                if (_hashFile.Get(r) != null)
                    found++;

            Console.WriteLine($"\nFound {found} / {recordCount} inserted records.");

            // DELETE HALF
            _hashFile.Close();
            _hashFile = LinearHashFile<PCRTest>.LoadFrom(path);

            List<PCRTest> toDelete = new();
            for (int i = 0; i < _records.Count; i += 2)
                toDelete.Add(_records[i]);

            foreach (var r in toDelete)
                _hashFile.Delete(r, out _);

            Console.WriteLine($"\nDeleted {toDelete.Count} records.");

            // VERIFY DELETE
            _hashFile.Close();
            _hashFile = LinearHashFile<PCRTest>.LoadFrom(path);

            found = 0;
            foreach (var r in toDelete)
                if (_hashFile.Get(r) != null)
                    found++;

            Console.WriteLine($"\nFound {found} deleted records (expected 0).");

            // VERIFY REMAINING
            _hashFile.Close();
            _hashFile = LinearHashFile<PCRTest>.LoadFrom(path);

            found = 0;
            foreach (var r in _records)
                if (_hashFile.Get(r) != null)
                    found++;

            Console.WriteLine($"\nFound {found} remaining records (expected {recordCount - toDelete.Count}).");

            // OVERWRITE ALL REMAINING
            _hashFile.Close();
            _hashFile = LinearHashFile<PCRTest>.LoadFrom(path);

            var toOverwrite = _hashFile.Test_GetAll();
            int overwritten = 0;

            foreach (var r in toOverwrite)
            {
                r.Comment += "_UPD";
                if (_hashFile.Overwrite(r))
                    overwritten++;
            }

            Console.WriteLine($"\nOverwrite complete: {overwritten} / {toOverwrite.Count}");

            // VERIFY OVERWRITE
            _hashFile.Close();
            _hashFile = LinearHashFile<PCRTest>.LoadFrom(path);

            found = 0;
            foreach (var r in toOverwrite)
                if (_hashFile.Get(r) != null)
                    found++;

            Console.WriteLine($"\nFound {found} overwritten records.");

            // FINAL REPORT
            Console.WriteLine($"\nFinal count in file: {_hashFile.Test_GetAll().Count}");
            Console.WriteLine($"Primary blocks:   {_hashFile.mainFile.BlockCount}");
            Console.WriteLine($"Overflow blocks:  {_hashFile.overflowFile.BlockCount}");
            Console.WriteLine($"Split pointer:    {_hashFile.SplitPointer}");

            _hashFile.Test_PrintGroups();

            _hashFile.Close();
        }

        public static bool RunTester2(int personCount, string path, bool init)
        {
            SP2_Debugger.Restart();

            var _hashFile = init ? new LinearHashFile<Person>(path, 1024, 256) : LinearHashFile<Person>.LoadFrom(path);
            var _people = new List<Person>();

            if (init)
            {

                // INSERT
                for (int i = 1; i <= personCount; i++)
                {
                    var _date = DateOnly.FromDateTime(DateTime.Today);
                    _date = _date.AddDays(-rnd.Next(365 * 10, 365 * 60));
                    var _person = new Person(Random.Shared.Next(), $"FN{i}", $"LN{i}", _date);
                    for (int j = 0; j < Person.MAX_TESTS; j++)
                    {
                        _person.InsertTest(rnd.Next() % 100_000);
                    }
                    _hashFile.Insert(_person);
                    _people.Add(_person);
                }
                SP2_Debugger.PrintLine($"\nInsert complete, number of records in LinearHashFile: {_hashFile.Test_GetAll().Count} / {personCount} inserted");
            }
            else
            {
                _people = _hashFile.Test_GetAll();
                personCount = _people.Count;
                SP2_Debugger.PrintLine($"\nLoaded {_people.Count} people from existing LinearHashFile.");
            }

            // Write duplicates
            Dictionary<Person, int> _dupeCounts = new();
            foreach (var p in _people)
            {
                if (_dupeCounts.ContainsKey(p))
                {
                    _dupeCounts[p]++;
                }
                else
                {
                    _dupeCounts[p] = 1;
                }
            }

            SP2_Debugger.PrintLine($"\nDuplicate counts in loaded LinearHashFile:");
            foreach (var kvp in _dupeCounts)
            {
                if (kvp.Value > 1)
                {
                    SP2_Debugger.PrintLine($"Person ID: {kvp.Key.ID}, Count: {kvp.Value}");
                }
            }

            SP2_Debugger.PrintLine($"Primary block count: {_hashFile.mainFile.BlockCount}");
            SP2_Debugger.PrintLine($"Primary blocking factor: {_hashFile.mainFile.BlockingFactor}");
            SP2_Debugger.PrintLine($"Overflow block count: {_hashFile.overflowFile.BlockCount}");
            SP2_Debugger.PrintLine($"Overflow blocking factor: {_hashFile.overflowFile.BlockingFactor}");
            SP2_Debugger.PrintLine($"Split Pointer: {_hashFile.SplitPointer}");

            _people = _hashFile.Test_GetAll();
            personCount = _people.Count;
            SP2_Debugger.PrintLine($"\nLoaded {_people.Count} people from existing LinearHashFile.");


            // CLOSE AND REOPEN HASH FILE
            _hashFile.Close();
            _hashFile = LinearHashFile<Person>.LoadFrom(path);
            SP2_Debugger.PrintLine($"\nLinearHashFile reopened file. Number of records: {_hashFile.Test_GetAll().Count} ({_hashFile.mainFile.TotalRecords + _hashFile.overflowFile.TotalRecords})");

            int _found = 0;

            // GET ALL
            foreach (var p in _people)
            {
                var _result = _hashFile.Get(p);

                if (_result != null)
                {
                    _found++;
                }
            }

            SP2_Debugger.PrintLine($"\nGet complete, number of INSERTED records found in LinearHashFile: {_found} / {personCount} inserted");

            // CLOSE AND REOPEN HASH FILE
            _hashFile.Close();
            _hashFile = LinearHashFile<Person>.LoadFrom(path);
            SP2_Debugger.PrintLine($"\nLinearHashFile reopened file. Number of records: {_hashFile.Test_GetAll().Count} ({_hashFile.mainFile.TotalRecords + _hashFile.overflowFile.TotalRecords})");

            List<Person> _toDelete = new();

            for (int i = 0; i < _people.Count; i += 2)
            {
                _toDelete.Add(_people[i]);
            }

            // DELETE
            for (int i = 0; i < _toDelete.Count; i++)
            {
                _hashFile.Delete(_toDelete[i], out _);
            }
            SP2_Debugger.PrintLine($"\nDelete complete, number of records deleted from LinearHashFile: {_toDelete.Count} / {personCount} inserted");

            // CLOSE AND REOPEN HASH FILE
            _hashFile.Close();
            _hashFile = LinearHashFile<Person>.LoadFrom(path);
            SP2_Debugger.PrintLine($"\nLinearHashFile reopened file. Number of records: {_hashFile.Test_GetAll().Count} ({_hashFile.mainFile.TotalRecords + _hashFile.overflowFile.TotalRecords})");

            _found = 0;

            // GET DELETED
            foreach (var p in _toDelete)
            {
                try
                {
                    var _result = _hashFile.Get(p); // vyhodí výnimku ak hľadá osobu mimo rozsah blokov

                    if (_result != null)
                    {
                        _found++;
                    }
                }
                catch { }
            }
            SP2_Debugger.PrintLine($"\nGet complete, number of DELETED records found in LinearHashFile: {_found} / {0} expected");

            // CLOSE AND REOPEN HASH FILE
            _hashFile.Close();
            _hashFile = LinearHashFile<Person>.LoadFrom(path);
            SP2_Debugger.PrintLine($"\nLinearHashFile reopened file. Number of records: {_hashFile.Test_GetAll().Count} ({_hashFile.mainFile.TotalRecords + _hashFile.overflowFile.TotalRecords})");

            _found = 0;

            // GET ALL
            foreach (var p in _people)
            {
                var _result = _hashFile.Get(p);

                if (_result != null)
                {
                    _found++;
                }
            }

            SP2_Debugger.PrintLine($"\nGet complete, number of ALL records found in LinearHashFile: {_found} / {personCount - _toDelete.Count} expected");

            // CLOSE AND REOPEN HASH FILE
            _hashFile.Close();
            _hashFile = LinearHashFile<Person>.LoadFrom(path);
            SP2_Debugger.PrintLine($"\nLinearHashFile reopened file. Number of records: {_hashFile.Test_GetAll().Count} ({_hashFile.mainFile.TotalRecords + _hashFile.overflowFile.TotalRecords})");

            // OVERWRITE
            List<Person> _toOverwrite = _hashFile.Test_GetAll();
            int _overWritten = 0;
            foreach (var p in _toOverwrite)
            {
                p.FirstName += "_UPDATED";
                p.LastName += "_UPDATED";

                if (_hashFile.Overwrite(p))
                {
                    _overWritten++;
                }
            }

            SP2_Debugger.PrintLine($"\nOverwrite complete, number of records overwritten in LinearHashFile: {_overWritten} / {_toOverwrite.Count} expected");

            // CLOSE AND REOPEN HASH FILE
            _hashFile.Close();
            _hashFile = LinearHashFile<Person>.LoadFrom(path);
            SP2_Debugger.PrintLine($"\nLinearHashFile reopened file. Number of records: {_hashFile.Test_GetAll().Count} ({_hashFile.mainFile.TotalRecords + _hashFile.overflowFile.TotalRecords})");

            _found = 0;

            // GET OVERWRITTEN
            foreach (var p in _toOverwrite)
            {
                var _result = _hashFile.Get(p);

                if (_result != null)
                {
                    _found++;
                }
            }

            // CLOSE AND REOPEN HASH FILE
            _hashFile.Close();
            _hashFile = LinearHashFile<Person>.LoadFrom(path);
            SP2_Debugger.PrintLine($"\nLinearHashFile reopened file. Number of records: {_hashFile.Test_GetAll().Count} ({_hashFile.mainFile.TotalRecords + _hashFile.overflowFile.TotalRecords})");

            SP2_Debugger.PrintLine($"\nGet complete, number of OVERWRITTEN records found in LinearHashFile: {_found} / {personCount - _toDelete.Count} expected");

            _found = 0;

            // GET ALL
            foreach (var p in _people)
            {
                var _result = _hashFile.Get(p);

                if (_result != null)
                {
                    _found++;
                }
            }

            SP2_Debugger.PrintLine($"\nGet complete, number of ALL records found in LinearHashFile: {_found} / {personCount - _toDelete.Count} expected");

            // CLOSE AND REOPEN HASH FILE
            _hashFile.Close();
            _hashFile = LinearHashFile<Person>.LoadFrom(path);
            SP2_Debugger.PrintLine($"\nLinearHashFile reopened file. Number of records: {_hashFile.Test_GetAll().Count} ({_hashFile.mainFile.TotalRecords + _hashFile.overflowFile.TotalRecords})");

            _found = 0;

            // GET ALL TEST COUNT

            foreach (var p in _people)
            {
                var _result = _hashFile.Get(p);

                if (_result != null && _result.TestCount == Person.MAX_TESTS)
                {
                    _found++;
                }
            }

            SP2_Debugger.PrintLine($"\nGet complete, number of records with FULL TESTS found in LinearHashFile: {_found} / {personCount - _toDelete.Count} expected");

            // CLOSE AND REOPEN HASH FILE
            _hashFile.Close();
            _hashFile = LinearHashFile<Person>.LoadFrom(path);
            int _numberOfRecords = _hashFile.Test_GetAll().Count;
            SP2_Debugger.PrintLine($"\nLinearHashFile reopened file. Number of records: {_numberOfRecords} ({_hashFile.mainFile.TotalRecords + _hashFile.overflowFile.TotalRecords})");
            SP2_Debugger.PrintLine();
            SP2_Debugger.PrintLine($"\nTest complete, number of records in LinearHashFile: {_numberOfRecords} / {personCount - _toDelete.Count} expected");
            SP2_Debugger.PrintLine($"Primary block count: {_hashFile.mainFile.BlockCount}");
            SP2_Debugger.PrintLine($"Primary blocking factor: {_hashFile.mainFile.BlockingFactor}");
            SP2_Debugger.PrintLine($"Overflow block count: {_hashFile.overflowFile.BlockCount}");
            SP2_Debugger.PrintLine($"Overflow blocking factor: {_hashFile.overflowFile.BlockingFactor}");
            SP2_Debugger.PrintLine($"Split Pointer: {_hashFile.SplitPointer}");

            //_hashFile.Test_PrintGroups();

            _hashFile.Close();

            var _testResult = _numberOfRecords == personCount - _toDelete.Count;

            if (!_testResult)
            {
                SP2_Debugger.PrintLogs();
            }

            return _testResult;
        }
    }
}