using System.Collections.Generic;
using System.IO;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class SavedQueue
    {
        private readonly JsonFile<List<RenderTicket>> file;

        public SavedQueue(string folder)
        {
            file = new JsonFile<List<RenderTicket>>(
                Path.Combine(folder, "queue.json"));
        }

        public List<RenderTicket> Read()
        {
            return file.Read();
        }

        public void Write(List<RenderTicket> tickets)
        {
            file.Write(tickets);
        }
    }
}
