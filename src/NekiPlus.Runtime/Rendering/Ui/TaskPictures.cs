using System;
using System.Collections.Generic;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The newest picture of each video, or its map's picture before that.
    public sealed class TaskPictures : IDisposable
    {
        private readonly Dictionary<RenderTask, Picture> pictures =
            new Dictionary<RenderTask, Picture>();

        public Picture Of(RenderTask task)
        {
            if (!pictures.TryGetValue(task, out Picture picture))
            {
                picture = new Picture();
                pictures[task] = picture;
                MapPicture.LoadInto(picture, task.Ticket.PicturePath);
            }
            if (task.Pictures.Number > 0)
            {
                picture.Take(task.Pictures);
            }
            return picture;
        }

        public void Forget(RenderTask task)
        {
            if (pictures.TryGetValue(task, out Picture picture))
            {
                picture.Dispose();
                pictures.Remove(task);
            }
        }

        public void Dispose()
        {
            foreach (Picture picture in pictures.Values)
            {
                picture.Dispose();
            }
            pictures.Clear();
        }
    }
}
