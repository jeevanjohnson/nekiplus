using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Video;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class RenderScreen : IPage
    {
        private const float SideUnits = 296f;
        private const float SideEdgeUnits = 14f;
        private const float TopEdgeUnits = 10f;
        private const float GapUnits = 7f;
        private const float RoundUnits = 8f;
        private const float MapPictureLight = 0.35f;

        private readonly Studio studio;
        private readonly RenderQueue queue;
        private readonly Action close;
        private readonly ChoiceMenu menu = new ChoiceMenu();
        private readonly Backdrop backdrop = new Backdrop();
        private readonly TitleLine title;
        private readonly WavePanel wave;
        private readonly SidePanel side;
        private readonly Surface message;
        private readonly ApplyBar applyBar;
        private readonly Picture replay = new Picture();
        private readonly Picture map = new Picture();
        private readonly SurfaceGroup settingSurfaces;
        private SurfaceGroup surfaces;
        private ProgressPanel? progress;
        private RenderTask? task;
        private Size size;
        private float unit;
        private RectangleF play;
        private bool knowsTools;
        private string shownProblem = string.Empty;
        private string shownSlowWords = string.Empty;

        public RenderScreen(GameFiles files, LiveSettings settings,
            RenderQueue queue, Task<RenderTools> tools,
            ScoreMap score, RenderChoices choices, LookShelf shelf,
            Size size, Action close)
        {
            this.queue = queue;
            this.close = close;
            Measure(size);
            studio = new Studio(files, settings, queue, tools,
                score, choices, shelf.Board, () => PreviewSize(choices));
            title = new TitleLine(score, close);
            wave = new WavePanel(studio);
            side = new SidePanel(
                studio, files, settings, shelf, menu, Render);
            applyBar = new ApplyBar(studio.Player);
            message = new Surface(PaintMessage);
            wave.ClipChanged += side.Surface.Change;
            settingSurfaces = new SurfaceGroup(
                new[] { title.Surface, message }
                    .Concat(wave.Surfaces)
                    .Concat(new[] { side.Surface, menu.Surface })
                    .ToArray());
            surfaces = settingSurfaces;
            studio.CheckDisk();
            Place();
            MapPicture.LoadInto(map, score.Map.PicturePath);
        }

        public void Draw(Stage stage)
        {
            if (stage.Size != size)
            {
                Measure(stage.Size);
                Place();
            }
            Update();
            backdrop.Draw(stage);
            title.Surface.Draw(stage, unit);
            DrawReplay(stage);
            if (task == null)
            {
                DrawSettings(stage);
            }
            else
            {
                progress!.Draw(stage, unit);
            }
        }

        public void MouseDown(PointF point)
        {
            bool isElsewhere = menu.IsOpen
                && !menu.Surface.Place.Contains(Point.Round(point));
            if (isElsewhere)
            {
                menu.Close();
                return;
            }
            if (task != null || menu.IsOpen || !wave.MouseDown(point))
            {
                surfaces.MouseDown(point);
            }
        }

        public void MouseMove(PointF point)
        {
            if (task != null || menu.IsOpen || !wave.MouseMove(point))
            {
                surfaces.MouseMove(point);
            }
        }

        public void MouseUp()
        {
            wave.MouseUp();
            surfaces.MouseUp();
        }

        public void Wheel(PointF point, int clicks, bool withControl)
        {
            if (menu.IsOpen)
            {
                menu.Wheel(clicks);
            }
            else if (task != null)
            {
                return;
            }
            else if (side.Surface.Place.Contains(Point.Round(point)))
            {
                side.Wheel(clicks);
            }
            else
            {
                wave.Wheel(point, clicks, withControl);
            }
        }

        public void KeyDown(Keys key)
        {
            bool isTyped = task == null && !menu.IsOpen
                && side.KeyDown(key);
            if (isTyped)
            {
                return;
            }
            if (key == Keys.Escape)
            {
                LeaveMenuOrScreen();
            }
            else if (key == Keys.Space && task == null)
            {
                studio.Player.TogglePause();
            }
        }

        public void Closed()
        {
            studio.Dispose();
            settingSurfaces.Dispose();
            progress?.Surface.Dispose();
            wave.Dispose();
            side.Dispose();
            backdrop.Dispose();
            applyBar.Dispose();
            replay.Dispose();
            map.Dispose();
        }

        private void LeaveMenuOrScreen()
        {
            if (menu.IsOpen)
            {
                menu.Close();
                return;
            }
            close();
        }

        private void Render()
        {
            task = studio.Render();
            studio.Player.Dispose();
            progress = new ProgressPanel(task, close, Cancel);
            menu.Close();
            surfaces = new SurfaceGroup(title.Surface, progress.Surface);
            Place();
        }

        private void Cancel()
        {
            queue.Remove(task!);
            close();
        }

        private void Update()
        {
            if (task != null)
            {
                progress!.Update();
                return;
            }
            bool hasTools = studio.Tools != null;
            string problem = studio.Player.Problem ?? string.Empty;
            string slowWords = SlowWords.Of(studio.Player);
            bool hasNews = studio.Update() || hasTools != knowsTools
                || problem != shownProblem || slowWords != shownSlowWords;
            knowsTools = hasTools;
            shownProblem = problem;
            shownSlowWords = slowWords;
            if (hasNews)
            {
                side.Surface.Change();
            }
            wave.Update();
        }

        private void DrawSettings(Stage stage)
        {
            wave.Draw(stage, unit);
            side.Draw(stage);
            menu.Surface.Draw(stage, unit);
        }

        // The last preview picture stays until the render sends its first.
        private void DrawReplay(Stage stage)
        {
            PictureShare? pictures = task == null
                ? studio.Player.Pictures : task.Pictures;
            if (pictures != null && pictures.Number > 0)
            {
                replay.Take(pictures);
            }
            if (!replay.IsEmpty)
            {
                RectangleF picture = Fit(replay.Width, replay.Height);
                stage.Show(replay, picture, RoundUnits * unit);
                if (task == null)
                {
                    applyBar.Draw(stage, picture, unit);
                }
                return;
            }
            stage.Show(map, Fit(map.Width, map.Height),
                RoundUnits * unit, MapPictureLight);
            message.Draw(stage, unit);
        }

        private void PaintMessage(Painter painter)
        {
            painter.Text("loading the replay…", painter.Place,
                Theme.Text, StringAlignment.Center);
        }

        private RectangleF Fit(int width, int height)
        {
            if (width == 0 || height == 0)
            {
                return RectangleF.Empty;
            }
            float scale = Math.Min(
                play.Width / width, play.Height / height);
            float shownWidth = width * scale;
            float shownHeight = height * scale;
            return new RectangleF(
                play.X + ((play.Width - shownWidth) / 2),
                play.Y + ((play.Height - shownHeight) / 2),
                shownWidth, shownHeight);
        }

        private (int, int) PreviewSize(RenderChoices choices)
        {
            RectangleF box = Fit(choices.Width, choices.Height);
            float growth = Math.Max(1f, Math.Max(
                RenderChoices.LeastWidth / box.Width,
                RenderChoices.LeastHeight / box.Height));
            int width = Math.Min(PictureShare.MostWidth,
                (int)Math.Ceiling(box.Width * growth));
            int height = Math.Min(PictureShare.MostHeight,
                (int)Math.Ceiling(box.Height * growth));
            return (width - (width % 2), height - (height % 2));
        }

        private void Measure(Size newSize)
        {
            size = newSize;
            unit = Painter.UnitFor(size);
            float edge = SideEdgeUnits * unit;
            float gap = GapUnits * unit;
            play = RectangleF.FromLTRB(edge,
                ((TopEdgeUnits + TitleLine.HeightUnits) * unit) + gap,
                size.Width - (SideUnits * unit) - edge,
                size.Height - gap
                    - ((TopEdgeUnits + WavePanel.HeightUnits) * unit));
        }

        private void Place()
        {
            menu.Close();
            message.Place = Rectangle.Round(play);
            title.Surface.Place = Rectangle.Round(new RectangleF(play.X,
                TopEdgeUnits * unit, play.Width,
                TitleLine.HeightUnits * unit));
            wave.Resize(RectangleF.FromLTRB(play.X,
                play.Bottom + (GapUnits * unit), play.Right, size.Height),
                unit);
            int width = (int)(SideUnits * unit);
            Rectangle right = new Rectangle(
                size.Width - width, 0, width, size.Height);
            side.Unit = unit;
            side.Screen = size;
            side.Surface.Place = right;
            if (progress != null)
            {
                progress.Surface.Place = right;
            }
        }
    }
}
