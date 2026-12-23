using NekiPlus.Runtime.Rendering.Gl;

namespace NekiPlus.Runtime.Rendering.Video
{
    public sealed class PicturePainter
    {
        private readonly GlTarget game;
        private readonly GlTarget sum;
        private readonly GlTarget video;
        private readonly GlTarget small;
        private readonly GlQuad quad = new GlQuad();
        private readonly GlProgram weigh = new GlProgram(
            PictureShaders.Vertex, PictureShaders.Weigh);
        private readonly GlProgram toVideo = new GlProgram(
            PictureShaders.Vertex, PictureShaders.ToVideo);
        private readonly GlReadback readback;
        private readonly GlReadback smallReadback;
        private readonly int subframes;
        private int added;

        public PicturePainter(int width, int height, int subframes)
        {
            const int smallHeight = 270;
            const int colourBytes = 4;
            this.subframes = subframes;
            game = new GlTarget(width, height, GlConstants.Rgba8, true);
            sum = new GlTarget(width, height, GlConstants.Rgba16F, false);
            video = new GlTarget(
                width, height * 3 / 2, GlConstants.R8, false);
            small = new GlTarget(
                smallHeight * width / height, smallHeight,
                GlConstants.Rgba8, false);
            readback = new GlReadback(
                video.Width, video.Height, GlConstants.Red, 1);
            smallReadback = new GlReadback(
                small.Width, small.Height, GlConstants.Bgra, colourBytes);
        }

        public int GameFramebuffer => game.Framebuffer;

        public GlReadback Pictures => readback;

        public GlReadback SmallPictures => smallReadback;

        public int SmallWidth => small.Width;

        public int SmallHeight => small.Height;

        public void BindGame()
        {
            game.Bind();
        }

        public bool AddSubframe()
        {
            if (subframes > 1)
            {
                AddToSum();
            }
            added++;
            if (added < subframes)
            {
                return false;
            }
            added = 0;
            return true;
        }

        public void AskForPicture()
        {
            using GlState before = new GlState();
            TurnOffSwitches();
            video.Fill();
            toVideo.Use();
            GlCalls.BindTexture(
                GlConstants.Texture2D, Finished.Texture);
            GlCalls.SetNumber(toVideo.Place("picture"), 0);
            GlCalls.SetPair(
                toVideo.Place("size"), game.Width, game.Height);
            quad.Draw();
            readback.Ask();
        }

        public void AskForSmallPicture()
        {
            using GlState before = new GlState();
            TurnOffSwitches();
            small.Fill();
            Weigh(Finished.Texture, 1f);
            smallReadback.Ask();
        }

        private GlTarget Finished => subframes > 1 ? sum : game;

        private void AddToSum()
        {
            using GlState before = new GlState();
            TurnOffSwitches();
            sum.Fill();
            if (added == 0)
            {
                GlCalls.ClearColour(0f, 0f, 0f, 0f);
                GlCalls.Clear(GlConstants.ColorBufferBit);
            }
            GlCalls.Enable(GlConstants.Blend);
            GlCalls.BlendParts(GlConstants.One, GlConstants.One,
                GlConstants.One, GlConstants.One);
            Weigh(game.Texture, 1f / subframes);
        }

        private void Weigh(int texture, float weight)
        {
            weigh.Use();
            GlCalls.BindTexture(GlConstants.Texture2D, texture);
            GlCalls.SetNumber(weigh.Place("picture"), 0);
            GlCalls.SetFloat(weigh.Place("weight"), weight);
            quad.Draw();
        }

        private static void TurnOffSwitches()
        {
            GlCalls.Disable(GlConstants.Blend);
            GlCalls.Disable(GlConstants.DepthTest);
            GlCalls.Disable(GlConstants.ScissorTest);
            GlCalls.Disable(GlConstants.CullFace);
        }
    }
}
