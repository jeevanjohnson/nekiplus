using System;
using System.Runtime.InteropServices;

namespace NekiPlus.Runtime.Rendering.Gl
{
    public static class GlLibrary
    {
        private const string Desktop = "opengl32.dll";
        private const string Compatibility = "libGLESv2.dll";
        private const long LastFailureCode = 3;

        public static bool IsCompatibility { get; } =
            wglGetCurrentContext() == IntPtr.Zero;

        public static T Load<T>(string name) where T : class
        {
            IntPtr address = Find(name);
            if (address == IntPtr.Zero)
            {
                throw new EntryPointNotFoundException(name);
            }
            return (T)(object)Marshal.GetDelegateForFunctionPointer(
                address, typeof(T));
        }

        private static IntPtr Find(string name)
        {
            if (IsCompatibility)
            {
                return GetProcAddress(GetModuleHandle(Compatibility), name);
            }
            IntPtr address = wglGetProcAddress(name);
            bool found = Math.Abs(address.ToInt64()) > LastFailureCode;
            return found
                ? address
                : GetProcAddress(GetModuleHandle(Desktop), name);
        }

        [DllImport("opengl32.dll")]
        private static extern IntPtr wglGetCurrentContext();

        [DllImport("opengl32.dll", CharSet = CharSet.Ansi)]
        private static extern IntPtr wglGetProcAddress(string name);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string name);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
        private static extern IntPtr GetProcAddress(
            IntPtr module, string name);
    }
}
