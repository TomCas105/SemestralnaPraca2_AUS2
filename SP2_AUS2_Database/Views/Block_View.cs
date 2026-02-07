namespace SP2_AUS2_Database.Views
{
    public class Block_View
    {
        public int BlockIndex { get; private set; }
        public Person_View[] Records { get; private set; }
        public int NextPtr { get; private set; }
        public int ValidCount { get; private set; }
        public int GroupValidCount { get; private set; }
        public int OverflowBlockCount { get; private set; }
        public int ByteSize { get; private set; }
        public string ByteSizeToString { get => $"{ByteSize}B"; }
        public string RecordsToString
        {
            get
            {
                string _s = "";

                for (int i = 0; i < Records.Length; i++)
                {
                    if (i >= ValidCount)
                    {
                        _s += "(";
                    }

                    _s += Records[i]?.ToString() ?? "empty";

                    if (i >= ValidCount)
                    {
                        _s += ")";
                    }

                    if (i < Records.Length - 1)
                    {
                        _s += "; ";
                    }
                }

                return _s;
            }
        }

        public Block_View(SP2_AUS2_Library.Block_View<Person> copy)
        {
            BlockIndex = copy.BlockIndex;
            Records = new Person_View[copy.Records.Length];
            ValidCount = copy.ValidCount;
            ByteSize = copy.ByteSize;
            NextPtr = copy.NextPtr;
            GroupValidCount = copy.GroupValidCount;
            OverflowBlockCount = copy.OverflowBlockCount;

            for (int i = 0; i < copy.Records.Length; i++)
            {
                Records[i] = new(i, i < ValidCount, copy.Records[i]);
            }
        }
    }
}
