using System;
using System.Runtime.InteropServices;

namespace NekiPlus.Runtime.Rendering.Gl
{
    // Draws a unit square and leaves neki's vertex setup as it was.
    public sealed class GlQuad
    {
        private const int Corners = 4;
        private const int NumbersPerCorner = 2;

        private readonly int buffer;
        private readonly int vertexArray;

        public GlQuad()
        {
            buffer = GlCalls.NewBuffer();
            GlCalls.BindBuffer(GlConstants.ArrayBuffer, buffer);
            Fill(new[] { 0f, 0f, 1f, 0f, 0f, 1f, 1f, 1f });
            if (GlLibrary.IsCompatibility)
            {
                return;
            }
            vertexArray = GlDesktop.NewVertexArray();
            GlDesktop.BindVertexArray(vertexArray);
            PointAtCorners();
            GlDesktop.BindVertexArray(0);
        }

        public void Draw()
        {
            if (GlLibrary.IsCompatibility)
            {
                using GlSlotState slot = new GlSlotState(0);
                GlCalls.BindBuffer(GlConstants.ArrayBuffer, buffer);
                PointAtCorners();
                DrawSquare();
                return;
            }
            GlDesktop.BindVertexArray(vertexArray);
            DrawSquare();
            GlDesktop.BindVertexArray(0);
        }

        private static void DrawSquare()
        {
            GlCalls.DrawArrays(GlConstants.TriangleStrip, 0, Corners);
        }

        private static void PointAtCorners()
        {
            GlCalls.EnableAttribute(0);
            GlCalls.AttributePointer(
                0, NumbersPerCorner, GlConstants.Float, 0, 0, IntPtr.Zero);
        }

        private static void Fill(float[] numbers)
        {
            GCHandle pinned = GCHandle.Alloc(numbers, GCHandleType.Pinned);
            try
            {
                GlCalls.BufferData(
                    GlConstants.ArrayBuffer,
                    new IntPtr(numbers.Length * sizeof(float)),
                    pinned.AddrOfPinnedObject(),
                    GlConstants.StreamDraw);
            }
            finally
            {
                pinned.Free();
            }
        }
    }
}
