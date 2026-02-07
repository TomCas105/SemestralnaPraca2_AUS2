using SP2_AUS2_Database;
using System.IO;

namespace SP2_AUS2_Tester
{
    public class DatabaseTester
    {
        private static Random rnd = Random.Shared;

        public static bool RunTester(Database database, int personCount, int testCountPerPerson, bool init)
        {
            var insertedPersons = new List<Person>();
            var insertedTests = new List<PCRTest>();

            Console.WriteLine("=== DATABASE TESTER START ===");

            if (init)
            {

                // INSERT PERSONS
                for (int i = 1; i <= personCount; i++)
                {
                    var dob = DateOnly.FromDateTime(DateTime.Today.AddDays(-rnd.Next(365 * 10, 365 * 60)));
                    var person = new Person(database.PersonIDCounter++, $"FN{i}", $"LN{i}", dob);

                    database.InsertPerson(person);
                    insertedPersons.Add(person);

                    // INSERT RANDOM TESTS FOR THIS PERSON
                    int testsToInsert = rnd.Next(0, testCountPerPerson + 1);
                    for (int t = 0; t < testsToInsert; t++)
                    {
                        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(-rnd.Next(0, 365)));
                        var time = TimeOnly.FromDateTime(DateTime.Now);
                        var result = rnd.NextDouble() > 0.5;
                        var value = rnd.NextDouble() * 100;
                        string comment = $"Test{t + 1}";

                        var test = new PCRTest(database.PCRTestIDCounter++, person.ID, date, time, result, value, comment);
                        if (database.InsertTest(test))
                        {
                            insertedTests.Add(test);
                        }
                    }
                }

            }
            else
            {
                var persons = database.GetAllPersons();
                persons.Sort((a, b) => a.ID.CompareTo(b.ID));

                insertedPersons.AddRange(persons.Select(p => new Person(p.ID, p.FirstName, p.LastName, p.DateOfBirth)));

                foreach (var person in insertedPersons)
                {
                    if (database.Task7_GetPerson(person.ID) == null)
                    {
                        Console.WriteLine("  ERROR: Person not found after insert: " + person.ID);
                    }
                }

                Console.WriteLine($"Loaded {insertedPersons.Count} persons from database.");

                int testCnt = 1;

                var tests = database.GetAllPCRTests();
                tests.Sort((a, b) => a.Number.CompareTo(b.Number));

                insertedTests.AddRange(tests.Select(t => new PCRTest(t.Number, t.PersonID, t.Date, t.Time, t.Result, t.Value, t.Comment)));

                Console.WriteLine($"Loaded {insertedTests.Count} tests from database.");
            }

            Console.WriteLine($"Inserted {insertedPersons.Count} persons and {insertedTests.Count} tests.");

            // CLOSE AND REOPEN DATABASE
            var path = database.path + ".database";
            database.CloseDatabase();
            database.OpenDatabase(path);
            Console.WriteLine("Database reopened.");

            // GET ALL PERSONS
            int foundPersons = 0;
            foreach (var p in insertedPersons)
            {
                var pv = database.Task7_GetPerson(p.ID);
                if (pv != null)
                {
                    foundPersons++;
                }
                else
                {
                    Console.WriteLine($"Person NOT FOUND: {p.ID}({p.ID.Length})");
                }
            }
            Console.WriteLine($"GET ALL PERSONS: {foundPersons}/{insertedPersons.Count} found.");

            // CLOSE AND REOPEN DATABASE
            path = database.path + ".database";
            database.CloseDatabase();
            database.OpenDatabase(path);
            Console.WriteLine("Database reopened.");

            // GET ALL TESTS
            int foundTests = 0;
            foreach (var t in insertedTests)
            {
                var tv = database.Task8_GetPCRTest(t.Number);
                if (tv != null)
                {
                    foundTests++;
                }
                else
                {
                    Console.WriteLine("Test NOT FOUND: " + t.Number);
                }
            }
            Console.WriteLine($"GET ALL TESTS: {foundTests}/{insertedTests.Count} found.");

            // CLOSE AND REOPEN DATABASE
            path = database.path + ".database";
            database.CloseDatabase();
            database.OpenDatabase(path);
            Console.WriteLine("Database reopened.");

            // DELETE HALF OF PERSONS
            List<Person> personsToDelete = [.. insertedPersons];
            List<Person> personsDeleted = new();
            int deletedCount = 0;
            while (deletedCount < insertedPersons.Count / 2)
            {
                var p = personsToDelete[Random.Shared.Next() % personsToDelete.Count];
                if (database.Task6_DeletePerson(p.ID))
                {
                    deletedCount++;
                    personsToDelete.Remove(p);
                }
                else
                {
                    Console.WriteLine("Failed to delete person: " + p.ID);
                }
            }
            Console.WriteLine($"Deleted {deletedCount}/{insertedPersons.Count} persons (and their tests).");

            // CLOSE AND REOPEN DATABASE
            path = database.path + ".database";
            database.CloseDatabase();
            database.OpenDatabase(path);
            Console.WriteLine("Database reopened.");

            // CHECK DELETED PERSONS
            int stillFoundDeleted = 0;
            foreach (var p in personsDeleted)
            {
                if (database.Task7_GetPerson(p.ID) != null)
                {
                    stillFoundDeleted++;
                    Console.WriteLine("Deleted person still found: " + p.ID);
                }
            }
            Console.WriteLine($"Deleted persons still found: {stillFoundDeleted}/{personsDeleted.Count}");

            // CLOSE AND REOPEN DATABASE
            path = database.path + ".database";
            database.CloseDatabase();
            database.OpenDatabase(path);
            Console.WriteLine("Database reopened.");

            // CHECK REMAINING PERSONS
            int remainingFound = 0;
            foreach (var p in personsToDelete)
            {
                if (database.Task7_GetPerson(p.ID) != null)
                {
                    remainingFound++;
                }
                else
                {
                    Console.WriteLine("Remaining person NOT found: " + p.ID);
                }
            }
            Console.WriteLine($"Remaining persons found: {remainingFound}/{insertedPersons.Count / 2}");

            // CLOSE AND REOPEN DATABASE
            path = database.path + ".database";
            database.CloseDatabase();
            database.OpenDatabase(path);
            Console.WriteLine("Database reopened.");

            // CHECK REMAINING PERSONS
            remainingFound = 0;
            foreach (var p in personsToDelete)
            {
                if (database.Task7_GetPerson(p.ID) != null)
                {
                    remainingFound++;
                }
            }

            Console.WriteLine("=== DATABASE TESTER COMPLETE ===");
            return remainingFound == insertedPersons.Count / 2;
        }
    }
}
