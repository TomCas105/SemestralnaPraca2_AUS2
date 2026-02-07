using SP2_AUS2_Database;
using SP2_AUS2_Library;
using System;
using System.Collections.Generic;

public static class HeapTester
{
    private static Random rnd = new();

    public static void RunHeapTester(int recordCount, string path, bool init)
    {
        HeapFile<PCRTest> heap;

        if (init)
        {
            heap = new HeapFile<PCRTest>(path, 4096); // napr. 4 KB
            Console.WriteLine("New HeapFile created.");
        }
        else
        {
            heap = HeapFile<PCRTest>.LoadFrom(path);
            Console.WriteLine("Existing HeapFile loaded.");
        }

        List<(int block, PCRTest test)> tests = new();

        // INITIAL INSERT
        if (init)
        {
            Console.WriteLine("\nINSERTING RECORDS...");

            for (int i = 0; i < recordCount; i++)
            {
                var t = GenerateTest(i + 1);

                int block = heap.Insert(t);
                tests.Add((block, t));
            }

            Console.WriteLine($"Insert complete. Total records: {heap.TotalRecords}");
        }
        else
        {
            Console.WriteLine("\nLOADING RECORDS FROM BLOCKS...");
            for (int b = 0; b < heap.BlockCount; b++)
            {
                var recs = heap.GetAll(b);
                foreach (var r in recs)
                {
                    tests.Add((b, r));
                }
            }
            Console.WriteLine($"Loaded {tests.Count} records from heap.");
        }

        heap.Close();
        heap = HeapFile<PCRTest>.LoadFrom(path);
        Console.WriteLine("\nHeapFile reopened.");

        // GET TEST
        Console.WriteLine("\nTESTING GET...");
        int found = 0;

        foreach (var pair in tests)
        {
            var res = heap.Get(pair.block, pair.test);
            if (res != null)
                found++;
        }

        Console.WriteLine($"Get complete. Found {found} / {tests.Count}");

        // DELETE HALF
        Console.WriteLine("\nDELETING HALF OF RECORDS...");
        var toDelete = new List<(int block, PCRTest test)>();
        for (int i = 0; i < tests.Count; i += 2)
            toDelete.Add(tests[i]);

        int deleted = 0;
        foreach (var del in toDelete)
        {
            if (heap.Delete(del.block, del.test))
                deleted++;
        }

        Console.WriteLine($"Deleted {deleted} / {toDelete.Count}");

        heap.Close();
        heap = HeapFile<PCRTest>.LoadFrom(path);
        Console.WriteLine("\nHeapFile reopened.");

        // VERIFY DELETED
        Console.WriteLine("\nVERIFY DELETED...");
        int stillFound = 0;
        foreach (var del in toDelete)
        {
            if (heap.Get(del.block, del.test) != null)
                stillFound++;
        }
        Console.WriteLine($"Deleted records still found: {stillFound}");

        heap.Close();
        heap = HeapFile<PCRTest>.LoadFrom(path);
        Console.WriteLine("\nHeapFile reopened.");

        // FINAL STATS
        Console.WriteLine("\nFINAL HEAPFILE STATS:");
        Console.WriteLine($"Block count: {heap.BlockCount}");
        Console.WriteLine($"Blocking factor: {heap.BlockingFactor}");
        Console.WriteLine($"Total records: {heap.TotalRecords}");
        Console.WriteLine($"Empty blocks: {string.Join(",", heap.EmptyBlocks)}");
        Console.WriteLine($"Partially used blocks: {string.Join(",", heap.PartiallyEmptyBlocks)}");

        //Print all blocks
        var blockViews = heap.GetBlockViews();
        for (int i = 0; i < blockViews.Length; i++)
        {
            var bv = blockViews[i];
            Console.WriteLine($"\nBlock {i}: Valid={bv.ValidCount}, GroupValid={bv.GroupValidCount}, Overflow={bv.OverflowBlockCount}, NextPtr={bv.NextPtr}");
            var recs = heap.GetAll(i);
            foreach (var r in recs)
            {
                Console.WriteLine($"  {r}");
            }
        }

        heap.Close();
        Console.WriteLine("\nTEST COMPLETE.");
    }

    // Helper for generating PCRTests
    private static PCRTest GenerateTest(int number)
    {
        string pid = (rnd.Next() % 1_000_000).ToString();
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(-rnd.Next(2000)));
        var time = new TimeOnly(rnd.Next(0, 24), rnd.Next(0, 60), rnd.Next(0, 60));
        bool result = rnd.Next(2) == 0;
        double value = (rnd.NextDouble() * 40.0);

        string comment = $"CMT{rnd.Next(1000)}";

        return new PCRTest(number, pid, date, time, result, value, comment);
    }
}
