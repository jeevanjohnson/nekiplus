using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace NekiPlus.Runtime.Rendering.Remote
{
    public sealed class RemoteCommands
    {
        private const string Done = "ok";

        private readonly Dictionary<string, Func<string, string>> commands;

        public RemoteCommands(
            GameView game, RemoteWindow window, RemoteScreen screen)
        {
            RemoteMouse mouse = new RemoteMouse(window);
            RemoteKeys keys = new RemoteKeys(window);
            commands = new Dictionary<string, Func<string, string>>
            {
                ["screen"] = _ => game.Mode,
                ["picture"] = path => InWords(screen.Save(path)),
                ["move"] = Quietly(place => mouse.Move(ReadPlace(place))),
                ["press"] = Quietly(mouse.Press),
                ["release"] = Quietly(mouse.Release),
                ["wheel"] = Quietly(steps => mouse.Turn(ReadNumber(steps))),
                ["keydown"] = Quietly(key => keys.Press(ReadNumber(key))),
                ["keyup"] = Quietly(key => keys.Release(ReadNumber(key))),
                ["back"] = Quietly(_ => window.AskToClose()),
            };
        }

        public string Obey(string line)
        {
            string[] parts = line.Split(new[] { ' ' }, 2);
            string details = parts.Length > 1 ? parts[1] : string.Empty;
            if (!commands.TryGetValue(
                parts[0], out Func<string, string>? command))
            {
                return $"wrong no command '{parts[0]}'";
            }
            try
            {
                return $"{Done} {command(details)}".TrimEnd();
            }
            catch (FormatException problem)
            {
                return $"wrong {problem.Message}";
            }
        }

        private static Func<string, string> Quietly(Action<string> action)
        {
            return details =>
            {
                action(details);
                return string.Empty;
            };
        }

        private static Point ReadPlace(string text)
        {
            string[] parts = text.Split(' ');
            return parts.Length == 2
                ? new Point(ReadNumber(parts[0]), ReadNumber(parts[1]))
                : throw new FormatException("a place is two numbers");
        }

        private static int ReadNumber(string text)
        {
            return int.TryParse(text, NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out int number)
                ? number
                : throw new FormatException($"'{text}' is not a number");
        }

        private static string InWords(Size size)
        {
            return $"{size.Width} {size.Height}";
        }
    }
}
