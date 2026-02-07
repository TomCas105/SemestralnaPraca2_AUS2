namespace SP2_AUS2_Database.Views
{
    public class PCRTest_View
    {
        public int Number { get; private set; }
        public string PersonID { get; private set; }
        public DateOnly Date { get; set; }
        public TimeOnly Time { get; set; }
        public bool Result { get; set; }
        public double Value { get; set; }
        public string Comment { get; set; }

        public Person_View? Person { get; set; }
        public string ResultListDisplay { get => Result ? "pozitívny" : ""; }
        public string ResultDetailDisplay { get => Result ? "áno" : "nie"; }
        public string ValueDisplay { get => $"{Value:f2}"; }

        public string PersonFirstName { get => Person != null ? Person.FirstName : "Neznámy"; }
        public string PersonLastName { get => Person != null ? Person.LastName : "Neznámy"; }
        public DateOnly PersonDateOfBirth { get => Person != null ? Person.DateOfBirth : default; }

        public int HashCode { get; private set; }

        public PCRTest_View(PCRTest copy)
        {
            Number = copy.Number;
            PersonID = copy.PersonID;
            Date = copy.Date;
            Time = copy.Time;
            Result = copy.Result;
            Value = copy.Value;
            Comment = copy.Comment;
            HashCode = copy.GetHashCode();
        }

        public PCRTest_View(int number, string personID, DateOnly date, TimeOnly time, bool result, double value, string comment)
        {
            Number = number;
            PersonID = personID;
            Date = date;
            Time = time;
            Result = result;
            Value = value;
            Comment = comment;
        }
    }
}
