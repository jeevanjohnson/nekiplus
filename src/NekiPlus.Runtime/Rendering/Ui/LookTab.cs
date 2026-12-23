using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class LookTab : IPanelTab
    {
        private const double FullPercent = 100.0;
        private const int CursorStep = 5;

        private readonly Studio studio;
        private readonly LookShelf shelf;
        private readonly Action repaint;
        private readonly TextEntry name = new TextEntry(
            LookBook.LongestName, letter => !char.IsControl(letter));

        public LookTab(Studio studio, LookShelf shelf, Action repaint)
        {
            this.studio = studio;
            this.shelf = shelf;
            this.repaint = repaint;
        }

        public string Name => "look";

        private Look Look => studio.Choices.Look;

        public void Paint(PanelRows rows)
        {
            PaintSaved(rows);
            rows.Gap(7f);
            rows.Pick("skin", Look.Skin, shelf.Skins.Select(SkinChoice));
            rows.Slide("cursor size", CursorShare(Look.CursorPercent),
                Look.CursorPercent + "%",
                share => Change(look => look.CursorPercent =
                    CursorPercent(share)));
            rows.Slide("background dim", Look.DimPercent / FullPercent,
                Look.DimPercent + "%", share => Change(look =>
                    look.DimPercent = (int)Math.Round(share * FullPercent)));
            rows.Label("show");
            rows.Chips(ShowChips());
            PaintScoreboard(rows);
            rows.Label("HUD parts");
            rows.Chips(shelf.HudParts.Select(HudChip));
            PaintSwitches(rows, "cursor", SlowPart.Cursor);
            PaintSwitches(rows, "sliders", SlowPart.Sliders);
            PaintSwitches(rows, "effects", SlowPart.Effects);
        }

        public void Draw(Stage stage, float unit)
        {
        }

        public bool KeyDown(Keys key)
        {
            if (!name.IsOpen)
            {
                return false;
            }
            switch (key)
            {
                case Keys.Enter:
                    SaveLook();
                    break;
                case Keys.Escape:
                    name.Close();
                    break;
                default:
                    name.Type(Typing.Letters(key));
                    break;
            }
            repaint();
            return true;
        }

        public void Leave()
        {
            name.Close();
        }

        public void Dispose()
        {
        }

        private void PaintSaved(PanelRows rows)
        {
            if (!name.IsOpen)
            {
                rows.Label("my looks");
                rows.Chips(SavedChips());
                return;
            }
            rows.Entry("name this look", name.Text, true);
            rows.Chips(new[]
            {
                new Chip("save", PillKind.Picked, () =>
                {
                    SaveLook();
                    repaint();
                }),
                new Chip("cancel", PillKind.Plain, () =>
                {
                    name.Close();
                    repaint();
                }),
            });
        }

        private IEnumerable<Chip> SavedChips()
        {
            Look clean = shelf.Game.Clean();
            SavedLook? own = shelf.Book.Looks.FirstOrDefault(
                saved => shelf.Ready(saved.Look).IsSameAs(Look));
            bool isGame = Look.IsSameAs(shelf.Game);
            bool isClean = Look.IsSameAs(clean);
            yield return LookChip("same as game", shelf.Game,
                own == null && isGame);
            yield return LookChip("clean", clean,
                own == null && !isGame && isClean);
            foreach (SavedLook saved in shelf.Book.Looks)
            {
                yield return LookChip(
                    saved.Name, saved.Look, saved == own);
            }
            if (own != null)
            {
                yield return new Chip("delete " + own.Name,
                    PillKind.Danger, () =>
                    {
                        shelf.Book.Remove(own);
                        repaint();
                    });
            }
            else if (!isGame && !isClean)
            {
                yield return new Chip("+ save", PillKind.Link, () =>
                {
                    name.Open(shelf.Book.FreeName);
                    repaint();
                });
            }
        }

        private Chip LookChip(string text, Look look, bool isPicked)
        {
            return new Chip(text,
                isPicked ? PillKind.Picked : PillKind.Plain, () =>
                {
                    studio.Change(choices =>
                        choices.Look = shelf.Ready(look), false);
                    repaint();
                });
        }

        private IEnumerable<Chip> ShowChips()
        {
            yield return Switch("HUD", Look.ShowHud,
                (look, isOn) => look.ShowHud = isOn);
            yield return Switch("mods", Look.ShowMods,
                (look, isOn) => look.ShowMods = isOn);
            yield return Switch("keys", Look.ShowKeys,
                (look, isOn) => look.ShowKeys = isOn);
            yield return Switch("scoreboard", Look.ShowScoreboard,
                (look, isOn) => look.ShowScoreboard = isOn);
            yield return Switch("storyboard", Look.ShowStoryboard,
                (look, isOn) => look.ShowStoryboard = isOn);
            yield return Switch("map video", Look.ShowVideo,
                (look, isOn) => look.ShowVideo = isOn);
            yield return Switch("map skin", Look.UsesMapSkin,
                (look, isOn) => look.UsesMapSkin = isOn);
            yield return Switch("gamma", !Look.IgnoresGamma,
                (look, isOn) => look.IgnoresGamma = !isOn);
        }

        private void PaintScoreboard(PanelRows rows)
        {
            if (!Look.ShowScoreboard)
            {
                return;
            }
            BoardPick pick = Look.Board;
            rows.Label("scoreboard");
            rows.Segments(new[] { "local", "global", "friends" },
                (int)pick.Scope, index => Change(look =>
                    look.Board.Scope = (BoardScope)index));
            rows.Gap();
            rows.Chips(BoardChips(pick));
            if (shelf.Board.Note.Length > 0)
            {
                rows.Gap();
                rows.Note(shelf.Board.Note);
            }
        }

        private IEnumerable<Chip> BoardChips(BoardPick pick)
        {
            if (shelf.Board.OffersPp(pick.Scope))
            {
                yield return Switch("by pp", pick.ByPp,
                    (look, isOn) => look.Board.ByPp = isOn);
            }
            if (pick.IsOnline)
            {
                yield return Switch("same mods", pick.SameMods,
                    (look, isOn) => look.Board.SameMods = isOn);
            }
        }

        private Chip HudChip(HudPart part)
        {
            return Switch(part.Name, Look.HudParts.Contains(part.Key),
                (look, isOn) =>
                {
                    look.HudParts.Remove(part.Key);
                    if (isOn)
                    {
                        look.HudParts.Add(part.Key);
                    }
                });
        }

        private void PaintSwitches(
            PanelRows rows, string label, SlowPart part)
        {
            rows.Label(label);
            rows.Chips(GameSwitches.Of(part).Select(one => Switch(
                one.Name, Look.Switches.Contains(one.Key),
                (look, isOn) => look.Switches =
                    GameSwitches.With(look.Switches, one, isOn))));
        }

        private Chip Switch(string text, bool isOn,
            Action<Look, bool> set)
        {
            return Chip.Switch(text, isOn,
                wanted => Change(look => set(look, wanted)));
        }

        private (string, Action) SkinChoice(string skin)
        {
            return (skin, () => Change(look => look.Skin = skin));
        }

        private static double CursorShare(int percent)
        {
            return (percent - Look.SmallestCursor)
                / (double)(Look.BiggestCursor - Look.SmallestCursor);
        }

        private static int CursorPercent(double share)
        {
            double percent = Look.SmallestCursor
                + (share * (Look.BiggestCursor - Look.SmallestCursor));
            return (int)Math.Round(percent / CursorStep) * CursorStep;
        }

        private void SaveLook()
        {
            shelf.Book.Save(name.Text, Look);
            name.Close();
        }

        private void Change(Action<Look> change)
        {
            studio.Change(choices => change(choices.Look), false);
            repaint();
        }
    }
}
