using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;

namespace NekiPlus.Runtime.Rendering
{
    // neki's names are scrambled and change between builds, so the patcher
    // finds each member and writes its metadata token under a plain name.
    public sealed class GameMembers
    {
        public const string ResourceName = "NekiPlus.members.txt";

        private readonly Module module;
        private readonly Dictionary<string, int> tokens;

        private GameMembers(Module module, Dictionary<string, int> tokens)
        {
            this.module = module;
            this.tokens = tokens;
        }

        public static GameMembers Load(Assembly game)
        {
            Dictionary<string, int> tokens = new Dictionary<string, int>();
            using Stream stream = game.GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException("member list missing");
            using StreamReader reader = new StreamReader(stream);
            while (reader.ReadLine() is string line)
            {
                string[] parts = line.Split('=');
                tokens[parts[0]] = int.Parse(
                    parts[1], NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture);
            }
            return new GameMembers(game.ManifestModule, tokens);
        }

        public FieldInfo Field(string name)
        {
            return module.ResolveField(tokens[name])
                ?? throw new MissingFieldException(name);
        }

        public MethodInfo Method(string name)
        {
            return (MethodInfo)(module.ResolveMethod(tokens[name])
                ?? throw new MissingMethodException(name));
        }

        public ConstructorInfo Constructor(string name)
        {
            return (ConstructorInfo)(module.ResolveMethod(tokens[name])
                ?? throw new MissingMethodException(name));
        }

        public Type Type(string name)
        {
            return module.ResolveType(tokens[name]);
        }
    }
}
