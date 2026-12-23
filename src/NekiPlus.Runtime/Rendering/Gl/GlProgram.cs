using System;
using System.Collections.Generic;
using System.Text;

namespace NekiPlus.Runtime.Rendering.Gl
{
    public sealed class GlProgram
    {
        public const string CornerName = "corner";

        private readonly int program;
        private readonly Dictionary<string, int> places =
            new Dictionary<string, int>();

        public GlProgram(string vertex, string fragment)
        {
            program = GlCalls.CreateProgram();
            GlCalls.AttachShader(
                program, Compile(GlConstants.VertexShader, vertex));
            GlCalls.AttachShader(
                program, Compile(GlConstants.FragmentShader, fragment));
            GlCalls.NameAttribute(program, 0, CornerName);
            GlCalls.LinkProgram(program);
            GlCalls.ProgramStatus(
                program, GlConstants.LinkStatus, out int linked);
            if (linked == 0)
            {
                throw new InvalidOperationException("shader did not link");
            }
        }

        public void Use()
        {
            GlCalls.UseProgram(program);
        }

        public int Place(string name)
        {
            if (!places.TryGetValue(name, out int place))
            {
                place = GlCalls.UniformPlace(program, name);
                places[name] = place;
            }
            return place;
        }

        private static int Compile(int kind, string source)
        {
            int shader = GlCalls.CreateShader(kind);
            GlCalls.ShaderSource(shader, 1, new[] { source }, null);
            GlCalls.CompileShader(shader);
            GlCalls.ShaderStatus(
                shader, GlConstants.CompileStatus, out int compiled);
            if (compiled == 0)
            {
                throw new InvalidOperationException(Log(shader));
            }
            return shader;
        }

        private static string Log(int shader)
        {
            const int room = 1024;
            StringBuilder text = new StringBuilder(room);
            GlCalls.ShaderLog(shader, room, out _, text);
            return "shader did not compile: " + text;
        }
    }
}
