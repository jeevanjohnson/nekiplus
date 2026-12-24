using System;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Gl;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class Stage
    {
        public const string Precision = @"
#ifdef GL_ES
precision highp float;
#endif
";
        public const string Vertex = @"
attribute vec2 corner;
varying vec2 place;
uniform vec4 box;
void main()
{
    place = corner;
    vec2 at = box.xy + corner * box.zw;
    gl_Position = vec4(at.x * 2.0 - 1.0, 1.0 - at.y * 2.0, 0.0, 1.0);
}";
        // Pictures come in as blue, green, red. "shape" is the width, the
        // height and the corner radius on screen, "span" the part of the
        // width that is drawn. A small copy of a big picture is the average
        // of 16 spots per pixel, or thin lines would flicker.
        private const string Fragment = Precision + @"
varying vec2 place;
uniform sampler2D picture;
uniform vec4 colour;
uniform float flip;
uniform float opaque;
uniform vec4 shape;
uniform vec2 span;
uniform float small;
vec4 seen(vec2 at)
{
    if (small < 0.5)
    {
        return texture2D(picture, at);
    }
    vec4 sum = vec4(0.0);
    for (int x = 0; x < 4; x++)
    {
        for (int y = 0; y < 4; y++)
        {
            vec2 step = (vec2(float(x), float(y)) - 1.5) * 0.25;
            sum += texture2D(picture, at + step / shape.xy);
        }
    }
    return sum / 16.0;
}
float inside()
{
    vec2 from = abs(place - 0.5) * shape.xy
        - (shape.xy * 0.5 - shape.z);
    float away = length(max(from, 0.0)) - shape.z;
    float cover = shape.z > 0.0 ? clamp(0.5 - away, 0.0, 1.0) : 1.0;
    return cover * step(span.x, place.x) * step(place.x, span.y);
}
void main()
{
    vec2 at = vec2(place.x, mix(place.y, 1.0 - place.y, flip));
    vec4 pixel = seen(at).bgra;
    pixel.a = max(pixel.a, opaque);
    gl_FragColor = pixel * colour * inside();
}";

        private readonly GlProgram program;
        private readonly GlQuad quad;
        private readonly Picture white = new Picture();

        public Stage()
        {
            program = new GlProgram(Vertex, Fragment);
            quad = new GlQuad();
            using Bitmap dot = new Bitmap(1, 1);
            dot.SetPixel(0, 0, Color.White);
            white.Take(dot);
        }

        public Size Size { get; private set; }

        public void Draw(Size size, Action<Stage> draw)
        {
            Size = size;
            GlCalls.ActiveTexture(GlConstants.Texture0);
            GlCalls.Disable(GlConstants.DepthTest);
            GlCalls.Disable(GlConstants.ScissorTest);
            GlCalls.Disable(GlConstants.CullFace);
            GlCalls.Enable(GlConstants.Blend);
            GlCalls.BlendParts(
                GlConstants.One, GlConstants.OneMinusSourceAlpha,
                GlConstants.One, GlConstants.OneMinusSourceAlpha);
            program.Use();
            GlCalls.SetNumber(program.Place("picture"), 0);
            draw(this);
        }

        public void Fill(
            RectangleF place, Color colour, float round = 0f)
        {
            Paint(white, place, colour, round, 0f, 1f);
        }

        public void Show(Picture picture, RectangleF place,
            float round = 0f, float light = 1f)
        {
            int level = (int)(byte.MaxValue * light);
            Paint(picture, place,
                Color.FromArgb(level, level, level), round, 0f, 1f);
        }

        // A picture's colours already carry how clear each spot is, so all
        // four parts fade together.
        public void ShowFaded(
            Picture picture, RectangleF place, float opacity)
        {
            Paint(picture, place, Color.FromArgb(
                (int)(byte.MaxValue * opacity), Color.White), 0f, 0f, 1f);
        }

        public void ShowSmall(Picture picture, RectangleF place,
            float round, float light = 1f)
        {
            program.Use();
            GlCalls.SetFloat(program.Place("small"), 1f);
            Show(picture, place, round, light);
            GlCalls.SetFloat(program.Place("small"), 0f);
        }

        // Fills from the left behind a bright edge, like the launcher's
        // launch button does while it works.
        public void Progress(RectangleF place, double share, float unit)
        {
            float to = (float)Math.Max(0, Math.Min(1, share));
            float edge = Math.Min(to, unit / place.Width);
            float round = place.Height / 2;
            Paint(white, place, Theme.ProgressFill, round, 0f, to);
            Paint(white, place, Theme.Accent, round, to - edge, to);
        }

        private void Paint(Picture picture, RectangleF place, Color colour,
            float round, float from, float to)
        {
            const float most = byte.MaxValue;
            if (picture.IsEmpty)
            {
                return;
            }
            program.Use();
            picture.Bind();
            float alpha = colour.A / most;
            GlCalls.SetFour(program.Place("colour"),
                colour.R / most * alpha, colour.G / most * alpha,
                colour.B / most * alpha, alpha);
            GlCalls.SetFloat(program.Place("flip"),
                picture.IsUpsideDown ? 1f : 0f);
            GlCalls.SetFloat(program.Place("opaque"),
                picture.IsUpsideDown ? 1f : 0f);
            GlCalls.SetFour(program.Place("shape"),
                place.Width, place.Height, round, 0f);
            GlCalls.SetPair(program.Place("span"), from, to);
            DrawBox(program, place);
        }

        // For programs made with this stage's vertex part, already in use.
        public void DrawBox(GlProgram used, RectangleF place)
        {
            GlCalls.SetFour(used.Place("box"),
                place.X / Size.Width, place.Y / Size.Height,
                place.Width / Size.Width, place.Height / Size.Height);
            quad.Draw();
        }
    }
}
