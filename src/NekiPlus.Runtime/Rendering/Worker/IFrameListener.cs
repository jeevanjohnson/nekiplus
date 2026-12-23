namespace NekiPlus.Runtime.Rendering
{
    public interface IFrameListener
    {
        bool SkipsFrame();

        void FrameStarts();

        void FrameDrawn();
    }
}
