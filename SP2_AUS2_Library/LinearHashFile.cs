
namespace SP2_AUS2_Library
{
    public class LinearHashFile<HValue> where HValue : IRecord<HValue>, new()
    {
        private const double MAX_DENSITY = 0.75;
        private const double MIN_DENSITY = 0.5;
        private const int BASE_GROUP_COUNT = 4;

        private int level;
        private int splitPointer;
        public int AllocatedMainBlocks { get; private set; }
        public int SplitPointer { get => splitPointer; }

        public HeapFile<HValue> mainFile;
        public HeapFile<HValue> overflowFile;

        private string filePath;

        public static LinearHashFile<HValue> LoadFrom(string filePath)
        {
            var mainPath = filePath + ".main";
            var overflowPath = filePath + ".overflow";

            if (!File.Exists(filePath))
            {
                throw new Exception($"File does not exist. ({filePath})");
            }
            if (!File.Exists(mainPath))
            {
                throw new Exception($"File does not exist. ({mainPath})");
            }
            if (!File.Exists(overflowPath))
            {
                throw new Exception($"File does not exist. ({overflowPath})");
            }

            LinearHashFile<HValue> _hashFile = new(filePath);
            _hashFile.ReadHeader();

            return _hashFile;
        }

        private LinearHashFile(string filePath)
        {
            this.filePath = filePath;
            var mainPath = this.filePath + ".main";
            var overflowPath = this.filePath + ".overflow";

            mainFile = HeapFile<HValue>.LoadFrom(mainPath);
            overflowFile = HeapFile<HValue>.LoadFrom(overflowPath);

            mainFile.TrimEnd = false;
            overflowFile.TrimEnd = true;
        }

        public LinearHashFile(string filePath, int mainBlockSize, int overflowBlockSize)
        {
            this.filePath = filePath;
            var mainPath = this.filePath + ".main";
            var overflowPath = this.filePath + ".overflow";

            if (!File.Exists(filePath) || !File.Exists(mainPath) || !File.Exists(overflowPath))
            {
                using (File.Create(this.filePath)) { }
                using (File.Create(mainPath)) { }
                using (File.Create(overflowPath)) { }
            }

            mainFile = new(mainPath, mainBlockSize, true, true);
            overflowFile = new(overflowPath, overflowBlockSize, true, false);

            level = 0;
            splitPointer = 0;
            AllocatedMainBlocks = 0;
            mainFile.BlockCount = BASE_GROUP_COUNT * 2;

            WriteHeader();

            mainFile.TrimEnd = false;
            overflowFile.TrimEnd = true;
        }

        public void Close()
        {
            WriteHeader();
            mainFile.Close();
            overflowFile.Close();
        }

        public void Clear()
        {
            mainFile.Clear();
            overflowFile.Clear();
            level = 0;
            splitPointer = 0;
            AllocatedMainBlocks = 0;
            mainFile.BlockCount = BASE_GROUP_COUNT * 2;
            WriteHeader();
        }

        public void Insert(HValue value)
        {
            var _hash = value.GetHashCode();
            int _group = GetGroup(_hash);

            var _mainBlock = mainFile.ReadBlock(_group);

            if (_mainBlock == null)
            {
                _mainBlock = new(mainFile.BlockingFactor, mainFile.BlockSize);
                AllocatedMainBlocks = Math.Max(AllocatedMainBlocks, _group + 1);
            }

            _mainBlock.GroupValidCount++; // vždy sa vloží

            // vloženie do primárneho súboru
            if (_mainBlock.ValidCount < mainFile.BlockingFactor)
            {
                _mainBlock.Insert(value);
                mainFile.TotalRecords++;
            }
            else if (_mainBlock.NextPtr < 0)
            {
                int newPtr = overflowFile.Insert(value, out var _newBlock, true);

                _mainBlock.NextPtr = newPtr;
                _mainBlock.OverflowBlockCount++;

                _newBlock.NextPtr = -1;
                overflowFile.WriteBlock(newPtr, _newBlock);
            }
            // vloženie do preplňujúceho súboru
            else
            {
                int _currPtr = _mainBlock.NextPtr;
                int _prevPtr = _group;
                HeapFile<HValue>.Block<HValue>? _prevBlock = _mainBlock;

                // prechod na posledný preplňujúci blok
                while (_currPtr >= 0)
                {
                    var _block = overflowFile.ReadBlock(_currPtr);

                    if (_block == null)
                    {
                        throw new Exception($"Failed to read overflow block ({_currPtr}).");
                    }

                    _prevPtr = _currPtr;
                    _prevBlock = _block;
                    _currPtr = _block.NextPtr;
                }

                // vkladanie do preplňujúceho bloku
                if (_prevBlock.ValidCount < overflowFile.BlockingFactor)
                {
                    _prevBlock.Insert(value);

                    overflowFile.TotalRecords++;
                    overflowFile.WriteBlock(_prevPtr, _prevBlock);

                    overflowFile.RemoveEmptyBlock(_prevPtr);
                }
                else
                {
                    // vytvorenie nového preplňujúceho bloku
                    int _newPtr = overflowFile.Insert(value, out var _block, true);

                    _prevBlock.NextPtr = _newPtr;
                    overflowFile.WriteBlock(_prevPtr, _prevBlock);

                    _block.NextPtr = -1;
                    overflowFile.WriteBlock(_newPtr, _block);

                    _mainBlock.OverflowBlockCount++;
                }
            }

            mainFile.WriteBlock(_group, _mainBlock); //musí sa zapísať aj primárny

            int _totalRecords = mainFile.TotalRecords + overflowFile.TotalRecords;
            int _mainCapacity = AllocatedMainBlocks * mainFile.BlockingFactor;
            var _emptyMainBlocks = mainFile.EmptyBlocks;

            foreach (var _emptyIndex in _emptyMainBlocks)
            {
                if (_emptyIndex >= AllocatedMainBlocks) //ak blok je voľný, ale nie je alokovaný, odčíta sa jeho kapacita
                {
                    _mainCapacity -= mainFile.BlockingFactor;
                }
            }

            int _overflowCapacity = (overflowFile.BlockCount - overflowFile.EmptyBlocks.Count) * overflowFile.BlockingFactor;

            double _density = (double)_totalRecords / (_mainCapacity + _overflowCapacity);

            if (_density >= MAX_DENSITY)
            {
                Split();
            }
        }

        public bool Overwrite(HValue value)
        {
            var _hash = value.GetHashCode();
            int _group = GetGroup(_hash);

            var _mainBlock = mainFile.ReadBlock(_group);

            if (_mainBlock == null)
            {
                return false;
            }

            // hľadanie v primárnom súbore
            if (_mainBlock.OverWrite(value))
            {
                mainFile.WriteBlock(_group, _mainBlock);
                return true;
            }

            // hľadanie v preplňujúcom súbore
            int _currPtr = _mainBlock.NextPtr;

            while (_currPtr >= 0)
            {
                var _block = overflowFile.ReadBlock(_currPtr);

                if (_block == null)
                {
                    throw new Exception($"Failed to read overflow block ({_currPtr}).");
                }

                if (_block.OverWrite(value))
                {
                    overflowFile.WriteBlock(_currPtr, _block);
                    return true;
                }

                _currPtr = _block.NextPtr;
            }

            return false;
        }

        public HValue? Get(HValue value)
        {
            var _hash = value.GetHashCode();
            int _group = GetGroup(_hash);

            var _mainBlock = mainFile.ReadBlock(_group);

            if (_mainBlock == null)
            {
                return default;
            }

            // hľadanie v primárnom súbore
            var _found = _mainBlock.Get(value);

            if (_found != null)
            {
                return _found;
            }

            // hľadanie v preplňujúcom súbore
            int _currPtr = _mainBlock.NextPtr;

            while (_currPtr >= 0)
            {
                var _block = overflowFile.ReadBlock(_currPtr);

                if (_block == null)
                {
                    throw new Exception($"Failed to read overflow block ({_currPtr}).");
                }

                _found = _block.Get(value);

                if (_found != null)
                {
                    return _found;
                }

                _currPtr = _block.NextPtr;
            }

            return default;
        }

        public bool Delete(HValue value, out HValue? outValue)
        {
            bool _result = false;
            outValue = default;

            var _hash = value.GetHashCode();
            int _group = GetGroup(_hash);

            int totalRecordsMainStart = mainFile.TotalRecords;
            int totalRecordsOverflowStart = overflowFile.TotalRecords;


            var _mainBlock = mainFile.ReadBlock(_group);

            if (_mainBlock == null)
            {
                return false;
            }

            var _recordsBefore = new List<HValue>();
            {
                _recordsBefore.AddRange(_mainBlock.GetAll());
                int _nextPtr = _mainBlock.NextPtr;

                while (_nextPtr >= 0)
                {
                    var _block = overflowFile.ReadBlock(_nextPtr);

                    _recordsBefore.AddRange(_block.GetAll());
                    _nextPtr = _block.NextPtr;
                }
            }

            SP2_Debugger.PrintLine($"Deleting from {_group} OBC:{_mainBlock.OverflowBlockCount}:");

            var _found = _mainBlock.Get(value);

            Queue<(int index, HeapFile<HValue>.Block<HValue> block)> _traversedBlocks = new(); // zoznam prejdených blokov pre prípadne striasanie
            HashSet<(int index, HeapFile<HValue>.Block<HValue> block)> _blocksToWrite = new();

            var _prevLastBlock = _mainBlock;
            int _prevLastPtr = _group;
            var _lastBlock = _mainBlock;
            int _lastPtr = _group;

            if (_found != null)
            {
                // hľadanie v primárnom súbore
                outValue = _found;
                _result = true;
                _mainBlock.Delete(value);
                mainFile.TotalRecords--;
                _blocksToWrite.Add((_group, _mainBlock));
                SP2_Debugger.PrintLine($"   Deleted from {_group}");
            }
            else
            {
                int _currPtr = _mainBlock.NextPtr;
                // hľadanie v preplňujúcom súbore
                SP2_Debugger.Print($"   Traversing group {_group}({_mainBlock.ValidCount})");
                while (_currPtr >= 0)
                {
                    _prevLastBlock = _lastBlock;
                    _lastBlock = overflowFile.ReadBlock(_currPtr);

                    if (_lastBlock == null)
                    {
                        throw new Exception($"Failed to read block ({_currPtr}).");
                    }

                    SP2_Debugger.Print($">{_currPtr}({_lastBlock.ValidCount})");
                    _prevLastPtr = _lastPtr;
                    _lastPtr = _currPtr;
                    _traversedBlocks.Enqueue((_currPtr, _lastBlock));
                    _found = _lastBlock.Get(value);

                    if (_found != null)
                    {
                        outValue = _found;
                        _result = true;
                        _lastBlock.Delete(value);
                        overflowFile.TotalRecords--;
                        _blocksToWrite.Add((_group, _mainBlock));
                        _blocksToWrite.Add((_currPtr, _lastBlock));
                        SP2_Debugger.PrintLine();
                        SP2_Debugger.Print($"      Deleted from {_currPtr}");
                        break;
                    }
                    _currPtr = _lastBlock.NextPtr;
                }
                SP2_Debugger.PrintLine();
            }

            if (_result)
            {
                _mainBlock.GroupValidCount--;
                // striasanie
                if (_mainBlock.NextPtr >= 0
                    && (_mainBlock.GroupValidCount <= mainFile.BlockingFactor
                    || _mainBlock.GroupValidCount <= mainFile.BlockingFactor + (_mainBlock.OverflowBlockCount - 1) * overflowFile.BlockingFactor)
                    )
                {
                    SP2_Debugger.PrintLine($"      Dropping blocks in group {_group}    BF: M{mainFile.BlockingFactor}, O{overflowFile.BlockingFactor} GVC:{_mainBlock.GroupValidCount} OBC:{_mainBlock.OverflowBlockCount}");

                    // prechod na posledný blok v zreťazení
                    SP2_Debugger.Print($"      Continuing from {_lastPtr}({_lastBlock.ValidCount})");
                    if (_lastBlock.NextPtr >= 0)
                    {
                        _prevLastPtr = _lastPtr;
                        _lastPtr = _lastBlock.NextPtr;

                        while (_lastPtr >= 0)
                        {
                            _prevLastBlock = _lastBlock;
                            _lastBlock = overflowFile.ReadBlock(_lastPtr);

                            if (_lastBlock == null)
                            {
                                throw new Exception($"Failed to read block ({_lastPtr}).");
                            }

                            SP2_Debugger.Print($">{_lastPtr}({_lastBlock.ValidCount})");
                            _traversedBlocks.Enqueue((_lastPtr, _lastBlock));

                            if (_lastBlock.NextPtr < 0)
                            {
                                break;
                            }

                            _prevLastPtr = _lastPtr;
                            _lastPtr = _lastBlock.NextPtr;
                        }
                    }
                    SP2_Debugger.PrintLine($"\n         Removing records from last block: {_lastPtr}({_lastBlock.ValidCount})");
                    List<HValue> _movedRecords = _lastBlock.GetAll();
                    overflowFile.TotalRecords -= _movedRecords.Count;
                    _lastBlock.Clear();
                    _lastBlock.NextPtr = 0;
                    _blocksToWrite.Add((_lastPtr, _lastBlock));
                    _prevLastBlock.NextPtr = -1;
                    _blocksToWrite.Add((_prevLastPtr, _prevLastBlock));
                    _mainBlock.OverflowBlockCount--;
                    SP2_Debugger.PrintLine($"         Removing block: {_lastPtr}");
                    SP2_Debugger.PrintLine($"         Removing next pointer from previous block: {_prevLastPtr}");
                    SP2_Debugger.PrintLine($"         Overflow block count: {_mainBlock.OverflowBlockCount}");

                    (int index, HeapFile<HValue>.Block<HValue> block) _nextBlock = (_group, _mainBlock);

                    foreach (var _record in _movedRecords)
                    {
                        // ak je primárny blok voľný, _nextBlock je primárny blok
                        if (_mainBlock.ValidCount < mainFile.BlockingFactor)
                        {
                            _mainBlock.Insert(_record);
                            mainFile.TotalRecords++;
                            SP2_Debugger.PrintLine($"            Inserting into block: M{_group}");
                        }
                        else
                        {
                            // posun na ďalší voľný blok
                            while (_nextBlock.block.ValidCount >= overflowFile.BlockingFactor)
                            {
                                _nextBlock = _traversedBlocks.Dequeue();
                            }

                            _nextBlock.block.Insert(_record);
                            overflowFile.TotalRecords++;
                            _blocksToWrite.Add(_nextBlock);
                            SP2_Debugger.PrintLine($"            Inserting into block: {_nextBlock.index}");
                        }
                    }
                }
            }

            SP2_Debugger.Print($"Writing blocks: ");
            foreach (var _indexedBlock in _blocksToWrite)
            {
                if (_indexedBlock.block == _mainBlock)
                {
                    mainFile.WriteBlock(_group, _mainBlock);
                    SP2_Debugger.Print($"M{_group}({_mainBlock.ValidCount}) ");
                    continue;
                }

                overflowFile.WriteBlock(_indexedBlock.index, _indexedBlock.block);
                SP2_Debugger.Print($"{_indexedBlock.index}({_indexedBlock.block.ValidCount}) ");

                if (_indexedBlock.block.ValidCount < 1)
                {
                    overflowFile.AddEmptyBlock(_indexedBlock.index);
                }
                else
                {
                    overflowFile.RemoveEmptyBlock(_indexedBlock.index);
                }
            }
            SP2_Debugger.PrintLine();

            var _recordsAfter = new List<HValue>();
            {
                _recordsAfter.AddRange(_mainBlock.GetAll());
                int _nextPtr = _mainBlock.NextPtr;

                while (_nextPtr >= 0)
                {
                    var _block = overflowFile.ReadBlock(_nextPtr);

                    _recordsAfter.AddRange(_block.GetAll());
                    _nextPtr = _block.NextPtr;
                }
            }

            SP2_Debugger.Print($"      M{_group}({_mainBlock.ValidCount})");

            int _debugPtr = _mainBlock.NextPtr;

            while (_debugPtr >= 0)
            {
                var _block = overflowFile.ReadBlock(_debugPtr);

                SP2_Debugger.Print($"->{_debugPtr}({_block.ValidCount})");

                _debugPtr = _block.NextPtr;
            }

            SP2_Debugger.PrintLine();

            if (_result)
            {
                if (_recordsAfter.Count + 1 != _recordsBefore.Count)
                {
                    SP2_Debugger.PrintLine($"ERROR: Number of records after deleting does not match. After: {_recordsAfter.Count} Before: {_recordsBefore.Count}");


                }
            }
            else
            {
                if (_recordsAfter.Count != _recordsBefore.Count)
                {
                    SP2_Debugger.PrintLine($"ERROR: Number of records after not deleting does not match. After: {_recordsAfter.Count} Before: {_recordsBefore.Count}");
                }
            }

            int _totalRecords = mainFile.TotalRecords + overflowFile.TotalRecords;
            int _mainCapacity = AllocatedMainBlocks * mainFile.BlockingFactor;
            var _emptyMainBlocks = mainFile.EmptyBlocks;

            foreach (var _emptyIndex in _emptyMainBlocks)
            {
                if (_emptyIndex >= AllocatedMainBlocks) //ak blok je voľný, ale nie je alokovaný, odčíta sa jeho kapacita
                {
                    _mainCapacity -= mainFile.BlockingFactor;
                }
            }

            int _overflowCapacity = (overflowFile.BlockCount - overflowFile.EmptyBlocks.Count) * overflowFile.BlockingFactor;

            double _density = (double)_totalRecords / (_mainCapacity + _overflowCapacity);

            if (_density <= MIN_DENSITY)
            {
                Merge();
            }

            return _result;
        }

        private void Split()
        {
            List<HValue> _allRecords = new();

            int _group = splitPointer;
            int _mod = BASE_GROUP_COUNT << level; // modulo, pre výpočet indexu novej skupiny a bitovej masky
            int _newGroup = _group + _mod;
            int _newBitMask = (_mod << 1) - 1;

            // výber všetkých záznamov
            var _mainBlock = mainFile.ReadBlock(splitPointer);

            if (_mainBlock == null)
            {
                throw new Exception($"Failed to read primary block {_group}.");
            }

            var _records = _mainBlock.GetAll();
            _allRecords.AddRange(_records);
            mainFile.TotalRecords -= _records.Count;

            _mainBlock.Clear();
            int _currPtr = _mainBlock.NextPtr;
            _mainBlock.NextPtr = -1;
            _mainBlock.OverflowBlockCount = 0;
            _mainBlock.GroupValidCount = 0;

            Stack<(int index, HeapFile<HValue>.Block<HValue> block)> _usedBlocksStack = new();
            Dictionary<int, HeapFile<HValue>.Block<HValue>> _blocksDict = new();
            Stack<(int index, HeapFile<HValue>.Block<HValue> block)> _blocksToWrite = new();

            while (_currPtr >= 0)
            {
                var _block = overflowFile.ReadBlock(_currPtr);

                if (_block == null)
                {
                    throw new Exception($"Failed to read block ({_currPtr}).");
                }

                _usedBlocksStack.Push((_currPtr, _block));
                _blocksDict.Add(_currPtr, _block);
                _blocksToWrite.Push((_currPtr, _block));

                _records = _block.GetAll();
                _allRecords.AddRange(_records);
                overflowFile.TotalRecords -= _records.Count;

                _currPtr = _block.NextPtr;

                // vyčistenie preplňujúceho bloku
                _block.Clear();
                _block.NextPtr = -1;
            }

            // vytvorenie primárneho bloku pre novú skupinu

            HeapFile<HValue>.Block<HValue> _newMainBlock = new(mainFile.BlockingFactor, mainFile.BlockSize);
            AllocatedMainBlocks = Math.Max(AllocatedMainBlocks, _newGroup + 1);

            List<HValue> _tempRecordsOld = new();
            List<HValue> _tempRecordsNew = new();

            // vloženie záznamov späť do skupín
            foreach (var _record in _allRecords)
            {
                if ((_record.GetHashCode() & _newBitMask) == _group)
                {
                    _mainBlock.GroupValidCount++;
                    _tempRecordsOld.Add(_record);
                    if (_mainBlock.ValidCount < mainFile.BlockingFactor) // vloženie do primárneho súboru
                    {
                        _mainBlock.Insert(_record);
                        mainFile.TotalRecords++;
                    }
                    else
                    {
                        if (_mainBlock.NextPtr < 0) // preplňujúci blok neexistuje
                        {
                            _mainBlock.OverflowBlockCount++;
                            if (_usedBlocksStack.Count > 0)
                            {
                                // využitie existujúceho preplňujúceho bloku
                                var _indexedBlock = _usedBlocksStack.Pop();
                                var _newBlock = _indexedBlock.block;

                                _newBlock.Insert(_record);
                                overflowFile.TotalRecords++;
                                _newBlock.NextPtr = -1;
                                _mainBlock.NextPtr = _indexedBlock.index;
                            }
                            else
                            {
                                // potreba nového preplňujúceho bloku - došlo k chybe

                                throw new Exception("Error - No overflow block available to re-use.");
                            }
                        }
                        else // preplňujúci blok existuje
                        {
                            _currPtr = _mainBlock.NextPtr;
                            var _block = _blocksDict[_currPtr];

                            while (_currPtr >= 0) //nájdenie posledného alebo prvého voľného preplňujúceho bloku
                            {
                                if (_block == null)
                                {
                                    throw new Exception($"Failed to read block ({_currPtr}).");
                                }

                                if (_block.NextPtr < 0 || _block.ValidCount < overflowFile.BlockingFactor)
                                {
                                    break;
                                }

                                _currPtr = _block.NextPtr;
                                _block = _blocksDict[_currPtr];
                            }

                            if (_block.ValidCount < overflowFile.BlockingFactor)
                            {
                                _block.Insert(_record);
                                overflowFile.TotalRecords++;
                            }
                            else // pripojenie nového preplňujúceho bloku
                            {
                                if (_usedBlocksStack.Count > 0)
                                {
                                    _mainBlock.OverflowBlockCount++;
                                    // využitie existujúceho preplňujúceho bloku
                                    var _indexedBlock = _usedBlocksStack.Pop();
                                    var _newBlock = _indexedBlock.block;

                                    _newBlock.Insert(_record);
                                    overflowFile.TotalRecords++;
                                    _newBlock.NextPtr = -1;
                                    _block.NextPtr = _indexedBlock.index;
                                }
                                else
                                {
                                    // potreba nového preplňujúceho bloku - došlo k chybe

                                    throw new Exception("Error - No overflow block available to re-use.");
                                }
                            }
                        }
                    }
                }
                else
                {
                    _newMainBlock.GroupValidCount++;
                    _tempRecordsNew.Add(_record);
                    if (_newMainBlock.ValidCount < mainFile.BlockingFactor) // vloženie do nového primárneho súboru
                    {
                        _newMainBlock.Insert(_record);
                        mainFile.TotalRecords++;
                    }
                    else
                    {
                        if (_newMainBlock.NextPtr < 0) // preplňujúci blok neexistuje
                        {
                            _newMainBlock.OverflowBlockCount++;
                            if (_usedBlocksStack.Count > 0)
                            {
                                // využitie existujúceho preplňujúceho bloku
                                var _indexedBlock = _usedBlocksStack.Pop();
                                var _newBlock = _indexedBlock.block;

                                _newBlock.Insert(_record);
                                overflowFile.TotalRecords++;
                                _newBlock.NextPtr = -1;
                                _newMainBlock.NextPtr = _indexedBlock.index;
                            }
                            else
                            {
                                // vytvorenie nového preplňujúceho bloku
                                int _newPtr = overflowFile.Insert(_record, out var _newBlock, true);

                                _blocksToWrite.Push((_newPtr, _newBlock));

                                _newBlock.NextPtr = -1;
                                _newMainBlock.NextPtr = _newPtr;
                            }
                        }
                        else // preplňujúci blok existuje
                        {
                            _currPtr = _newMainBlock.NextPtr;
                            var _block = _blocksDict[_currPtr];

                            while (_currPtr >= 0) //nájdenie posledného alebo prvého voľného preplňujúceho bloku
                            {
                                if (_block == null)
                                {
                                    throw new Exception($"Failed to read block ({_currPtr}).");
                                }

                                if (_block.NextPtr < 0 || _block.ValidCount < overflowFile.BlockingFactor)
                                {
                                    break;
                                }

                                _currPtr = _block.NextPtr;
                                _block = _blocksDict[_currPtr];
                            }

                            if (_block.ValidCount < overflowFile.BlockingFactor)
                            {
                                _block.Insert(_record);
                                overflowFile.TotalRecords++;
                            }
                            else // pripojenie nového preplňujúceho bloku
                            {

                                if (_usedBlocksStack.Count > 0)
                                {
                                    _newMainBlock.OverflowBlockCount++;
                                    // využitie existujúceho preplňujúceho bloku
                                    var _indexedBlock = _usedBlocksStack.Pop();
                                    var _newBlock = _indexedBlock.block;

                                    _newBlock.Insert(_record);
                                    overflowFile.TotalRecords++;
                                    _newBlock.NextPtr = -1;
                                    _block.NextPtr = _indexedBlock.index;
                                }
                                else
                                {
                                    // potreba nového preplňujúceho bloku - došlo k chybe

                                    throw new Exception("Error - No overflow block avaialble to re-use.");
                                }
                            }
                        }
                    }
                }
            }

            // uloženie blokov
            mainFile.WriteBlock(_group, _mainBlock);
            mainFile.WriteBlock(_newGroup, _newMainBlock);

            foreach (var _indexedBlock in _blocksToWrite)
            {
                overflowFile.WriteBlock(_indexedBlock.index, _indexedBlock.block);

                if (_indexedBlock.block.ValidCount < 1)
                {
                    overflowFile.AddEmptyBlock(_indexedBlock.index);
                }
                else
                {
                    overflowFile.RemoveEmptyBlock(_indexedBlock.index);
                }
            }

            overflowFile.TrimFile();

            splitPointer++;

            if (splitPointer >= BASE_GROUP_COUNT << (level + 1) - 1) // počet skúpín v dvojnásobnom priestore ~ groupCount * 2^(level+1)
            {
                level++;
                mainFile.BlockCount *= 2;
                splitPointer = 0;
            }
        }

        private void Merge()
        {
            int _mod = 0; // modulo, pre výpočet indexu mazanej skupiny
            int _group = 0;
            int _mergedGroup = 0;
            bool _merging = false;
            bool _reduceBlockCount = false;

            if (splitPointer > 0)
            {
                _merging = true;
                _mod = BASE_GROUP_COUNT << level;
                _group = splitPointer - 1;
                _mergedGroup = splitPointer + _mod - 1;
                splitPointer--;
            }
            else if (level > 0)
            {
                _merging = true;
                _mod = BASE_GROUP_COUNT << level;
                _group = (_mod >> 1) - 1;
                _mergedGroup = _mod - 1;
                splitPointer = _group;
                level--;
                _reduceBlockCount = true;
            }

            if (!_merging)
            {
                return;
            }

            SP2_Debugger.PrintLine($"   Merging {_mergedGroup} into group {_group}");

            List<HValue> _allRecords = new();

            //výber všetkých záznamov zo spájanej skupiny
            var _mergedMainBlock = mainFile.ReadBlock(_mergedGroup);

            if (_mergedMainBlock == null)
            {
                throw new Exception($"Failed to read primary block {_mergedGroup}.");
            }

            {
                SP2_Debugger.Print($"      M{_mergedGroup}({_mergedMainBlock.ValidCount})");

                int _debugPtr = _mergedMainBlock.NextPtr;

                while (_debugPtr >= 0)
                {
                    var _block = overflowFile.ReadBlock(_debugPtr);

                    SP2_Debugger.Print($"->{_debugPtr}({_block.ValidCount})");

                    _debugPtr = _block.NextPtr;
                }

                SP2_Debugger.PrintLine();
            }

            SP2_Debugger.Print($"      Merging group {_mergedGroup} GVC:{_mergedMainBlock.GroupValidCount}");

            var _records = _mergedMainBlock.GetAll();
            _allRecords.AddRange(_records);
            mainFile.TotalRecords -= _records.Count;

            _mergedMainBlock.Clear();
            int _currPtr = _mergedMainBlock.NextPtr;
            _mergedMainBlock.NextPtr = -1;
            _mergedMainBlock.OverflowBlockCount = 0;
            _mergedMainBlock.GroupValidCount = 0;

            Stack<(int index, HeapFile<HValue>.Block<HValue> block)> _usedBlocksStack = new();
            Dictionary<int, HeapFile<HValue>.Block<HValue>> _blocksDict = new();
            Stack<(int index, HeapFile<HValue>.Block<HValue> block)> _blocksToWrite = new();

            while (_currPtr >= 0)
            {
                var _block = overflowFile.ReadBlock(_currPtr);

                if (_block == null)
                {
                    throw new Exception($"Failed to read block ({_currPtr}).");
                }

                _usedBlocksStack.Push((_currPtr, _block));
                _blocksDict.Add(_currPtr, _block);
                _blocksToWrite.Push((_currPtr, _block));

                _records = _block.GetAll();
                _allRecords.AddRange(_records);
                overflowFile.TotalRecords -= _records.Count;

                _currPtr = _block.NextPtr;

                // vyčistenie preplňujúceho bloku
                _block.Clear();
                _block.NextPtr = -1;
            }

            var _mainBlock = mainFile.ReadBlock(_group);

            if (_mainBlock == null)
            {
                throw new Exception($"Failed to read primary block {_group}.");
            }

            SP2_Debugger.PrintLine($" into group {_group} GVC:{_mainBlock.GroupValidCount}");
            SP2_Debugger.PrintLine($"            Removed {_allRecords.Count} records from group {_mergedGroup}");

            {
                SP2_Debugger.Print($"      M{_group}({_mainBlock.ValidCount})");

                int _debugPtr = _mainBlock.NextPtr;

                while (_debugPtr >= 0)
                {
                    var _block = overflowFile.ReadBlock(_debugPtr);

                    SP2_Debugger.Print($"->{_debugPtr}({_block.ValidCount})");

                    _debugPtr = _block.NextPtr;
                }

                SP2_Debugger.PrintLine();
            }

            // načítanie preplňujúcich blokov cieľovej skupiny
            _currPtr = _mainBlock.NextPtr;

            while (_currPtr >= 0)
            {
                var _block = overflowFile.ReadBlock(_currPtr);

                if (_block == null)
                {
                    throw new Exception($"Failed to read block ({_currPtr}).");
                }

                _blocksDict.Add(_currPtr, _block);
                _blocksToWrite.Push((_currPtr, _block));

                _currPtr = _block.NextPtr;
            }

            // vloženie záznamov
            foreach (var _record in _allRecords)
            {
                _mainBlock.GroupValidCount++;

                if (_mainBlock.ValidCount < mainFile.BlockingFactor) // vloženie do primárneho súboru
                {
                    _mainBlock.Insert(_record);
                    mainFile.TotalRecords++;
                }
                else
                {
                    if (_mainBlock.NextPtr < 0) // preplňujúci blok neexistuje
                    {
                        _mainBlock.OverflowBlockCount++;
                        if (_usedBlocksStack.Count > 0)
                        {
                            // využitie existujúceho preplňujúceho bloku
                            var _indexedBlock = _usedBlocksStack.Pop();
                            var _newBlock = _indexedBlock.block;

                            _newBlock.Insert(_record);
                            overflowFile.TotalRecords++;
                            _newBlock.NextPtr = -1;
                            _mainBlock.NextPtr = _indexedBlock.index;
                        }
                        else
                        {
                            // vytvorenie nového preplňujúceho bloku
                            int _newPtr = overflowFile.Insert(_record, out var _newBlock, true);

                            _blocksToWrite.Push((_newPtr, _newBlock));
                            _blocksDict.Add(_newPtr, _newBlock);

                            _newBlock.NextPtr = -1;
                            _mainBlock.NextPtr = _newPtr;
                        }
                    }
                    else // preplňujúci blok existuje
                    {
                        _currPtr = _mainBlock.NextPtr;
                        var _block = _blocksDict[_currPtr];

                        while (_currPtr >= 0) //nájdenie posledného alebo prvého voľného preplňujúceho bloku
                        {
                            if (_block == null)
                            {
                                throw new Exception($"Failed to read block ({_currPtr}).");
                            }

                            if (_block.NextPtr < 0 || _block.ValidCount < overflowFile.BlockingFactor)
                            {
                                break;
                            }

                            _currPtr = _block.NextPtr;

                            _block = _blocksDict[_currPtr];
                        }

                        if (_block == null)
                        {
                            throw new Exception($"Failed to read block ({_currPtr}).");
                        }

                        if (_block.ValidCount < overflowFile.BlockingFactor)
                        {
                            _block.Insert(_record);
                            overflowFile.TotalRecords++;
                        }
                        else // pripojenie nového preplňujúceho bloku
                        {
                            _mainBlock.OverflowBlockCount++;
                            if (_usedBlocksStack.Count > 0)
                            {
                                // využitie existujúceho preplňujúceho bloku
                                var _indexedBlock = _usedBlocksStack.Pop();
                                var _newBlock = _indexedBlock.block;

                                _newBlock.Insert(_record);
                                overflowFile.TotalRecords++;

                                _newBlock.NextPtr = -1;
                                _block.NextPtr = _indexedBlock.index;
                            }
                            else
                            {
                                // vytvorenie nového preplňujúceho bloku
                                int _newPtr = overflowFile.Insert(_record, out var _newBlock, true);

                                _blocksToWrite.Push((_newPtr, _newBlock));
                                _blocksDict.Add(_newPtr, _newBlock);

                                _newBlock.NextPtr = -1;
                                _block.NextPtr = _newPtr;
                            }
                        }
                    }
                }
            }

            // uloženie blokov
            mainFile.WriteBlock(_group, _mainBlock);
            mainFile.WriteBlock(_mergedGroup, _mergedMainBlock);

            foreach (var _indexedBlock in _blocksToWrite)
            {
                overflowFile.WriteBlock(_indexedBlock.index, _indexedBlock.block);

                if (_indexedBlock.block.ValidCount < 1)
                {
                    overflowFile.AddEmptyBlock(_indexedBlock.index);
                }
                else
                {
                    overflowFile.RemoveEmptyBlock(_indexedBlock.index);
                }
            }

            AllocatedMainBlocks--;

            if (_reduceBlockCount)
            {
                mainFile.BlockCount /= 2;
            }

            overflowFile.TrimFile();

            SP2_Debugger.PrintLine($"         Merged group {_group} GVC:{_mainBlock.GroupValidCount} OBC: {_mainBlock.OverflowBlockCount}");

            {
                SP2_Debugger.Print($"      M{_group}({_mainBlock.ValidCount})");

                int _debugPtr = _mainBlock.NextPtr;

                while (_debugPtr >= 0)
                {
                    var _block = overflowFile.ReadBlock(_debugPtr);

                    SP2_Debugger.Print($"->{_debugPtr}({_block.ValidCount})");

                    _debugPtr = _block.NextPtr;
                }

                SP2_Debugger.PrintLine();
            }
        }

        public Group_View<HValue>? GetGroupView(int groupIndex)
        {
            var _mainBlock = mainFile.GetBlockView(groupIndex);

            if (_mainBlock == null)
            {
                return null;
            }

            List<Block_View<HValue>> _overflowBlocks = new();

            int _ptr = _mainBlock.NextPtr;

            while (_ptr >= 0)
            {
                var _overflowBlock = overflowFile.GetBlockView(_ptr);

                if (_overflowBlock != null)
                {
                    _overflowBlocks.Add(_overflowBlock);
                    _ptr = _overflowBlock.NextPtr;
                }
                else
                {
                    break;
                }
            }

            return new Group_View<HValue>(_mainBlock, _overflowBlocks);
        }

        public List<HValue> Test_GetAll()
        {
            List<HValue> _allRecords = new();

            for (int i = 0; i < AllocatedMainBlocks; i++)
            {
                var _block = mainFile.ReadBlock(i);

                if (_block == null)
                {
                    continue;
                }

                _allRecords.AddRange(_block.GetAll());
                int _ptr = _block.NextPtr;

                while (_ptr >= 0)
                {
                    var _overflowBlock = overflowFile.ReadBlock(_ptr);

                    if (_overflowBlock != null)
                    {
                        _allRecords.AddRange(_overflowBlock.GetAll());
                        _ptr = _overflowBlock.NextPtr;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            return _allRecords;
        }

        public void Test_PrintGroups()
        {
            for (int i = 0; i < AllocatedMainBlocks; i++)
            {
                Console.WriteLine($"Group {i} status:");
                var _block = mainFile.ReadBlock(i);

                if (_block == null)
                {
                    Console.WriteLine("<missing main block>");
                }
                else
                {
                    int _ptr = i;

                    while (_ptr >= 0)
                    {
                        Console.Write($"[{_ptr};{_block.ValidCount}v] -> ");

                        if (_block.NextPtr < 0)
                        {
                            break;
                        }

                        _ptr = _block.NextPtr;
                        _block = overflowFile.ReadBlock(_ptr);

                        if (_block == null)
                        {
                            Console.Write($"[missing overflow block {_ptr}]");
                            break;
                        }
                    }
                    Console.WriteLine();
                }
            }
        }

        private int GetGroup(int hash)
        {
            int _bitMask = (BASE_GROUP_COUNT << level) - 1; // modulo GroupCount * 2^level pomocou bitového posunu ~ bitová maska, napr.: 8 - 1 = 7 ~ (... 0111), hodnoty od 0 po 7 => to isté ako modulo 8
            int _group = hash & _bitMask;

            if (_group < splitPointer)
            {
                _group = hash & ((_bitMask << 1) + 1); // číslo skupiny cez bitovú masku, rozšírenú o 1 bit, napr.: 7 << 1 = 14, 14 + 1 = 15 ~ (...0 1111), hodnoty od 0 po 15 => to isté ako modulo 16
            }

            return _group;
        }

        private void WriteHeader()
        {
            File.WriteAllLines(filePath, new[]
            {
                $"level={level}",
                $"splitPointer={splitPointer}",
                $"allocatedMainBlocks={AllocatedMainBlocks}"
            });
        }

        private void ReadHeader()
        {
            if (!File.Exists(filePath))
            {
                throw new Exception("Header file missing: " + filePath);
            }

            var _lines = File.ReadAllLines(filePath);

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
                    case "level":
                        level = int.Parse(_value);
                        break;

                    case "splitPointer":
                        splitPointer = int.Parse(_value);
                        break;

                    case "allocatedMainBlocks":
                        AllocatedMainBlocks = int.Parse(_value);
                        break;
                }
            }
        }
    }
}
