using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using NekiPlus.Runtime.Rendering.Jobs;

namespace NekiPlus.Runtime.Rendering.Client
{
    // Everything needed to render one queued video, also after neki has
    // been closed and opened again.
    [DataContract]
    public sealed class RenderTicket
    {
        public RenderTicket(RenderOrder order, WorkerJob job,
            string replayCopy, double guessedSeconds)
        {
            Title = order.Score.Title;
            ShortTitle = order.Score.ShortTitle;
            MapPath = order.Score.Map.Path;
            Play = order.Score.Play;
            PicturePath = order.Score.Map.PicturePath;
            Summary = order.Summary;
            Choices = order.Choices;
            Settings = ConfigText.WithoutSecrets(order.Settings);
            Job = job;
            ReplayCopy = replayCopy;
            GuessedSeconds = guessedSeconds;
        }

        [DataMember(IsRequired = true)]
        public string Title { get; private set; }

        [DataMember(IsRequired = true)]
        public string ShortTitle { get; private set; }

        // Which play it is: difficulty, player and mods.
        [DataMember(IsRequired = true)]
        public string Play { get; private set; }

        [DataMember(IsRequired = true)]
        public string MapPath { get; private set; }

        [DataMember(IsRequired = true)]
        public string PicturePath { get; private set; }

        [DataMember(IsRequired = true)]
        public string Summary { get; private set; }

        [DataMember(IsRequired = true)]
        public RenderChoices Choices { get; private set; }

        [DataMember(IsRequired = true)]
        public Dictionary<string, string> Settings { get; private set; }

        [DataMember(IsRequired = true)]
        public WorkerJob Job { get; private set; }

        [DataMember(IsRequired = true)]
        public string ReplayCopy { get; private set; }

        [DataMember(IsRequired = true)]
        public double GuessedSeconds { get; private set; }

        public RenderTicket With(string outputPath, string pictureShare)
        {
            RenderTicket copy = (RenderTicket)MemberwiseClone();
            copy.Job = Job.With(outputPath, pictureShare);
            return copy;
        }

        public string? MissingFile
        {
            get
            {
                if (!File.Exists(MapPath))
                {
                    return "the map is not on this PC any more.";
                }
                return File.Exists(ReplayCopy) ? null
                    : "the copy of the replay is gone.";
            }
        }
    }
}
