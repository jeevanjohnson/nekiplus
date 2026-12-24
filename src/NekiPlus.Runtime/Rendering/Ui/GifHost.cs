using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using NekiPlus.Runtime.Pictures;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // neki loads the player's still picture once for each place that shows
    // it. This puts the frames of the player's gif in all of them.
    public static class GifHost
    {
        private static readonly List<WeakReference> Fresh =
            new List<WeakReference>();
        private static readonly List<WeakReference> Moving =
            new List<WeakReference>();

        private static (string Path, DateTime Saved) still;
        private static GifReader? reader;
        private static Bitmap? shown;
        private static bool isTidy;

        // Called when neki has saved a picked picture, before it shows it.
        public static void Picked(string picked, string stillPath)
        {
            Safely(() => GifShelf.Put(picked, stillPath));
        }

        public static void Loaded(object? texture, string path)
        {
            if (texture == null || RenderMode.IsOn
                || !GifShelf.IsStill(path))
            {
                return;
            }
            Safely(() =>
            {
                Follow(path);
                Fresh.Add(new WeakReference(texture));
            });
        }

        // Once a frame, outside of plays.
        public static void Update(GameControls game)
        {
            if (reader == null || reader.HasNothing)
            {
                Fresh.Clear();
                Moving.Clear();
                return;
            }
            Safely(() =>
            {
                Forget(Fresh, game);
                Forget(Moving, game);
                if (Fresh.Count + Moving.Count > 0)
                {
                    ShowNext(reader, game);
                }
            });
        }

        public static void Rest()
        {
            reader?.Rest();
        }

        private static void ShowNext(GifReader from, GameControls game)
        {
            Bitmap? next = from.Take();
            if (next != null)
            {
                shown?.Dispose();
                shown = next;
                Show(Moving, next, game);
            }
            if (shown != null)
            {
                Show(Fresh, shown, game);
                Moving.AddRange(Fresh);
                Fresh.Clear();
            }
        }

        private static void Show(
            List<WeakReference> textures, Bitmap frame, GameControls game)
        {
            foreach (WeakReference texture in textures)
            {
                if (texture.Target is object target)
                {
                    game.PutPicture(target, frame);
                }
            }
        }

        // neki drops a texture that was not drawn for a while. A dropped one
        // has no size, and one of another size is not neki's own still.
        private static void Forget(
            List<WeakReference> textures, GameControls game)
        {
            textures.RemoveAll(texture => !(texture.Target is object target
                && game.SizeOf(target)
                    == new Size(SmallGif.Side, SmallGif.Side)));
        }

        // The same file can hold another picture after a new pick.
        private static void Follow(string path)
        {
            (string, DateTime) now = (path, File.GetLastWriteTimeUtc(path));
            if (reader != null && still == now)
            {
                return;
            }
            Stop();
            still = now;
            reader = new GifReader(path);
            Tidy(Path.GetDirectoryName(path)!);
        }

        private static void Tidy(string folder)
        {
            if (isTidy)
            {
                return;
            }
            isTidy = true;
            ThreadPool.QueueUserWorkItem(_ =>
                Try(() => GifShelf.DropUnused(folder)));
        }

        private static void Stop()
        {
            reader?.Dispose();
            reader = null;
            shown?.Dispose();
            shown = null;
            Fresh.Clear();
            Moving.Clear();
        }

        // Whatever goes wrong, neki goes on with its still picture.
        private static void Safely(Action action)
        {
            if (!Try(action))
            {
                Stop();
            }
        }

        private static bool Try(Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
