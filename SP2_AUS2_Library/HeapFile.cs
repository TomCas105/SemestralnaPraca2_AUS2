using System.Reflection.Metadata;

namespace SP2_AUS2_Library
{
    public class HeapFile<HValue> where HValue : IRecord<HValue>, new()
    {
        internal class Block<BValue> where BValue : IRecord<BValue>, new()
        {
            private BValue[] records;
            public int ValidCount { get; private set; }
            public int GroupValidCount { get; set; }
            public short OverflowBlockCount { get; set; }
            public int NextPtr { get; set; }
            public int ByteSize { get; set; }

            public Block(int blockingFactor, int blockSize)
            {
                records = new BValue[blockingFactor];
                ValidCount = 0;
                ByteSize = blockSize;

                NextPtr = -1;

                for (int i = 0; i < blockingFactor; i++)
                {
                    records[i] = new BValue();
                }
            }

            public void Insert(BValue value)
            {
                if (ValidCount >= records.Length)
                {
                    throw new IndexOutOfRangeException();
                }

                records[ValidCount++] = value;
            }

            public BValue? Get(BValue value)
            {
                for (int i = 0; i < ValidCount; i++)
                {
                    if (records[i].Equals(value))
                    {
                        return records[i];
                    }
                }

                return default;
            }

            public List<BValue> GetAll(bool validOnly = true)
            {
                int _length = validOnly ? ValidCount : records.Length;
                List<BValue> _list = new();

                for (int i = 0; i < _length; i++)
                {
                    _list.Add(records[i]);
                }

                return _list;
            }

            public bool OverWrite(BValue value)
            {
                for (int i = 0; i < ValidCount; i++)
                {
                    if (records[i].Equals(value))
                    {
                        records[i] = value;
                        return true;
                    }
                }

                return false;
            }

            public bool Delete(BValue value)
            {
                for (int i = 0; i < ValidCount; i++)
                {
                    if (records[i].Equals(value))
                    {
                        records[i] = records[ValidCount - 1];
                        ValidCount--;
                        return true;
                    }
                }

                return false;
            }

            public void Clear()
            {
                ValidCount = 0;
            }

            public byte[] GetBytes(int recordSize, bool usePointers, bool useGroupValues)
            {
                List<byte> _bytesList = [
                    .. BitConverter.GetBytes(ValidCount)
                    ];

                if (usePointers)
                {
                    _bytesList.AddRange(BitConverter.GetBytes(NextPtr + 1));
                }

                if (useGroupValues)
                {
                    _bytesList.AddRange(BitConverter.GetBytes(GroupValidCount));
                    _bytesList.AddRange(BitConverter.GetBytes(OverflowBlockCount));
                }

                for (int i = 0; i < records.Length; i++)
                {
                    byte[] _recBytes;

                    _recBytes = records[i].GetBytes();

                    if (_recBytes.Length > recordSize)
                    {
                        throw new Exception($"Invalid record size ({_recBytes.Length}B > {recordSize}B).");
                    }

                    //ak je kratší, doplnia sa nuly
                    if (_recBytes.Length < recordSize)
                    {
                        byte[] _padded = new byte[recordSize];
                        Array.Copy(_recBytes, _padded, _recBytes.Length);
                        _recBytes = _padded;
                    }

                    _bytesList.AddRange(_recBytes);
                }

                if (_bytesList.Count > ByteSize)
                {
                    throw new Exception($"Byte array is too large.");
                }

                var _bytesArray = new byte[ByteSize];

                Array.Copy(_bytesList.ToArray(), _bytesArray, _bytesList.Count);

                return _bytesArray;
            }

            public static Block<BValue> FromBytes(byte[] bytes, int blockingFactor, int recordSize, bool usePointers, bool useGroupValues)
            {
                Block<BValue> _block = new(blockingFactor, bytes.Length);

                int _validCount = BitConverter.ToInt32(bytes, 0);
                int _offset = sizeof(int);

                _block.ValidCount = _validCount;

                if (usePointers)
                {
                    int _nextPtr = BitConverter.ToInt32(bytes, _offset) - 1;
                    _offset += sizeof(int);
                    _block.NextPtr = _nextPtr;
                }

                if (useGroupValues)
                {
                    int _groupValidCount = BitConverter.ToInt32(bytes, _offset);
                    _offset += sizeof(int);
                    short _overflowBlockCount = BitConverter.ToInt16(bytes, _offset);
                    _offset += sizeof(short);
                    _block.GroupValidCount = _groupValidCount;
                    _block.OverflowBlockCount = _overflowBlockCount;
                }

                for (int i = 0; i < blockingFactor; i++)
                {
                    if (_offset + recordSize > bytes.Length)
                    {
                        //throw new Exception($"Invalid record size.");
                    }

                    byte[] _recBytes = new byte[recordSize];
                    Array.Copy(bytes, _offset, _recBytes, 0, recordSize);
                    _offset += recordSize;

                    //vytvorenie objektu
                    _block.records[i] = BValue.FromBytes(_recBytes);
                }

                return _block;
            }

            public bool Equals(Block<BValue> other)
            {

                if (ValidCount != other.ValidCount)
                {
                    return false;
                }

                if (NextPtr != other.NextPtr)
                {
                    return false;
                }

                if (GroupValidCount != other.GroupValidCount)
                {
                    return false;
                }

                if (OverflowBlockCount != other.OverflowBlockCount)
                {
                    return false;
                }

                for (int i = 0; i < ValidCount; i++)
                {
                    if (!records[i].Equals(other.records[i]))
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        private int blockSize;
        private int blockingFactor;
        private int recordSize;

        protected SortedSet<int> emptyBlocks;
        protected SortedSet<int> partiallyEmptyBlocks;

        private FileStream fileStream;
        private string filePath;

        private bool usePointers;
        private bool useGroupValues;

        public bool TrimEnd { get; set; }
        public int BlockSize { get => blockSize; }
        public int BlockCount { get; set; }
        public int BlockingFactor { get => blockingFactor; }
        public int RecordSize { get => recordSize; }
        public int TotalRecords { get; set; }
        public List<int> EmptyBlocks { get => [.. emptyBlocks]; }
        public List<int> PartiallyEmptyBlocks { get => [.. partiallyEmptyBlocks]; }
        public string FilePath { get => filePath; }

        public long ByteSize { get => fileStream?.Length ?? 0; }

        public static HeapFile<HValue> LoadFrom(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"File does not exist {filePath}.");
            }

            HeapFile<HValue> _heapFile = new(filePath);
            _heapFile.ReadHeader();

            return _heapFile;
        }

        private HeapFile(string filePath)
        {
            this.filePath = filePath;

            fileStream = new FileStream(this.filePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

            emptyBlocks = new();
            partiallyEmptyBlocks = new();
            TotalRecords = 0;
        }

        public HeapFile(string filePath, int blockSize, bool usePointers = false, bool useGroupValues = false)
        {
            HValue _sampleValue = new();
            recordSize = _sampleValue.ByteSize;

            this.usePointers = usePointers;
            this.useGroupValues = useGroupValues;

            int _headerSize = 4;

            if (this.usePointers)
            {
                _headerSize += 4;
            }

            if (this.useGroupValues)
            {
                _headerSize += 6;
            }

            this.blockSize = blockSize;
            blockingFactor = (blockSize - _headerSize) / recordSize;

            if (blockingFactor <= 0)
            {
                throw new Exception("Block size is too small.");
            }

            this.filePath = filePath;

            if (!File.Exists(this.filePath))
            {
                using (File.Create(this.filePath)) { }
            }

            fileStream = new FileStream(this.filePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

            long _fileLength = new FileInfo(this.filePath).Length;
            BlockCount = (int)(_fileLength / this.blockSize);

            emptyBlocks = new();
            partiallyEmptyBlocks = new();
            TotalRecords = 0;

            WriteHeader();
        }

        public void Close()
        {
            TrimFile();
            WriteHeader();
            fileStream.Flush();
            fileStream.Close();
            fileStream.Dispose();
        }

        public int Insert(HValue value)
        {
            return Insert(value, out _);
        }

        internal int Insert(HValue value, out Block<HValue> outBlock, bool emptyOnly = false)
        {
            Block<HValue>? _block;
            int _blockIndex;

            if (partiallyEmptyBlocks.Count > 0 && !emptyOnly)
            {
                _blockIndex = partiallyEmptyBlocks.Min;
                _block = ReadBlock(_blockIndex);
            }
            else if (emptyBlocks.Count > 0)
            {
                _blockIndex = emptyBlocks.Min;
                _block = ReadBlock(_blockIndex);

                partiallyEmptyBlocks.Add(_blockIndex);
                emptyBlocks.Remove(_blockIndex);
            }
            else
            {
                _blockIndex = BlockCount;
                _block = new Block<HValue>(blockingFactor, blockSize);
                BlockCount++;

                partiallyEmptyBlocks.Add(_blockIndex);
            }

            if (_block == null)
            {
                throw new Exception($"Failed to read block ({_blockIndex}).");
            }

            _block.Insert(value);
            TotalRecords++;

            if (_block.ValidCount >= blockingFactor)
            {
                partiallyEmptyBlocks.Remove(_blockIndex);
            }

            WriteBlock(_blockIndex, _block);

            outBlock = _block;

            return _blockIndex;
        }

        public HValue? Get(int blockIndex, HValue value)
        {
            if (blockIndex >= BlockCount || blockIndex < 0)
            {
                throw new Exception("Index out of bounds.");
            }

            var _block = ReadBlock(blockIndex);

            if (_block == null)
            {
                throw new Exception($"Failed to read block {blockIndex}.");
            }

            return _block.Get(value);
        }

        public List<HValue> GetAll(int blockIndex)
        {
            if (blockIndex >= BlockCount || blockIndex < 0)
            {
                throw new Exception("Index out of bounds.");
            }

            var _block = ReadBlock(blockIndex);

            if (_block == null)
            {
                throw new Exception($"Failed to read block {blockIndex}.");
            }

            return _block.GetAll();
        }

        public bool Delete(int blockIndex, HValue value)
        {
            if (blockIndex >= BlockCount || blockIndex < 0)
            {
                throw new Exception("Index out of bounds.");
            }

            var _block = ReadBlock(blockIndex);

            if (_block == null)
            {
                throw new Exception($"Failed to read block {blockIndex}.");
            }

            bool _result = false;

            if (_block.Delete(value))
            {
                TotalRecords--;
                _result = true;
            }

            if (_block.ValidCount == 0)
            {
                emptyBlocks.Add(blockIndex);
                partiallyEmptyBlocks.Remove(blockIndex);
            }
            else if (_block.ValidCount < blockingFactor)
            {
                partiallyEmptyBlocks.Add(blockIndex);
            }

            WriteBlock(blockIndex, _block);
            TrimFile();

            return _result;
        }

        public void DeleteAll(int blockIndex)
        {
            if (blockIndex >= BlockCount || blockIndex < 0)
            {
                throw new Exception("Index out of bounds.");
            }

            var _block = ReadBlock(blockIndex);

            if (_block == null)
            {
                throw new Exception($"Failed to read block {blockIndex}.");
            }

            TotalRecords -= _block.ValidCount;
            _block.Clear();

            partiallyEmptyBlocks.Remove(blockIndex);
            emptyBlocks.Add(blockIndex);

            WriteBlock(blockIndex, _block);
            TrimFile();
        }

        public void Clear()
        {
            emptyBlocks.Clear();
            partiallyEmptyBlocks.Clear();
            BlockCount = 0;
            fileStream.SetLength(0);
            WriteHeader();
        }

        public Block_View<HValue>[] GetBlockViews()
        {
            Block_View<HValue>[] _blockViews = new Block_View<HValue>[BlockCount];

            for (int i = 0; i < BlockCount; i++)
            {
                var _block = ReadBlock(i);

                if (_block == null)
                {
                    _block = new(blockingFactor, blockSize);
                }

                var _records = _block.GetAll(false);

                _blockViews[i] = new(i, _records, _block.ValidCount, _block.NextPtr, _block.ByteSize, _block.GroupValidCount, _block.OverflowBlockCount);
            }

            return _blockViews;
        }

        public Block_View<HValue>? GetBlockView(int blockIndex)
        {
            var _block = ReadBlock(blockIndex);

            if (_block == null)
            {
                _block = new(blockingFactor, blockSize);
            }

            var _records = _block.GetAll(false);

            return new(blockIndex, _records, _block.ValidCount, _block.NextPtr, _block.ByteSize, _block.GroupValidCount, _block.OverflowBlockCount);
        }

        //Zápis bloku do súboru
        internal void WriteBlock(int index, Block<HValue> block)
        {
            long _offset = (long)index * blockSize;

            fileStream.Seek(_offset, SeekOrigin.Begin);

            byte[] _bytes = block.GetBytes(recordSize, usePointers, useGroupValues);

            fileStream.Write(_bytes, 0, _bytes.Length);
            fileStream.Flush();
        }

        //Čítanie bloku zo súboru
        internal Block<HValue>? ReadBlock(int index)
        {
            long _offset = (long)index * blockSize;

            if (fileStream.Length < _offset + blockSize)
            {
                return null;
            }

            fileStream.Seek(_offset, SeekOrigin.Begin);

            byte[] _bytes = new byte[blockSize];
            int _size = fileStream.Read(_bytes, 0, _bytes.Length);

            if (_size != blockSize)
            {
                throw new Exception("Invalid block size.");
            }

            return Block<HValue>.FromBytes(_bytes, blockingFactor, recordSize, usePointers, useGroupValues);
        }

        private void WriteHeader()
        {
            string headerPath = filePath + ".header";

            File.WriteAllLines(headerPath, new[]
            {
                $"blockSize={blockSize}",
                $"recordSize={recordSize}",
                $"blockingFactor={blockingFactor}",
                $"blockCount={BlockCount}",
                $"totalRecords={TotalRecords}",
                $"emptyBlocks={string.Join(",", emptyBlocks)}",
                $"partiallyEmptyBlocks={string.Join(",", partiallyEmptyBlocks)}",
                $"usePointers={usePointers}",
                $"useGroupValues={useGroupValues}"
            });
        }

        private void ReadHeader()
        {
            var _headerPath = filePath + ".header";

            if (!File.Exists(_headerPath))
            {
                throw new Exception("Header file missing: " + _headerPath);
            }

            var _lines = File.ReadAllLines(_headerPath);

            emptyBlocks = new();
            partiallyEmptyBlocks = new();

            foreach (var _line in _lines)
            {
                if (string.IsNullOrWhiteSpace(_line))
                {
                    continue;
                }

                var _parts = _line.Split('=');
                if (_parts.Length != 2)
                {
                    continue;
                }

                var _key = _parts[0].Trim();
                var _value = _parts[1].Trim();

                switch (_key)
                {
                    case "blockSize":
                        blockSize = int.Parse(_value);
                        break;

                    case "recordSize":
                        recordSize = int.Parse(_value);
                        break;

                    case "blockingFactor":
                        blockingFactor = int.Parse(_value);
                        break;

                    case "blockCount":
                        BlockCount = int.Parse(_value);
                        break;

                    case "totalRecords":
                        TotalRecords = int.Parse(_value);
                        break;

                    case "emptyBlocks":
                        if (_value.Length > 0)
                            emptyBlocks = [.. _value.Split(',').Select(int.Parse)];
                        break;

                    case "partiallyEmptyBlocks":
                        if (_value.Length > 0)
                            partiallyEmptyBlocks = [.. _value.Split(',').Select(int.Parse)];
                        break;

                    case "usePointers":
                        usePointers = bool.Parse(_value);
                        break;

                    case "useGroupValues":
                        useGroupValues = bool.Parse(_value);
                        break;
                }
            }
        }

        internal void TrimFile()
        {
            if (!TrimEnd)
            {
                return;
            }

            if (BlockCount == 0)
            {
                fileStream.SetLength(0);
            }

            if (emptyBlocks.Count == 0)
            {
                return;
            }

            int _lastIndex = BlockCount - 1;

            while (BlockCount > 0 && emptyBlocks.Count > 0)
            {
                int _last = emptyBlocks.Max;

                if (_last != BlockCount - 1)
                {
                    break;
                }

                emptyBlocks.Remove(_last);
                BlockCount--;
            }

            int _newBlockCount = _lastIndex + 1;

            if (_newBlockCount < BlockCount)
            {
                fileStream.SetLength(_newBlockCount * blockSize);

                BlockCount = _newBlockCount;
            }
        }

        internal void AddEmptyBlock(int blockIndex)
        {
            emptyBlocks.Add(blockIndex);
        }

        internal void AddPartiallyEmptyBlock(int blockIndex)
        {
            partiallyEmptyBlocks.Add(blockIndex);
        }

        internal void RemoveEmptyBlock(int blockIndex)
        {
            emptyBlocks.Remove(blockIndex);
        }
        internal void RemovePartiallyEmptyBlock(int blockIndex)
        {
            partiallyEmptyBlocks.Remove(blockIndex);
        }
    }
}
