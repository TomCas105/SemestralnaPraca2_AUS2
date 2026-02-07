using SP2_AUS2_Library;
using System.Text;

namespace SP2_AUS2_Database
{
    public class PCRTest : IRecord<PCRTest>
    {
        private const byte MAX_COMMENT_LENGTH = 11;

        public int Number { get; private set; }

        private string personId = "";
        public string PersonID
        {
            get => personId; private set
            {
                personId = (value.Length > 10 ? value.Substring(0, 10) : value).PadLeft(10, '0');
            }
        }

        public DateOnly Date { get; set; }

        public TimeOnly Time { get; set; }

        public bool Result { get; set; } //uložené spolu s Value, ak je Result false, Value bude uložené ako záporná hodnota

        public double Value { get; set; } //uložené ako int => Value*100 pre presnosť na 2 desatinné miesta

        private string comment = "";
        public string Comment
        {
            get => comment; set
            {
                comment = value.Length > MAX_COMMENT_LENGTH ? value.Substring(0, MAX_COMMENT_LENGTH) : value;
            }
        }

        public int ByteSize
        {
            // Number ~ 4B, PersonID ako long ~ 8B, Date ~ 4B, Time ~ 8B, Value ~ 4B, Result ~ 1B, Comment ~ 22B, počet platných znakov Comment ~ 1B
            // dokopy 30B
            get => 30 + MAX_COMMENT_LENGTH * 2;
        }

        public PCRTest()
        {
            Number = -1;
            PersonID = "";
            Date = DateOnly.MinValue;
            Time = TimeOnly.MinValue;
            Result = false;
            Value = 0.0;
            Comment = "";
        }

        public PCRTest(int number, string personID, DateOnly date, TimeOnly time, bool result, double value, string comment)
        {
            Number = number;
            PersonID = personID;
            Date = date;
            Time = time;
            Result = result;
            Value = value;
            Comment = comment;
        }

        public byte[] GetBytes()
        {
            var _bytesArray = new byte[ByteSize];
            int _offset = 0;

            byte[] _numBytes = BitConverter.GetBytes(Number);
            Array.Copy(_numBytes, 0, _bytesArray, _offset, sizeof(int));
            _offset += sizeof(int);

            long _idInt = long.Parse(PersonID);
            byte[] _idBytes = BitConverter.GetBytes(_idInt);
            Array.Copy(_idBytes, 0, _bytesArray, _offset, sizeof(long));
            _offset += sizeof(long);

            byte[] _dateBytes = BitConverter.GetBytes(Date.DayNumber);
            Array.Copy(_dateBytes, 0, _bytesArray, _offset, sizeof(int));
            _offset += sizeof(int);

            byte[] _timeBytes = BitConverter.GetBytes(Time.Ticks);
            Array.Copy(_timeBytes, 0, _bytesArray, _offset, sizeof(long));
            _offset += sizeof(long);

            _bytesArray[_offset] = (byte)(Result ? 1 : 0);
            _offset++;

            int _value = (int)(Value * 100);
            byte[] _valBytes = BitConverter.GetBytes(_value);
            Array.Copy(_valBytes, 0, _bytesArray, _offset, sizeof(int));
            _offset += sizeof(int);

            byte[] _comBytes = Encoding.Unicode.GetBytes(Comment);
            _bytesArray[_offset] = (byte)_comBytes.Length;
            _offset++;
            Array.Copy(_comBytes, 0, _bytesArray, _offset, _comBytes.Length);
            _offset += MAX_COMMENT_LENGTH * 2;

            return _bytesArray;
        }

        public static PCRTest FromBytes(byte[] bytes)
        {
            int _offset = 0;

            int _number = BitConverter.ToInt32(bytes, _offset);
            _offset += sizeof(int);

            long _idInt = BitConverter.ToInt64(bytes, _offset);
            string _id = _idInt.ToString();
            _offset += sizeof(long);

            int _dayNumber = BitConverter.ToInt32(bytes, _offset);
            _offset += sizeof(int);

            long _timeTicks = BitConverter.ToInt64(bytes, _offset);
            _offset += sizeof(long);

            bool _result = bytes[_offset] == 1;
            _offset++;

            double _value = BitConverter.ToInt32(bytes, _offset) / 100.0;
            _offset += sizeof(int);

            byte _comValidCount = bytes[_offset];
            _offset++;
            string _comment = Encoding.Unicode.GetString(bytes, _offset, _comValidCount);
            _offset += MAX_COMMENT_LENGTH * 2;

            var _date = DateOnly.FromDayNumber(_dayNumber);
            var _time = new TimeOnly(_timeTicks);

            return new PCRTest(_number, _id, _date, _time, _result, _value, _comment);
        }

        //Všetky not null hodnoty sa musia rovnať
        public bool Equals(PCRTest other)
        {
            return Number == other.Number;
        }

        public override string ToString()
        {
            return $"{Number}";// {PersonID,-10} {Date} {Time} {Result} {Value:f2}";
        }

        public override int GetHashCode()
        {
            return Number.GetHashCode();
        }
    }
}
