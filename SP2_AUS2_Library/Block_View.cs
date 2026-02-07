namespace SP2_AUS2_Library
{
    public class Block_View<BValue>
    {
        public int BlockIndex { get; private set; }
        public BValue[] Records { get; private set; }
        public int ValidCount { get; private set; }
        public int NextPtr { get; private set; }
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

        public Block_View(int blockIndex, List<BValue> records, int validCount, int nextPtr, int byteSize, int groupValidCount, int overflowBlockCount)
        {
            BlockIndex = blockIndex;
            Records = records.ToArray();
            ValidCount = validCount;
            NextPtr = nextPtr;
            ByteSize = byteSize;
            GroupValidCount = groupValidCount;
            OverflowBlockCount = overflowBlockCount;
        }
    }
}
