using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace NekiPlus.Runtime.Rendering.Client
{
    // Holds a hidden neki and its ffmpeg. Windows ends both when the group
    // closes, so neither outlives the neki the player is using.
    public sealed class ProcessGroup : IDisposable
    {
        private const int LimitsKind = 9;
        private const int EndOnClose = 0x2000;
        private const int SharesPriority = 0x20;
        private const int NormalPriority = 0x20;
        private const int BackgroundPriority = 0x4000;

        private IntPtr handle;

        public ProcessGroup(bool isBackground)
        {
            handle = CreateJobObject(IntPtr.Zero, null);
            SetBackground(isBackground);
        }

        public void SetBackground(bool isBackground)
        {
            Limits limits = new Limits
            {
                Flags = EndOnClose | SharesPriority,
                Priority = isBackground
                    ? BackgroundPriority : NormalPriority,
            };
            if (!SetInformationJobObject(handle, LimitsKind,
                ref limits, Marshal.SizeOf(typeof(Limits))))
            {
                throw new Win32Exception();
            }
        }

        public void Add(Process process)
        {
            if (!AssignProcessToJobObject(handle, process.Handle))
            {
                throw new Win32Exception();
            }
        }

        public void Dispose()
        {
            if (handle != IntPtr.Zero)
            {
                TerminateJobObject(handle, 1);
                CloseHandle(handle);
                handle = IntPtr.Zero;
            }
        }

        public static void Suspend(Process process, bool suspended)
        {
            if (suspended)
            {
                NtSuspendProcess(process.Handle);
            }
            else
            {
                NtResumeProcess(process.Handle);
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode,
            SetLastError = true)]
        private static extern IntPtr CreateJobObject(
            IntPtr security, string? name);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetInformationJobObject(
            IntPtr group, int kind, ref Limits limits, int size);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AssignProcessToJobObject(
            IntPtr group, IntPtr process);

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool TerminateJobObject(
            IntPtr group, uint code);

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("ntdll.dll")]
        private static extern int NtSuspendProcess(IntPtr process);

        [DllImport("ntdll.dll")]
        private static extern int NtResumeProcess(IntPtr process);

        [StructLayout(LayoutKind.Sequential)]
        private struct Limits
        {
            public long ProcessTime;
            public long GroupTime;
            public int Flags;
            public UIntPtr LeastMemory;
            public UIntPtr MostMemory;
            public int MostProcesses;
            public UIntPtr Affinity;
            public int Priority;
            public int Scheduling;
            public long ReadCount;
            public long WriteCount;
            public long OtherCount;
            public long ReadBytes;
            public long WriteBytes;
            public long OtherBytes;
            public UIntPtr ProcessMemory;
            public UIntPtr GroupMemory;
            public UIntPtr PeakProcessMemory;
            public UIntPtr PeakGroupMemory;
        }
    }
}
