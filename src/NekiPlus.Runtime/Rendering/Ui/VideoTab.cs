using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class VideoTab : IPanelTab
    {
        private const string SizeRule = "from 640 × 480 to 7680 wide,"
            + " and no taller than 5:4.";
        private const int LongestSize = 9;

        private static readonly (int Width, int Height)[] Sizes =
        {
            (1280, 720), (1920, 1080), (2560, 1440), (3840, 2160),
        };
        private static readonly int[] Rates = { 30, 60, 120 };
        private static readonly int[] Strengths =
        {
            RenderChoices.NoBlur, 2, 4, 8, 16, 32,
        };

        private readonly Studio studio;
        private readonly Action repaint;
        private readonly TextEntry size = new TextEntry(LongestSize,
            letter => char.IsDigit(letter) || letter == 'x');

        public VideoTab(Studio studio, Action repaint)
        {
            this.studio = studio;
            this.repaint = repaint;
        }

        public string Name => "video";

        private RenderChoices Choices => studio.Choices;

        public void Paint(PanelRows rows)
        {
            rows.Chips(Presets());
            rows.Gap();
            PaintSize(rows);
            rows.Pick("frame rate", RateText(Choices.FramesPerSecond),
                Rates.Select(rate => Choice(RateText(rate),
                    choices => choices.FramesPerSecond = rate)));
            rows.Pick("motion blur", BlurText(Choices.BlurSubframes),
                Strengths.Select(strength => Choice(BlurText(strength),
                    choices => choices.BlurSubframes = strength)));
            rows.Pick("quality", QualityText(Choices.Quality),
                Enum.GetValues(typeof(VideoQuality)).Cast<VideoQuality>()
                    .Select(quality => Choice(QualityText(quality),
                        choices => choices.Quality = quality)));
            rows.Pick("encoder", EncoderText(), EncoderChoices());
            rows.Gap();
            rows.Chips(new[]
            {
                Chip.Switch("results screen at the end",
                    Choices.ShowResults, isOn => Change(
                        choices => choices.ShowResults = isOn, false)),
            });
            rows.Gap(8f);
            rows.Note("motion blur only shows in the finished video.");
        }

        public void Draw(Stage stage, float unit)
        {
        }

        public bool KeyDown(Keys key)
        {
            if (!size.IsOpen)
            {
                return false;
            }
            if (key == Keys.Enter || key == Keys.Escape)
            {
                size.Close();
            }
            else
            {
                size.Type(Typing.Letters(key).ToLowerInvariant());
                TakeTypedSize();
            }
            repaint();
            return true;
        }

        public void Leave()
        {
            size.Close();
        }

        public void Dispose()
        {
        }

        private void PaintSize(PanelRows rows)
        {
            if (!size.IsOpen)
            {
                rows.Pick("resolution",
                    SizeText(Choices.Width, Choices.Height),
                    SizeChoices());
                return;
            }
            bool isGood = RenderChoices.ReadSize(size.Text) != null;
            rows.Entry("width x height", size.Text, isGood);
            if (!isGood)
            {
                rows.Note(SizeRule);
            }
        }

        private IEnumerable<Chip> Presets()
        {
            VideoPreset? picked = VideoPreset.Of(Choices);
            return VideoPreset.All.Select(preset => new Chip(preset.Name,
                preset == picked ? PillKind.Picked : PillKind.Plain, () =>
                {
                    size.Close();
                    Change(preset.ApplyTo);
                }));
        }

        private IEnumerable<(string, Action)> SizeChoices()
        {
            foreach ((int width, int height) in Sizes)
            {
                yield return (SizeText(width, height),
                    () => SetSize(width, height));
            }
            yield return ("type a size…", () =>
            {
                size.Open(Choices.Width + "x" + Choices.Height);
                repaint();
            });
        }

        private IEnumerable<(string, Action)> EncoderChoices()
        {
            IEnumerable<Encoder> found =
                studio.Tools?.Encoders ?? new Encoder[0];
            return new[] { Encoder.Auto }.Concat(found)
                .Concat(new[] { Encoder.X264 })
                .Select(encoder => Choice(EncoderBook.Name(encoder),
                    choices => choices.Encoder = encoder));
        }

        private string EncoderText()
        {
            return Choices.Encoder == Encoder.Auto
                ? "auto (" + EncoderBook.Name(studio.PickedEncoder) + ")"
                : EncoderBook.Name(Choices.Encoder);
        }

        private static string SizeText(int width, int height)
        {
            return width + " × " + height;
        }

        private static string RateText(int rate)
        {
            return rate + " fps";
        }

        private static string QualityText(VideoQuality quality)
        {
            return quality.ToString().ToLowerInvariant();
        }

        private static string BlurText(int strength)
        {
            return strength == RenderChoices.NoBlur ? "off" : strength + "×";
        }

        private void TakeTypedSize()
        {
            if (RenderChoices.ReadSize(size.Text)
                is (int width, int height))
            {
                SetSize(width, height);
            }
        }

        private void SetSize(int width, int height)
        {
            Change(choices =>
            {
                choices.Width = width;
                choices.Height = height;
            });
        }

        private (string, Action) Choice(
            string text, Action<RenderChoices> pick)
        {
            return (text, () => Change(pick));
        }

        private void Change(
            Action<RenderChoices> change, bool isCostly = true)
        {
            studio.Change(change, isCostly);
            repaint();
        }
    }
}
