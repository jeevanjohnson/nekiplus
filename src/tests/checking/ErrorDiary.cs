using System;
using System.IO;
using System.Runtime.ExceptionServices;

// .NET loads this beside neki, which closes without a word when it crashes.
public sealed class ErrorDiary : AppDomainManager
{
    private const string FileVariable = "NEKIPLUS_ERROR_DIARY";
    private const int MostErrors = 500;

    [ThreadStatic]
    private static bool isWriting;

    private readonly object door = new object();
    private int count;

    public override void InitializeNewDomain(AppDomainSetup setup)
    {
        AppDomain.CurrentDomain.FirstChanceException += Write;
    }

    private void Write(object sender, FirstChanceExceptionEventArgs thrown)
    {
        if (isWriting || count >= MostErrors)
        {
            return;
        }
        isWriting = true;
        try
        {
            lock (door)
            {
                count++;
                File.AppendAllText(Environment.GetEnvironmentVariable(FileVariable),
                    "ERROR " + thrown.Exception.GetType().Name + ": "
                    + thrown.Exception.Message + Environment.NewLine
                    + Environment.StackTrace + Environment.NewLine);
            }
        }
        finally
        {
            isWriting = false;
        }
    }
}
