using SP2_AUS2_Database.Views;
using SP2_AUS2_Library;
using static System.Net.Mime.MediaTypeNames;

namespace SP2_AUS2_Database
{
    public class Database
    {
        public LinearHashFile<Person>? personHashFile;
        public LinearHashFile<PCRTest>? pcrTestHashFile;

        public string path;

        public int PersonIDCounter { get; set; }
        public int PCRTestIDCounter { get; set; }

        public bool FileIsOpen { get => personHashFile != null && pcrTestHashFile != null; }

        public Database()
        {
            PersonIDCounter = 1;
            PCRTestIDCounter = 1;
            path = "";
        }

        public void GenerateData(int personCount, int testCount)
        {
            if (personHashFile == null)
            {
                return;
            }

            if (pcrTestHashFile == null)
            {
                return;
            }

            DatabaseTools.FillDatabase(this, personCount, testCount);
        }

        public void ClearAllData()
        {
            if (personHashFile == null)
            {
                return;
            }

            PersonIDCounter = 1;

            personHashFile.Clear();

            if (pcrTestHashFile == null)
            {
                return;
            }

            PCRTestIDCounter = 1;

            pcrTestHashFile.Clear();
        }

        public bool Task1_InsertPCRTest(string personId, DateOnly date, TimeOnly time, bool result, double value, string comment)
        {
            if (personHashFile == null)
            {
                return false;
            }

            if (pcrTestHashFile == null)
            {
                return false;
            }

            string _personId = personId.PadLeft(10, '0').Substring(0, 10);

            Person _probe = new(_personId, "", "", default);

            var _person = personHashFile.Get(_probe);

            if (_person == null)
            {
                return false;
            }

            if (_person.TestCount >= Person.MAX_TESTS)
            {
                return false;
            }


            if (_person.InsertTest(PCRTestIDCounter))
            {
                personHashFile.Overwrite(_person);
                pcrTestHashFile.Insert(new(PCRTestIDCounter, _person.ID, date, time, result, value, comment));
                PCRTestIDCounter++;
            }

            return true;
        }

        public (Person_View?, List<PCRTest_View>) Task2_GetPersonWithTests(string personId)
        {
            if (personHashFile == null)
            {
                return (null, new());
            }

            if (pcrTestHashFile == null)
            {
                return (null, new());
            }

            Person _probe = new(personId, "", "", default);

            var _person = personHashFile.Get(_probe);

            if (_person == null)
            {
                return (null, new());
            }

            List<PCRTest_View> _tests = new();

            for (int i = 0; i < _person.TestCount; i++)
            {
                PCRTest _testProbe = new(_person.Tests[i], "", default, default, false, 0.0, "");

                var _test = pcrTestHashFile.Get(_testProbe);

                if (_test != null)
                {
                    _tests.Add(new(_test));
                }
            }

            return (new(_person), _tests);
        }

        public PCRTest_View? Task3_GetPCRTestWithPerson(int testNumber)
        {
            if (pcrTestHashFile == null)
            {
                return null;
            }

            if (personHashFile == null)
            {
                return null;
            }

            PCRTest _probe = new(testNumber, "", default, default, false, 0.0, "");

            var _test = pcrTestHashFile.Get(_probe);

            if (_test == null)
            {
                return null;
            }

            Person _personProbe = new(int.Parse(_test.PersonID), "", "", default);

            var _person = personHashFile.Get(_personProbe);

            if (_person == null)
            {
                return null;
            }

            PCRTest_View pcrTest_View = new(_test);
            pcrTest_View.Person = new Person_View(_person);

            return pcrTest_View;
        }

        public bool Task4_InsertPerson(string firstName, string lastName, DateOnly date)
        {
            if (personHashFile == null)
            {
                return false;
            }

            personHashFile.Insert(new(PersonIDCounter++, firstName, lastName, date));

            return true;
        }

        public bool Task5_DeletePCRTest(int testNumber)
        {
            if (pcrTestHashFile == null)
            {
                return false;
            }

            PCRTest _probe = new(testNumber, "", default, default, false, 0.0, "");

            if (pcrTestHashFile.Delete(_probe, out _))
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        public bool Task6_DeletePerson(string personId)
        {
            if (personHashFile == null)
            {
                return false;
            }

            if (pcrTestHashFile == null)
            {
                return false;
            }

            Person _probe = new(personId, "", "", default);

            if (personHashFile.Delete(_probe, out var person) && person != null)
            {
                for (int i = 0; i < person.TestCount; i++)
                {
                    PCRTest _testProbe = new(person.Tests[i], "", default, default, false, 0.0, "");

                    pcrTestHashFile.Delete(_testProbe, out _);
                }

                return true;
            }

            return false;
        }

        public Person_View? Task7_GetPerson(string personId)
        {
            if (personHashFile == null)
            {
                return null;
            }

            Person _probe = new(personId, "", "", default);

            var _person = personHashFile.Get(_probe);

            if (_person != null)
            {
                return new(_person);
            }

            return null;
        }

        public void Task7_UpdatePerson(Person_View person)
        {
            if (personHashFile == null)
            {
                return;
            }

            Person _person = new(person.ID, person.FirstName, person.LastName, person.DateOfBirth);

            personHashFile.Overwrite(_person);
        }

        public PCRTest_View? Task8_GetPCRTest(int testNumber)
        {
            if (pcrTestHashFile == null)
            {
                return null;
            }

            PCRTest _probe = new(testNumber, "", default, default, false, 0.0, "");

            var _test = pcrTestHashFile.Get(_probe);

            if (_test != null)
            {
                return new(_test);
            }

            return null;
        }

        public void Task8_UpdatePCRTest(PCRTest_View pcrTest)
        {
            if (pcrTestHashFile == null)
            {
                return;
            }

            PCRTest _test = new(pcrTest.Number, pcrTest.PersonID, pcrTest.Date, pcrTest.Time, pcrTest.Result, pcrTest.Value, pcrTest.Comment);

            pcrTestHashFile.Overwrite(_test);
        }

        public bool InsertPerson(Person person)
        {
            if (personHashFile == null)
            {
                return false;
            }

            personHashFile.Insert(person);

            return true;
        }

        public bool InsertTest(PCRTest test)
        {
            if (personHashFile == null)
            {
                return false;
            }

            if (pcrTestHashFile == null)
            {
                return false;
            }

            Person _probe = new(test.PersonID, "", "", default);

            var _person = personHashFile.Get(_probe);

            if (_person == null)
            {
                return false;
            }

            if (_person.InsertTest(test.Number))
            {
                personHashFile.Overwrite(_person);
                pcrTestHashFile.Insert(test);

                return true;
            }

            return false;
        }

        public List<Person_View> GetAllPersons()
        {
            var _list = new List<Person_View>();

            if (personHashFile == null)
            {
                return _list;
            }

            _list = personHashFile.Test_GetAll().Select(p => new Person_View(p)).ToList();

            return _list;
        }

        public List<PCRTest_View> GetAllPCRTests()
        {
            var _list = new List<PCRTest_View>();

            if (pcrTestHashFile == null)
            {
                return _list;
            }

            _list = pcrTestHashFile.Test_GetAll().Select(p =>
            {
                var _pv = new PCRTest_View(p);
                var _person = personHashFile?.Get(new(p.PersonID, "", "", default));
                _pv.Person = _person != null ? new(_person) : null;
                return _pv;
            }
            ).ToList();

            return _list;
        }

        public bool CreateNewDatabase(string path, int personBlockSize, int personOverflowBlockSize, int pcrTestBlockSize, int pctTestOverflowBlockSize)
        {
            CloseDatabase();

            if (File.Exists(path))
            {
                return false;
            }

            this.path = Path.ChangeExtension(path, null);

            personHashFile = new(this.path + "_person", personBlockSize, personOverflowBlockSize);
            pcrTestHashFile = new(this.path + "_test", pcrTestBlockSize, pctTestOverflowBlockSize);

            WriteHeader();

            return true;
        }

        public bool OpenDatabase(string path)
        {
            CloseDatabase();

            if (!File.Exists(path))
            {
                throw new Exception($"File not found {path}");
                return false;
            }

            this.path = Path.ChangeExtension(path, null);

            ReadHeader();

            personHashFile = LinearHashFile<Person>.LoadFrom(this.path + "_person");
            pcrTestHashFile = LinearHashFile<PCRTest>.LoadFrom(this.path + "_test");

            return true;
        }

        public void CloseDatabase()
        {
            if (!string.IsNullOrEmpty(path))
            {
                WriteHeader();
            }

            PersonIDCounter = 1;
            PCRTestIDCounter = 1;
            path = "";

            if (personHashFile != null)
            {
                personHashFile.Close();
                personHashFile = null;
            }

            if (pcrTestHashFile != null)
            {
                pcrTestHashFile.Close();
                pcrTestHashFile = null;
            }
        }

        public List<Group_View> GetGroupViews(bool allocatedOnly = false)
        {
            var _groupViews = new List<Group_View>();

            if (personHashFile == null)
            {
                return _groupViews;
            }

            int _blockCount = allocatedOnly ? personHashFile.AllocatedMainBlocks : personHashFile.mainFile.BlockCount;

            for (int i = 0; i < _blockCount; i++)
            {
                var _groupView = personHashFile.GetGroupView(i);
                if (_groupView != null)
                {
                    if (personHashFile.SplitPointer == i)
                    {
                        _groupView.HasSplitPointer = true;
                    }

                    _groupViews.Add(new(_groupView));
                }
            }
            return _groupViews;
        }

        public Group_View? GetGroupView(int index)
        {
            if (personHashFile == null)
            {
                return null;
            }

            var _groupView = personHashFile.GetGroupView(index);

            if (_groupView == null)
            {
                return null;
            }

            return new(_groupView);
        }

        public Block_View[]? GetHeapFileBlocks(bool mainFile = true)
        {
            if (personHashFile == null)
            {
                return null;
            }

            Block_View<Person>[] _list;
            if (mainFile)
            {
                _list = personHashFile.mainFile.GetBlockViews();
            }
            else
            {
                _list = personHashFile.overflowFile.GetBlockViews();
            }

            Block_View[] _newList = new Block_View[_list.Length];

            for (int i = 0; i < _list.Length; i++)
            {
                _newList[i] = new Block_View(_list[i]);
            }

            return _newList;

        }

        public int GetHeapFileBlockSize(bool personFile, bool mainFile = true)
        {
            if (personFile)
            {
                if (personHashFile == null)
                {
                    return 0;
                }

                if (mainFile)
                {
                    return personHashFile.mainFile.BlockSize;
                }
                else
                {
                    return personHashFile.overflowFile.BlockSize;
                }
            }
            else
            {
                if (pcrTestHashFile == null)
                {
                    return 0;
                }

                if (mainFile)
                {
                    return pcrTestHashFile.mainFile.BlockSize;
                }
                else
                {
                    return pcrTestHashFile.overflowFile.BlockSize;
                }
            }
        }

        public int GetHeapFileBlockCount(bool personFile, bool mainFile = true)
        {
            if (personFile)
            {
                if (personHashFile == null)
                {
                    return 0;
                }

                if (mainFile)
                {
                    return personHashFile.mainFile.BlockCount;
                }
                else
                {
                    return personHashFile.overflowFile.BlockCount;
                }
            }
            else
            {
                if (pcrTestHashFile == null)
                {
                    return 0;
                }

                if (mainFile)
                {
                    return pcrTestHashFile.mainFile.BlockCount;
                }
                else
                {
                    return pcrTestHashFile.overflowFile.BlockCount;
                }
            }
        }

        public int GetHeapFileBlockingFactor(bool personFile, bool mainFile = true)
        {
            if (personFile)
            {
                if (personHashFile == null)
                {
                    return 0;
                }

                if (mainFile)
                {
                    return personHashFile.mainFile.BlockingFactor;
                }
                else
                {
                    return personHashFile.overflowFile.BlockingFactor;
                }
            }
            else
            {
                if (pcrTestHashFile == null)
                {
                    return 0;
                }

                if (mainFile)
                {
                    return pcrTestHashFile.mainFile.BlockingFactor;
                }
                else
                {
                    return pcrTestHashFile.overflowFile.BlockingFactor;
                }
            }
        }

        public int GetHeapFileRecordSize(bool personFile, bool mainFile = true)
        {
            if (personFile)
            {
                if (personHashFile == null)
                {
                    return 0;
                }

                if (mainFile)
                {
                    return personHashFile.mainFile.RecordSize;
                }
                else
                {
                    return personHashFile.overflowFile.RecordSize;
                }
            }
            else
            {
                if (pcrTestHashFile == null)
                {
                    return 0;
                }

                if (mainFile)
                {
                    return pcrTestHashFile.mainFile.RecordSize;
                }
                else
                {
                    return pcrTestHashFile.overflowFile.RecordSize;
                }
            }
        }

        public long GetHeapFileSize(bool personFile, bool mainFile = true)
        {
            if (personFile)
            {
                if (personHashFile == null)
                {
                    return 0;
                }

                if (mainFile)
                {
                    return personHashFile.mainFile.ByteSize;
                }
                else
                {
                    return personHashFile.overflowFile.ByteSize;
                }
            }
            else
            {
                if (pcrTestHashFile == null)
                {
                    return 0;
                }

                if (mainFile)
                {
                    return pcrTestHashFile.mainFile.ByteSize;
                }
                else
                {
                    return pcrTestHashFile.overflowFile.ByteSize;
                }
            }
        }

        public List<int> GetHeapFileEmptyBlocks(bool personFile, bool mainFile = true)
        {
            if (personFile)
            {
                if (personHashFile == null)
                {
                    return new();
                }

                if (mainFile)
                {
                    return personHashFile.mainFile.EmptyBlocks;
                }
                else
                {
                    return personHashFile.overflowFile.EmptyBlocks;
                }
            }
            else
            {
                if (pcrTestHashFile == null)
                {
                    return new();
                }

                if (mainFile)
                {
                    return pcrTestHashFile.mainFile.EmptyBlocks;
                }
                else
                {
                    return pcrTestHashFile.overflowFile.EmptyBlocks;
                }
            }
        }

        public List<int> GetHeapFilePartiallyEmptyBlocks(bool personFile, bool mainFile = true)
        {
            if (personFile)
            {
                if (personHashFile == null)
                {
                    return new();
                }

                if (mainFile)
                {
                    return personHashFile.mainFile.PartiallyEmptyBlocks;
                }
                else
                {
                    return personHashFile.overflowFile.PartiallyEmptyBlocks;
                }
            }
            else
            {
                if (pcrTestHashFile == null)
                {
                    return new();
                }

                if (mainFile)
                {
                    return pcrTestHashFile.mainFile.PartiallyEmptyBlocks;
                }
                else
                {
                    return pcrTestHashFile.overflowFile.PartiallyEmptyBlocks;
                }
            }
        }

        public int GetSplitPointer(bool personFile)
        {
            if (personFile)
            {
                if (personHashFile == null)
                {
                    return 0;
                }

                return personHashFile.SplitPointer;
            }
            else
            {
                if (pcrTestHashFile == null)
                {
                    return 0;
                }

                return pcrTestHashFile.SplitPointer;
            }
        }

        private void WriteHeader()
        {
            if (!FileIsOpen)
            {
                return;
            }

            File.WriteAllText(path + ".database", $"{PersonIDCounter},{PCRTestIDCounter}");
        }

        private void ReadHeader()
        {
            if (!File.Exists(path + ".database"))
            {
                return;
            }

            var content = File.ReadAllText(path + ".database");

            var parts = content.Split(',');

            if (parts.Length != 2)
            {
                return;
            }

            PersonIDCounter = int.Parse(parts[0]);
            PCRTestIDCounter = int.Parse(parts[1]);
        }
    }
}
