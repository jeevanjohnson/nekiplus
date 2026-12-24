using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace NekiPlus.Runtime.Rendering.Client
{
    // Writes to a second file first, so a crash or a full drive never
    // damages the last good version.
    public sealed class JsonFile<T> where T : class, new()
    {
        private readonly string path;

        public JsonFile(string path)
        {
            this.path = path;
        }

        private string NewPath => path + ".new";

        public T Read()
        {
            if (!File.Exists(path))
            {
                return new T();
            }
            try
            {
                using FileStream file = File.OpenRead(path);
                return Serializer().ReadObject(file) as T ?? new T();
            }
            catch (SerializationException)
            {
                return new T();
            }
        }

        public void Write(T value)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                WriteNew(value);
                SwapIn();
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private void WriteNew(T value)
        {
            using FileStream file = File.Create(NewPath);
            Serializer().WriteObject(file, value);
            file.Flush(true);
        }

        private void SwapIn()
        {
            if (File.Exists(path))
            {
                File.Replace(NewPath, path, null);
                return;
            }
            File.Move(NewPath, path);
        }

        private static DataContractJsonSerializer Serializer()
        {
            return new DataContractJsonSerializer(typeof(T));
        }
    }
}
