using System.Globalization;

namespace NekiPlus.Core.Launching;

// How long neki took to open last time, kept next to the patched game.
public sealed class OpenTime
{
    public static readonly TimeSpan WindowGuess = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan MenuGuess = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan Shortest = TimeSpan.FromSeconds(0.5);
    public static readonly TimeSpan Longest = TimeSpan.FromSeconds(60);

    private const string WindowFile = "window-open-seconds.txt";
    private const string MenuFile = "menu-open-seconds.txt";
    private readonly string path;
    private readonly TimeSpan guess;

    public OpenTime(string gameFolder, OpenGoal goal)
    {
        bool isMenu = goal == OpenGoal.MainMenu;
        path = Path.Combine(gameFolder, isMenu ? MenuFile : WindowFile);
        guess = isMenu ? MenuGuess : WindowGuess;
    }

    public TimeSpan Load()
    {
        string text = ReadText();
        NumberStyles style = NumberStyles.Float;
        CultureInfo culture = CultureInfo.InvariantCulture;
        bool isNumber = double.TryParse(text, style, culture, out double seconds);
        if (!isNumber || !double.IsFinite(seconds))
        {
            return guess;
        }
        double kept = Math.Clamp(seconds, Shortest.TotalSeconds, Longest.TotalSeconds);
        return TimeSpan.FromSeconds(kept);
    }

    public void Save(TimeSpan time)
    {
        string text = time.TotalSeconds.ToString("0.00", CultureInfo.InvariantCulture);
        try
        {
            File.WriteAllText(path, text);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Only the next estimate suffers, and the game is already open.
        }
    }

    private string ReadText()
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : "";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return "";
        }
    }
}
