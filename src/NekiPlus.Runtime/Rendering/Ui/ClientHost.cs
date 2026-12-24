using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public static class ClientHost
    {
        private const string LogName = "nekiplus renders.log";

        private static readonly Stopwatch SinceMouseHeld =
            Stopwatch.StartNew();

        private static Overlay? overlay;
        private static InputFilter? input;
        private static GameControls? controls;
        private static bool holdsKeys;
        private static bool isBroken;

        private static bool ShowsRenderScreen =>
            overlay?.ShowsRenderScreen == true;

        public static void Draw()
        {
            Safely(() => Ready().Draw());
        }

        public static bool MouseInWindow(bool isInside)
        {
            return isInside && overlay?.HoldsMouse != true;
        }

        public static bool KeepsMusicOff()
        {
            return ShowsRenderScreen;
        }

        public static bool WindowsCursor(bool wanted)
        {
            return wanted || ShowsRenderScreen;
        }

        public static bool GameCursor(bool wanted)
        {
            return wanted && !ShowsRenderScreen;
        }

        // neki counts no mouse moves while the overlay holds the mouse, and
        // its main menu hides a cursor that looks left alone.
        public static int CursorIdleTime(int milliseconds)
        {
            if (overlay?.HoldsMouse == true)
            {
                SinceMouseHeld.Restart();
            }
            return (int)Math.Min(
                milliseconds, SinceMouseHeld.ElapsedMilliseconds);
        }

        // The key that closed a window stays hidden until it is let go.
        public static void FilterKeys(byte[] keys)
        {
            bool isOpen = overlay?.IsOpen == true;
            holdsKeys = isOpen || (holdsKeys && keys.Any(IsDown));
            if (holdsKeys)
            {
                Array.Clear(keys, 0, keys.Length);
            }
        }

        public static bool StaysOpen(int wantedMode)
        {
            bool stays = false;
            Safely(() => stays = overlay != null
                && Controls().IsExit(wantedMode)
                && overlay.AsksBeforeExit());
            return stays;
        }

        public static bool AsksBeforeExit()
        {
            bool asks = false;
            Safely(() => asks = overlay?.AsksBeforeExit() == true);
            return asks;
        }

        public static void AddScoreButton(object dialog, object score)
        {
            Safely(() =>
            {
                if (Controls().MayHaveReplay(score))
                {
                    Controls().AddButton(dialog, "Render score",
                        GameTheme.Pink, () => OpenOrFetch(score));
                }
            });
        }

        public static void AddResultsButton(
            object layer, object score, object? watchButton)
        {
            Safely(() => Ready().AddResultsButton(
                layer, score, watchButton != null));
        }

        public static IEnumerable<T> WithSection<T>(
            IEnumerable<T> sections)
        {
            IEnumerable<T> all = sections;
            Safely(() => all = sections
                .Concat(new[] { (T)Ready().Options.Section() })
                .ToArray());
            return all;
        }

        public static IEnumerable<T> WithLogoButton<T>(
            IEnumerable<T> options)
        {
            IEnumerable<T> all = options;
            Safely(() => all = options
                .Concat(new[] { (T)Ready().LogoButton() })
                .ToArray());
            return all;
        }

        public static void AddFriendsButton(object layer)
        {
            Safely(() => Ready().FriendsButton.AddTo(layer));
        }

        // The note under an empty friend ranking calls this when clicked.
        public static void OpenFriends(object sender, EventArgs click)
        {
            Safely(() => Ready().OpenFriends());
        }

        private static bool IsDown(byte key)
        {
            const int downBit = 0x80;
            return (key & downBit) != 0;
        }

        private static void OpenOrFetch(object score)
        {
            Safely(() => Ready().OpenOrFetch(score));
        }

        private static GameControls Controls()
        {
            return controls ??= new GameControls(
                GameMembers.Load(Assembly.GetEntryAssembly()!));
        }

        private static Overlay Ready()
        {
            if (overlay == null)
            {
                overlay = new Overlay(Controls());
                input = new InputFilter(overlay);
                Application.AddMessageFilter(input);
            }
            return overlay;
        }

        // A broken overlay must never take the player's game down.
        private static void Safely(Action action)
        {
            if (isBroken || RenderMode.IsOn)
            {
                return;
            }
            try
            {
                action();
            }
            catch (Exception problem)
            {
                isBroken = true;
                overlay = null;
                Application.RemoveMessageFilter(input);
                Write(problem);
            }
        }

        private static void Write(Exception problem)
        {
            string folder = Path.GetDirectoryName(
                Assembly.GetEntryAssembly()!.Location)!;
            try
            {
                File.AppendAllText(Path.Combine(folder, LogName),
                    DateTime.Now + Environment.NewLine
                        + problem + Environment.NewLine);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
