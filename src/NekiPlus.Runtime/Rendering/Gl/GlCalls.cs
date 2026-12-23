using System;
using System.Runtime.InteropServices;
using System.Text;

namespace NekiPlus.Runtime.Rendering.Gl
{
    public static class GlCalls
    {
        public delegate void Give(int count, int[] names);
        public delegate void Number(int value);
        public delegate void TwoNumbers(int first, int second);
        public delegate void ThreeNumbers(int first, int second, int third);
        public delegate void FourNumbers(int a, int b, int c, int d);
        public delegate void FiveNumbers(int a, int b, int c, int d, int e);
        public delegate void Read(int name, int[] values);
        public delegate byte Ask(int name);
        public delegate int Create();
        public delegate int CreateOf(int kind);
        public delegate void Pixels(int target, int level, int inside,
            int width, int height, int border, int format, int type,
            IntPtr data);
        public delegate void SomePixels(int target, int level, int left,
            int top, int width, int height, int format, int type,
            IntPtr data);
        public delegate void ReadBack(int left, int top, int width,
            int height, int format, int type, IntPtr target);
        public delegate void Buffer(
            int target, IntPtr size, IntPtr data, int use);
        public delegate IntPtr Map(int target, int access);
        public delegate byte Unmap(int target);
        public delegate void Source(
            int shader, int count, string[] lines, int[]? lengths);
        public delegate void Status(int item, int name, out int value);
        public delegate void Place(
            int item, int name, out IntPtr value);
        public delegate void Log(
            int item, int room, out int length, StringBuilder text);
        public delegate int Find(int program, string name);
        public delegate void Bind(int program, int index, string name);
        public delegate void Pointer(int index, int size, int type,
            byte normalized, int stride, IntPtr offset);
        public delegate void OneFloat(int place, float value);
        public delegate void TwoFloats(int place, float x, float y);
        public delegate void FourFloats(
            int place, float x, float y, float z, float w);
        public delegate void Colour(float r, float g, float b, float a);
        public static readonly Give GenTextures = Load<Give>("glGenTextures");
        public static readonly Give DeleteTextures =
            Load<Give>("glDeleteTextures");
        public static readonly Give GenFramebuffers =
            Load<Give>("glGenFramebuffers");
        public static readonly Give GenRenderbuffers =
            Load<Give>("glGenRenderbuffers");
        public static readonly Give GenBuffers = Load<Give>("glGenBuffers");
        public static readonly Number Enable = Load<Number>("glEnable");
        public static readonly Number Disable = Load<Number>("glDisable");
        public static readonly Number UseProgram =
            Load<Number>("glUseProgram");
        public static readonly Number ActiveTexture =
            Load<Number>("glActiveTexture");
        public static readonly Number CompileShader =
            Load<Number>("glCompileShader");
        public static readonly Number LinkProgram =
            Load<Number>("glLinkProgram");
        public static readonly Number EnableAttribute =
            Load<Number>("glEnableVertexAttribArray");
        public static readonly Number DisableAttribute =
            Load<Number>("glDisableVertexAttribArray");
        public static readonly Number Clear = Load<Number>("glClear");
        public static readonly TwoNumbers BindTexture =
            Load<TwoNumbers>("glBindTexture");
        public static readonly TwoNumbers BindFramebuffer =
            Load<TwoNumbers>("glBindFramebuffer");
        public static readonly TwoNumbers BindRenderbuffer =
            Load<TwoNumbers>("glBindRenderbuffer");
        public static readonly TwoNumbers BindBuffer =
            Load<TwoNumbers>("glBindBuffer");
        public static readonly TwoNumbers AttachShader =
            Load<TwoNumbers>("glAttachShader");
        public static readonly TwoNumbers PixelStore =
            Load<TwoNumbers>("glPixelStorei");
        public static readonly TwoNumbers SetNumber =
            Load<TwoNumbers>("glUniform1i");
        public static readonly ThreeNumbers TextureOption =
            Load<ThreeNumbers>("glTexParameteri");
        public static readonly ThreeNumbers DrawArrays =
            Load<ThreeNumbers>("glDrawArrays");
        public static readonly FourNumbers Viewport =
            Load<FourNumbers>("glViewport");
        public static readonly FourNumbers BlendParts =
            Load<FourNumbers>("glBlendFuncSeparate");
        public static readonly FourNumbers AttachRenderbuffer =
            Load<FourNumbers>("glFramebufferRenderbuffer");
        public static readonly FourNumbers RenderbufferSize =
            Load<FourNumbers>("glRenderbufferStorage");
        public static readonly FiveNumbers AttachTexture =
            Load<FiveNumbers>("glFramebufferTexture2D");
        public static readonly Read GetNumbers = Load<Read>("glGetIntegerv");
        public static readonly Ask IsEnabled = Load<Ask>("glIsEnabled");
        public static readonly Create CreateProgram =
            Load<Create>("glCreateProgram");
        public static readonly CreateOf CreateShader =
            Load<CreateOf>("glCreateShader");
        public static readonly Pixels TextureImage =
            Load<Pixels>("glTexImage2D");
        public static readonly SomePixels TexturePart =
            Load<SomePixels>("glTexSubImage2D");
        public static readonly ReadBack ReadPixels =
            Load<ReadBack>("glReadPixels");
        public static readonly Buffer BufferData =
            Load<Buffer>("glBufferData");
        public static readonly Source ShaderSource =
            Load<Source>("glShaderSource");
        public static readonly Status ShaderStatus =
            Load<Status>("glGetShaderiv");
        public static readonly Status ProgramStatus =
            Load<Status>("glGetProgramiv");
        public static readonly Status SlotNumber =
            Load<Status>("glGetVertexAttribiv");
        public static readonly Place SlotPointer =
            Load<Place>("glGetVertexAttribPointerv");
        public static readonly Log ShaderLog =
            Load<Log>("glGetShaderInfoLog");
        public static readonly Find UniformPlace =
            Load<Find>("glGetUniformLocation");
        public static readonly Bind NameAttribute =
            Load<Bind>("glBindAttribLocation");
        public static readonly Pointer AttributePointer =
            Load<Pointer>("glVertexAttribPointer");
        public static readonly OneFloat SetFloat =
            Load<OneFloat>("glUniform1f");
        public static readonly TwoFloats SetPair =
            Load<TwoFloats>("glUniform2f");
        public static readonly FourFloats SetFour =
            Load<FourFloats>("glUniform4f");
        public static readonly Colour ClearColour =
            Load<Colour>("glClearColor");

        public static int NewTexture() => One(GenTextures);

        public static int NewFramebuffer() => One(GenFramebuffers);

        public static int NewRenderbuffer() => One(GenRenderbuffers);

        public static int NewBuffer() => One(GenBuffers);

        public static int Get(int name)
        {
            int[] values = new int[4];
            GetNumbers(name, values);
            return values[0];
        }

        public static int One(Give give)
        {
            int[] names = new int[1];
            give(1, names);
            return names[0];
        }

        private static T Load<T>(string name) where T : class
        {
            return GlLibrary.Load<T>(name);
        }
    }
}
