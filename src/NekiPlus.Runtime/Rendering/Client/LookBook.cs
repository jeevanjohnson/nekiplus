using System;
using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    // The looks the player saved, in the order they were made.
    public sealed class LookBook
    {
        public const string FileName = "nekiplus.looks.json";
        public const int LongestName = 16;

        private readonly JsonFile<List<SavedLook>> file;
        private readonly List<SavedLook> looks;

        public LookBook(string path)
        {
            file = new JsonFile<List<SavedLook>>(path);
            looks = file.Read();
        }

        public IReadOnlyList<SavedLook> Looks => looks;

        public string FreeName
        {
            get
            {
                int number = 1;
                while (Find(NameOf(number)) != null)
                {
                    number++;
                }
                return NameOf(number);
            }
        }

        // A name that is taken gets the new look.
        public void Save(string name, Look look)
        {
            string shown = name.Trim();
            if (shown.Length == 0)
            {
                shown = FreeName;
            }
            SavedLook? saved = Find(shown);
            if (saved == null)
            {
                saved = new SavedLook { Name = shown };
                looks.Add(saved);
            }
            saved.Look = look.Copy();
            file.Write(looks);
        }

        public void Remove(SavedLook look)
        {
            looks.Remove(look);
            file.Write(looks);
        }

        private static string NameOf(int number)
        {
            return "my look " + number;
        }

        private SavedLook? Find(string name)
        {
            return looks.FirstOrDefault(look => look.Name.Equals(
                name, StringComparison.OrdinalIgnoreCase));
        }
    }
}
