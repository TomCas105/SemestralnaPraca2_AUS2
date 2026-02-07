namespace SP2_AUS2_Database.Views
{
    public class Person_View
    {
        public int Index { get; private set; }
        public string Valid { get; private set; }
        public string ID { get; private set; }

        public string FirstName { get; set; }

        public string LastName { get; set; }

        public DateOnly DateOfBirth { get; set; }

        public List<int> Tests { get; private set; }

        public string TestsToString { get => string.Join(", ", Tests); }

        public int HashCode { get; private set; }

        public Person_View(Person copy)
        {
            ID = new string(copy.ID);
            FirstName = new string(copy.FirstName);
            LastName = new string(copy.LastName);
            DateOfBirth = copy.DateOfBirth;
            Index = 0;
            Valid = "";
            Tests = new(copy.Tests);
            HashCode = copy.GetHashCode();
        }

        public Person_View(int index, bool valid, Person copy)
        {
            Index = index;
            ID = new string(copy.ID);
            FirstName = new string(copy.FirstName);
            LastName = new string(copy.LastName);
            DateOfBirth = copy.DateOfBirth;
            Valid = valid ? "platný" : "neplatný";
            Tests = new(copy.Tests);
            HashCode = copy.GetHashCode();
        }

        public override string ToString()
        {
            return $"{ID,-10} {FirstName} {LastName} {DateOfBirth}";
        }
    }
}
