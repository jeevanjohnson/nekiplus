using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace NekiPlus.Runtime
{
    // Every neki profile's friend list, kept in one file next to neki's own profile store.
    public sealed class FriendBook
    {
        public const string FileName = "nekiplus.friends.json";

        private static readonly object SharedGate = new object();
        private static FriendBook? shared;

        private readonly string path;
        private readonly object gate = new object();
        private Dictionary<string, List<Friend>> lists = NewLists();
        private DateTime loadedWriteTime = DateTime.MinValue;

        public FriendBook(string path)
        {
            this.path = path;
        }

        public static FriendBook Shared(string profileStorePath)
        {
            string folder = Path.GetDirectoryName(profileStorePath) ?? string.Empty;
            string path = Path.Combine(folder, FileName);
            lock (SharedGate)
            {
                if (shared == null || shared.path != path)
                {
                    shared = new FriendBook(path);
                }
                return shared;
            }
        }

        public List<Friend> Of(string profile)
        {
            lock (gate)
            {
                ReloadIfChanged();
                return lists.TryGetValue(profile ?? string.Empty, out List<Friend>? list)
                    ? new List<Friend>(list)
                    : new List<Friend>();
            }
        }

        public bool Has(string profile, long id, string name)
        {
            return Of(profile).Any(friend => IsSamePlayer(friend, id, name));
        }

        public void Set(string profile, List<Friend> friends)
        {
            lock (gate)
            {
                ReloadIfChanged();
                lists[profile] = new List<Friend>(friends);
                Save();
            }
        }

        private static bool IsSamePlayer(Friend friend, long id, string name)
        {
            if (id > 0)
            {
                return friend.Id == id;
            }
            return string.Equals(friend.Name, name, StringComparison.OrdinalIgnoreCase);
        }

        private static Dictionary<string, List<Friend>> NewLists()
        {
            return new Dictionary<string, List<Friend>>(StringComparer.OrdinalIgnoreCase);
        }

        // The file can be edited by hand while the game runs, so a newer file is read again.
        private void ReloadIfChanged()
        {
            DateTime writeTime = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
            if (writeTime == loadedWriteTime)
            {
                return;
            }
            loadedWriteTime = writeTime;
            lists = writeTime == DateTime.MinValue ? NewLists() : Read();
        }

        private Dictionary<string, List<Friend>> Read()
        {
            try
            {
                using (FileStream stream = File.OpenRead(path))
                {
                    FriendFile? file = (FriendFile?)Serializer().ReadObject(stream);
                    return Lists(file);
                }
            }
            catch (Exception exception) when (IsUnreadable(exception))
            {
                return NewLists();
            }
        }

        private static Dictionary<string, List<Friend>> Lists(FriendFile? file)
        {
            Dictionary<string, List<Friend>> read = NewLists();
            if (file?.Profiles == null)
            {
                return read;
            }
            foreach (KeyValuePair<string, List<Friend>> entry in file.Profiles)
            {
                List<Friend> known = entry.Value?.Where(friend => friend != null).ToList()
                    ?? new List<Friend>();
                read[entry.Key] = known;
            }
            return read;
        }

        private static bool IsUnreadable(Exception exception)
        {
            return exception is IOException
                || exception is UnauthorizedAccessException
                || exception is SerializationException;
        }

        private void Save()
        {
            FriendFile file = new FriendFile { Profiles = lists };
            string temporary = path + ".tmp";
            using (FileStream stream = File.Create(temporary))
            {
                Serializer().WriteObject(stream, file);
            }
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            File.Move(temporary, path);
            loadedWriteTime = File.GetLastWriteTimeUtc(path);
        }

        private static DataContractJsonSerializer Serializer()
        {
            DataContractJsonSerializerSettings settings = new DataContractJsonSerializerSettings
            {
                UseSimpleDictionaryFormat = true,
            };
            return new DataContractJsonSerializer(typeof(FriendFile), settings);
        }

        [DataContract]
        private sealed class FriendFile
        {
            [DataMember(Name = "profiles")]
            public Dictionary<string, List<Friend>>? Profiles { get; set; }
        }
    }
}
