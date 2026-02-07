namespace SP2_AUS2_Database.Views
{
    public class Group_View
    {
        public Block_View MainBlock { get; private set; }
        public int GroupIndex { get => MainBlock.BlockIndex; }
        public string GroupIndexToString { get => GroupIndex + (HasSplitPointer ? "<-" : ""); }
        public List<Block_View> OverflowBlocks { get; private set; }
        public int OverflowBlockCount { get => MainBlock.OverflowBlockCount; }
        public int GroupValidCount { get => MainBlock.GroupValidCount; }
        public bool HasSplitPointer { get; private set; }
        public string GroupChainToString
        {
            get
            {
                string chain = MainBlock.BlockIndex.ToString();
                OverflowBlocks.ForEach(block => chain += "->" + block.BlockIndex.ToString());
                return chain;
            }
        }

        public Group_View(SP2_AUS2_Library.Group_View<Person> copy)
        {
            MainBlock = new(copy.MainBlock);
            OverflowBlocks = new List<Block_View>();
            copy.OverflowBlocks.ForEach(block => OverflowBlocks.Add(new Block_View(block)));
            HasSplitPointer = copy.HasSplitPointer;
        }
    }
}
