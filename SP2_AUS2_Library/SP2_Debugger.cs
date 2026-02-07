namespace SP2_AUS2_Library
{
    public static class SP2_Debugger
    {
        public static bool Enabled = true;

        public static List<string>? logs;

        public static void Print(string message = "")
        {
            if (logs == null)
            {
                logs = new List<string>();
            }

            if (Enabled)
            {
                //Console.Write(message);
                if (logs.Count < 1)
                {
                    logs.Add(message);
                }
                else
                {
                    logs[logs.Count - 1] = logs[logs.Count - 1] + message;
                }
            }
        }

        public static void PrintLine(string message = "")
        {
            if (logs == null)
            {
                logs = new List<string>();
            }

            if (Enabled)
            {
                //Console.WriteLine(message);
                if (logs.Count < 1)
                {
                    logs.Add(message);
                }
                else
                {
                    logs[logs.Count - 1] = logs[logs.Count - 1] + message;
                    logs.Add("");
                }
            }
        }

        public static void Restart()
        {
            logs = new List<string>();
        }

        public static void PrintLogs()
        {
            if (logs == null)
            {
                return;
            }

            foreach (string log in logs)
            {
                Console.WriteLine(log);
            }
        }
    }
}
