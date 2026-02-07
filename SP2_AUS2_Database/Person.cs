using SP2_AUS2_Library;
using System.Text;

namespace SP2_AUS2_Database
{
    public class Person : IRecord<Person>
    {
        private const byte MAX_FIRSTNAME_LENGTH = 15;
        private const byte MAX_LASTNAME_LENGTH = 14;
        public const byte MAX_TESTS = 6;

        private string id = "";
        public string ID
        {
            get => id; private set
            {
                id = (value.Length > 10 ? value.Substring(0, 10) : value).PadLeft(10, '0');
            }
        }

        private string firstName = "";
        public string FirstName
        {
            get => firstName; set
            {
                firstName = value.Length > MAX_FIRSTNAME_LENGTH ? value.Substring(0, MAX_FIRSTNAME_LENGTH) : value;
            }
        }

        private string lastName = "";
        public string LastName
        {
            get => lastName; set
            {
                lastName = value.Length > MAX_LASTNAME_LENGTH ? value.Substring(0, MAX_LASTNAME_LENGTH) : value;
            }
        }

        public DateOnly DateOfBirth { get; set; }

        public int[] Tests { get; set; }
        public int TestCount { get; set; }

        public int ByteSize
        {
            // ID uložené ako long ~ 8B, dátum narodenia ~ 4B, počet platných znakov FirstName a LastName ~ 2B, počet testov ~ 1B
            // dokopy 15B
            // FirstName a LastName znaky po 2B ~ (MAX_FIRSTNAME_LENGTH + MAX_LASTNAME_LENGTH) * 2B, Testy po 4B ~ MAX_TESTS * 4B
            get => 15 + (MAX_FIRSTNAME_LENGTH + MAX_LASTNAME_LENGTH) * 2 + MAX_TESTS * 4;
        }

        public Person() : this(0, "", "", new DateOnly()) { }

        public Person(long iD, string firstName, string lastName, DateOnly dateOfBirth) : this(iD.ToString(), firstName, lastName, dateOfBirth) { }

        public Person(string id, string firstName, string lastName, DateOnly dateOfBirth)
        {
            ID = id;
            FirstName = firstName;
            LastName = lastName;
            DateOfBirth = dateOfBirth;
            Tests = new int[MAX_TESTS];
            TestCount = 0;
        }

        public bool InsertTest(int testNumber)
        {
            if (TestCount >= MAX_TESTS)
            {
                return false;
            }

            Tests[TestCount] = testNumber;
            TestCount++;

            return true;
        }

        public bool RemoveTest(int testNumber)
        {
            for (int i = 0; i < TestCount - 1; i++)
            {
                if (Tests[i] == testNumber)
                {
                    Tests[i] = Tests[TestCount - 1];
                    TestCount--;

                    return true;
                }
            }

            return false;
        }

        public byte[] GetBytes()
        {
            var _bytesArray = new byte[ByteSize];
            int _offset = 0;

            long _idInt = long.Parse(ID);
            byte[] _idBytes = BitConverter.GetBytes(_idInt);
            Array.Copy(_idBytes, _bytesArray, sizeof(long));
            _offset += sizeof(long);

            byte[] _fnBytes = Encoding.Unicode.GetBytes(FirstName);
            _bytesArray[_offset] = (byte)_fnBytes.Length;
            _offset++;
            Array.Copy(_fnBytes, 0, _bytesArray, _offset, _fnBytes.Length);
            _offset += MAX_FIRSTNAME_LENGTH * 2;

            byte[] _lnBytes = Encoding.Unicode.GetBytes(LastName);
            _bytesArray[_offset] = (byte)_lnBytes.Length;
            _offset++;
            Array.Copy(_lnBytes, 0, _bytesArray, _offset, _lnBytes.Length);
            _offset += MAX_LASTNAME_LENGTH * 2;

            byte[] _dateBytes = BitConverter.GetBytes(DateOfBirth.DayNumber);
            Array.Copy(_dateBytes, 0, _bytesArray, _offset, sizeof(int));
            _offset += sizeof(int);

            _bytesArray[_offset] = (byte)TestCount;
            _offset ++;

            for (int i = 0; i < MAX_TESTS; i++)
            {
                byte[] _testBytes = BitConverter.GetBytes(i < TestCount ? Tests[i] : 0);
                Array.Copy(_testBytes, 0, _bytesArray, _offset, sizeof(int));
                _offset += sizeof(int);
            }

            return _bytesArray;
        }

        public static Person FromBytes(byte[] bytes)
        {
            int _offset = 0;

            long _idInt = BitConverter.ToInt64(bytes, _offset);
            string _id = _idInt.ToString();
            _offset += sizeof(long);

            byte _fnValidCount = bytes[_offset];
            _offset++;
            string _firstName = Encoding.Unicode.GetString(bytes, _offset, _fnValidCount);
            _offset += MAX_FIRSTNAME_LENGTH * 2;

            byte _lnValidCount = bytes[_offset];
            _offset++;
            string _lastName = Encoding.Unicode.GetString(bytes, _offset, _lnValidCount);
            _offset += MAX_LASTNAME_LENGTH * 2;

            int _dayNumber = BitConverter.ToInt32(bytes, _offset);
            _offset += sizeof(int);

            Person _person = new(_id, _firstName, _lastName, DateOnly.FromDayNumber(_dayNumber));

            int _testCount = bytes[_offset];
            _offset ++;
            _person.TestCount = _testCount;

            for (int i = 0; i < MAX_TESTS; i++)
            {
                int _testNumber = BitConverter.ToInt32(bytes, _offset);
                _offset += sizeof(int);

                _person.Tests[i] = _testNumber;
            }

            return _person;
        }

        //Všetky not null hodnoty sa musia rovnať
        public bool Equals(Person other)
        {
            return ID == other.ID;
        }

        public override string ToString()
        {
            return $"{ID,-10} {FirstName} {LastName} {DateOfBirth} {TestCount} tests";
        }

        public override int GetHashCode()
        {
            return int.Parse(ID).GetHashCode();
        }
    }
}
