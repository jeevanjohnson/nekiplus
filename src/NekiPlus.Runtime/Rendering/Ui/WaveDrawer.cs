using System;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Gl;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The graphics card picks the loudness for each bar out of one picture,
    // so scrolling and zooming cost nothing.
    public sealed class WaveDrawer : IDisposable
    {
        // "slice" is the first moment, the moments across, the first row
        // and the moments of the level. "grid" is the columns and rows of
        // the picture. "size" is the width, the height, the distance from
        // bar to bar and half a bar's width on screen. "parts" is where the
        // clip starts and ends and where the song is, as shares.
        private const string Fragment = Stage.Precision + @"
varying vec2 place;
uniform sampler2D picture;
uniform vec4 colour;
uniform vec4 slice;
uniform vec2 grid;
uniform vec4 size;
uniform vec4 parts;
float loudness(float moment)
{
    float index = floor(moment);
    if (index < 0.0 || index >= slice.w)
    {
        return 0.0;
    }
    float row = floor(index / grid.x);
    float column = index - row * grid.x;
    vec2 at = (vec2(column, slice.z + row) + 0.5) / grid;
    return texture2D(picture, at).r;
}
float light(float at)
{
    if (at < parts.x || at > parts.y)
    {
        return 0.18;
    }
    return at < parts.z ? 1.0 : 0.55;
}
void main()
{
    float moment = slice.x + place.x * slice.y;
    float perBar = slice.y * size.z / size.x;
    float middle = (floor(moment / perBar) + 0.5) * perBar;
    float reach = perBar * 0.33;
    float loud = max(loudness(middle),
        max(loudness(middle - reach), loudness(middle + reach)));
    float tall = max(loud * size.y * 0.48, size.w);
    vec2 from = abs(vec2((moment - middle) / perBar * size.z,
        (place.y - 0.5) * size.y)) - vec2(0.0, tall - size.w);
    float away = length(max(from, 0.0)) - size.w;
    float cover = clamp(0.5 - away, 0.0, 1.0);
    gl_FragColor = colour * cover
        * light((middle - slice.x) / slice.y);
}";
        private const float StepUnits = 4f;
        private const float HalfBarUnits = 1.15f;
        private const float MomentsPerBar = 2f;

        private readonly Picture picture = new Picture();
        private GlProgram? program;
        private WaveLevels? shown;

        public void Draw(Stage stage, RectangleF place, float unit,
            WaveLevels levels, WaveZoom zoom, ClipRange clip, int songMs)
        {
            program ??= new GlProgram(Stage.Vertex, Fragment);
            if (shown != levels)
            {
                shown = levels;
                picture.Take(
                    levels.Pixels, WaveLevels.Columns, levels.Rows);
            }
            float step = StepUnits * unit;
            WaveSlice slice = levels.Slice(zoom.StartMs, zoom.LengthMs,
                place.Width / step * MomentsPerBar);
            program.Use();
            picture.Bind();
            GlCalls.SetNumber(program.Place("picture"), 0);
            SetColour(program, Theme.Accent);
            GlCalls.SetFour(program.Place("slice"), slice.First,
                slice.Moments, slice.Level.FirstRow, slice.Level.Moments);
            GlCalls.SetPair(program.Place("grid"),
                WaveLevels.Columns, levels.Rows);
            GlCalls.SetFour(program.Place("size"),
                place.Width, place.Height, step, HalfBarUnits * unit);
            GlCalls.SetFour(program.Place("parts"),
                (float)zoom.ShareOf(clip.StartMs),
                (float)zoom.ShareOf(clip.EndMs),
                (float)zoom.ShareOf(songMs), 0f);
            stage.DrawBox(program, place);
        }

        public void Dispose()
        {
            picture.Dispose();
        }

        private static void SetColour(GlProgram used, Color colour)
        {
            const float most = byte.MaxValue;
            GlCalls.SetFour(used.Place("colour"), colour.R / most,
                colour.G / most, colour.B / most, colour.A / most);
        }
    }
}
