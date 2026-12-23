using System;

namespace NekiPlus.Runtime.Rendering.Client
{
    // Hears every line the program says, and null once it has closed.
    public delegate IHiddenProcess ProcessStarter(WorkerFolder folder,
        string replay, bool isBackground, Action<string?> hear);

    public interface IHiddenProcess : IDisposable
    {
        void Send(string line);

        void SetBackground(bool isBackground);

        void Suspend(bool suspended);
    }
}
