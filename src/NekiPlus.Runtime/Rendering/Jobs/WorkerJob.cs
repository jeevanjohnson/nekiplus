using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace NekiPlus.Runtime.Rendering.Jobs
{
    [DataContract]
    public sealed class WorkerJob
    {
        [DataMember]
        public JobKind Kind { get; set; }

        [DataMember]
        public string OutputPath { get; set; } = string.Empty;

        [DataMember]
        public string FfmpegPath { get; set; } = string.Empty;

        [DataMember]
        public string EncoderArguments { get; set; } = string.Empty;

        [DataMember]
        public string PictureShare { get; set; } = string.Empty;

        [DataMember]
        public int Width { get; set; }

        [DataMember]
        public int Height { get; set; }

        [DataMember]
        public int FramesPerSecond { get; set; } = 60;

        [DataMember]
        public int Subframes { get; set; } = 1;

        [DataMember]
        public int? StartMs { get; set; }

        [DataMember]
        public int? EndMs { get; set; }

        [DataMember]
        public bool ShowResults { get; set; }

        [DataMember]
        public bool ShowScoreboard { get; set; }

        // A job saved by an older nekiplus has none.
        [DataMember]
        public List<BoardRow>? BoardRows { get; set; }

        [DataMember]
        public int ReplayMode { get; set; }

        [DataMember]
        public bool ShowKeys { get; set; }

        [DataMember]
        public bool ShowMods { get; set; }

        // How loud a preview is on the speakers, from 0 to 10000.
        [DataMember]
        public int OutputLevel { get; set; }

        public static WorkerJob Read(string path)
        {
            using FileStream file = File.OpenRead(path);
            return (WorkerJob)Serializer().ReadObject(file)!;
        }

        public void Write(string path)
        {
            using FileStream file = File.Create(path);
            Serializer().WriteObject(file, this);
        }

        public WorkerJob With(string outputPath, string pictureShare)
        {
            WorkerJob copy = (WorkerJob)MemberwiseClone();
            copy.OutputPath = outputPath;
            copy.PictureShare = pictureShare;
            return copy;
        }

        private static DataContractJsonSerializer Serializer()
        {
            return new DataContractJsonSerializer(typeof(WorkerJob));
        }
    }
}
