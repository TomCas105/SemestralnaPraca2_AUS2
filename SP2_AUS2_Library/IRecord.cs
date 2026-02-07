namespace SP2_AUS2_Library
{
    public interface IRecord<T> where T : IRecord<T>
    {
        public int ByteSize { get; }
        public byte[] GetBytes();
        public static abstract T FromBytes(byte[] bytes);
        public bool Equals(T other);
    }
}
