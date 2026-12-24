using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

public static class StandIn
{
    [STAThread]
    public static void Main()
    {
        string folder = AppDomain.CurrentDomain.BaseDirectory;
        string plan = File.ReadAllText(Path.Combine(folder, "stand-in.txt")).Trim();
        File.WriteAllText(Path.Combine(folder, "updated-to.txt"),
            Environment.GetEnvironmentVariable("NEKIPLUS_UPDATED_TO"));
        if (plan == "close")
        {
            Thread.Sleep(500);
            return;
        }
        Thread.Sleep(int.Parse(plan));
        Application.Run(new Form { Text = "stand-in" });
    }
}
