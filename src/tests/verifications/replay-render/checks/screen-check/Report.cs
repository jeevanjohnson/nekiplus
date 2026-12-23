using System;

namespace ScreenCheck
{
    public sealed class Report
    {
        public int Failures { get; private set; }

        public void Check(string name, bool passed, string detail)
        {
            Failures += passed ? 0 : 1;
            Console.WriteLine((passed ? "PASS " : "FAIL ") + name + " " + detail);
        }
    }
}
