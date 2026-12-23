namespace NekiPlus.Runtime.Rendering.Gl
{
    public static class GlDesktop
    {
        public static readonly GlCalls.Map MapBuffer =
            GlLibrary.Load<GlCalls.Map>("glMapBuffer");
        public static readonly GlCalls.Unmap UnmapBuffer =
            GlLibrary.Load<GlCalls.Unmap>("glUnmapBuffer");
        public static readonly GlCalls.Number BindVertexArray =
            GlLibrary.Load<GlCalls.Number>("glBindVertexArray");
        private static readonly GlCalls.Give GenVertexArrays =
            GlLibrary.Load<GlCalls.Give>("glGenVertexArrays");

        public static int NewVertexArray() => GlCalls.One(GenVertexArrays);
    }
}
