using System;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class ReplayOptions : IOptionGroup
    {
        private const string Pause = "pause while playing a map";
        private const string Results = "\"Render video\" button on results";
        private const string SlowHint =
            "low priority. you can play while it renders.";
        private const string FastHint =
            "uses all it can. best when you're away.";
        private const float QueueUnits = 36f;
        private const float SpeedUnits = 52f;
        private const float SwitchUnits = 30f;

        private static readonly string[] Speeds = { "background", "fast" };

        private readonly LiveSettings live;
        private readonly RenderQueue queue;
        private readonly Action openQueue;

        public ReplayOptions(
            LiveSettings live, RenderQueue queue, Action openQueue)
        {
            this.live = live;
            this.queue = queue;
            this.openQueue = openQueue;
        }

        public string Title => "replay videos";

        public string Words => Title + " render queue speed background fast "
            + Pause + " " + Results + " " + SlowHint + " " + FastHint;

        public float RowUnits =>
            QueueUnits + SpeedUnits + (SwitchUnits * 2);

        public string Shown => QueueWords()
            + live.Text(LiveSettings.SpeedKey)
            + live.Text(LiveSettings.PauseKey)
            + live.Text(LiveSettings.ResultsKey);

        public void Paint(OptionRows rows)
        {
            if (queue.Current is RenderTask task)
            {
                PaintTask(rows.Paint, rows.Next(QueueUnits), task);
            }
            else
            {
                rows.Button(QueueUnits, "nothing is rendering",
                    string.Empty, null, "open queue", openQueue);
            }
            bool isSlow = live.IsBackground;
            rows.Choice(SpeedUnits, "speed", isSlow ? SlowHint : FastHint,
                LiveSettings.SpeedKey, Speeds, isSlow ? 0 : 1,
                picked => live.IsBackground = picked == 0);
            rows.Switch(SwitchUnits, Pause, string.Empty,
                LiveSettings.PauseKey);
            rows.Switch(SwitchUnits, Results, string.Empty,
                LiveSettings.ResultsKey);
        }

        // Fills like the launcher's launch button.
        private void PaintTask(
            Painter paint, RectangleF place, RenderTask task)
        {
            RectangleF done = place;
            done.Width *= (float)task.Share;
            paint.Within(done, () => paint.Box(
                place, Theme.ProgressFill, Color.Transparent, 99f));
            paint.Box(place, Color.Transparent, paint.IsHot(place)
                ? Theme.AccentLineHover : Theme.AccentLine, 99f);
            paint.Press(place, _ => openQueue());
            place.Inflate(-paint.Units(9f), 0);
            string left = LeftWords(task);
            paint.Text(left, place, Theme.AccentHover,
                StringAlignment.Far);
            place.Width -= paint.WidthOf(left) + paint.Units(8f);
            paint.Text(TaskWords.Percent(task) + " · "
                + task.Ticket.ShortTitle, place, Theme.Text);
        }

        private string LeftWords(RenderTask task)
        {
            string time = task.IsPaused
                ? TaskWords.Heading(task) : TaskWords.TimeLeft(task);
            return queue.Waiting == 0
                ? time : time + " · " + queue.Waiting + " waiting";
        }

        private string QueueWords()
        {
            return queue.Current is RenderTask task
                ? TaskWords.Percent(task) + task.Ticket.ShortTitle
                    + LeftWords(task)
                : string.Empty;
        }
    }
}
