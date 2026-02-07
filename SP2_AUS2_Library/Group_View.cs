namespace SP2_AUS2_Library
{
    public class Group_View<BValue>
    {
        public Block_View<BValue> MainBlock { get; private set; }
        public int Index { get => MainBlock.BlockIndex; }
        public List<Block_View<BValue>> OverflowBlocks { get; private set; }
        public int OverflowBlockCount { get => OverflowBlocks.Count; }
        public bool HasSplitPointer { get; set; } = false;

        public Group_View(Block_View<BValue> mainBlock, List<Block_View<BValue>> overflowBlocks)
        {
            MainBlock = mainBlock;
            OverflowBlocks = overflowBlocks;
        }
    }
}
