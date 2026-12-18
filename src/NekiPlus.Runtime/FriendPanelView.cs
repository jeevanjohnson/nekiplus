using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;

namespace NekiPlus.Runtime
{
    public static class FriendPanelView
    {
        private static readonly ConditionalWeakTable<object, View> Views =
            new ConditionalWeakTable<object, View>();
        private static readonly ConditionalWeakTable<object, View> Inputs =
            new ConditionalWeakTable<object, View>();

        public static void RegisterInput(object screen, object input)
        {
            if (Views.TryGetValue(screen, out View? view))
            {
                Inputs.Add(input, view);
            }
        }

        public static bool HandleInputKey(object input, int key, bool pressed)
        {
            if (!pressed || key != 13
                || !Inputs.TryGetValue(input, out View? view) || !view.Active)
            {
                return false;
            }
            view.Add();
            return true;
        }

        public static void Attach(object screen, string store, string profile,
            NekiCalls calls, string[] names, Func<string, string> lookup,
            Func<List<string>> profiles)
        {
            View view = new View(screen, store, profile, calls, names,
                lookup, profiles);
            Views.Add(screen, view);
            view.Link("friends", 500f, 57f, () => Open(screen), false);
            view.MoveBin();
        }

        public static void Open(object screen)
        {
            if (!Views.TryGetValue(screen, out View? view)) return;
            view.Active = true;
            view.ResetModes();
            view.SetTitle(profileTitle: true);
            view.Message = string.Empty;
            view.SetInput(Hint(screen));
            view.Redraw();
        }

        public static bool Draw(object screen)
        {
            if (!Views.TryGetValue(screen, out View? view) || !view.Active)
                return false;
            view.Draw();
            return true;
        }

        public static string? Hint(object screen)
        {
            return Views.TryGetValue(screen, out View? view) && view.Active
                ? "add by osu! username" : null;
        }

        public static bool Focus(object screen)
        {
            if (Views.TryGetValue(screen, out View? view) && view.Active)
            {
                view.ClearHint();
                return true;
            }
            return false;
        }

        public static bool Filter(object screen)
        {
            return Hint(screen) != null;
        }

        public static bool HandleKey(object screen, object key)
        {
            if (!Views.TryGetValue(screen, out View? view) || !view.Active
                || Convert.ToInt32(key) != 13) return false;
            view.Add();
            return true;
        }

        public static void Leave(object screen)
        {
            if (Views.TryGetValue(screen, out View? view))
            {
                view.Active = false;
                view.SetTitle(profileTitle: false);
                view.SetInput("");
            }
        }

        private sealed class View
        {
            private const BindingFlags Flags = BindingFlags.Instance
                | BindingFlags.Public | BindingFlags.NonPublic;
            private readonly object screen;
            private readonly string store;
            private readonly string profile;
            private readonly NekiCalls calls;
            private readonly PanelNames names;
            private readonly Func<string, string> lookup;
            private readonly Func<List<string>> profiles;
            private readonly FriendBook book;
            private bool adding;
            private Action? confirm;
            private bool choosing;
            public bool Active;
            public string Message = string.Empty;

            public View(object screen, string store, string profile,
                NekiCalls calls, string[] names, Func<string, string> lookup,
                Func<List<string>> profiles)
            {
                this.screen = screen;
                this.store = store;
                this.profile = profile;
                this.calls = calls;
                this.names = new PanelNames(names);
                this.lookup = lookup;
                this.profiles = profiles;
                book = FriendBook.Shared(store);
            }

            private object? Field(string name)
            {
                return screen.GetType().GetField(name, Flags)
                    ?.GetValue(screen);
            }

            public void SetTitle(bool profileTitle)
            {
                object title = screen.GetType().GetField("NekiPlusTitleText",
                    Flags)!.GetValue(screen)!;
                Invoke(title, "SetText", profile + (profileTitle
                    ? "'s friends" : "'s top plays"));
            }
            public void ResetModes()
            {
                confirm = null;
                choosing = false;
                SetFlag(names.MostPlayed, false);
                SetFlag(names.Bin, false);
            }

            private void SetFlag(string name, bool value)
            {
                screen.GetType().GetField(name, Flags)
                    ?.SetValue(screen, value);
            }

            private static object? Invoke(object target, string name,
                params object?[] args)
            {
                return target.GetType().GetMethods(Flags)
                    .First(method => method.Name == name
                        && method.GetParameters().Length == args.Length
                        && method.GetParameters().Select((parameter, index) =>
                            args[index] == null || parameter.ParameterType
                                .IsInstanceOfType(args[index])).All(value => value))
                    .Invoke(target, args);
            }

            public void Redraw()
            {
                Invoke(screen, names.Redraw);
            }

            public void SetInput(string? text)
            {
                object? input = Field(names.Input);
                if (input != null) Invoke(input, "SetText", text ?? "");
            }

            public void Draw()
            {
                List<Friend> friends = book.Of(profile);
                object? header = Field(names.Header);
                if (header != null)
                    Invoke(header, "SetText", "friends · " + friends.Count);
                foreach (string name in names.HiddenLinks)
                {
                    object? link = Field(name);
                    if (link != null) Invoke(link, "SetText", "");
                }
                Link("← back", 0f, 0f, () =>
                {
                    Active = false;
                    SetTitle(profileTitle: false);
                    SetInput("");
                    Redraw();
                });
                Text("each friend adds about a second the first time "
                    + "a map's friend ranking loads.", 0f, 22f, true);
                Text(Message, 0f, 40f, true);
                if (confirm != null)
                {
                    Link("confirm", 0f, 62f, () =>
                    {
                        Action action = confirm;
                        confirm = null;
                        action();
                        Changed();
                    });
                    Link("cancel", 80f, 62f, () =>
                    {
                        confirm = null;
                        Message = "";
                        Redraw();
                    });
                    Resize(100f);
                    return;
                }
                if (choosing)
                {
                    float top = 62f;
                    foreach (string target in profiles().Where(name =>
                        !string.Equals(name, profile,
                            StringComparison.OrdinalIgnoreCase)))
                    {
                        string selected = target;
                        Link(target, 0f, top, () => Clone(selected));
                        top += 24f;
                    }
                    Link("cancel", 200f, 62f, () =>
                    {
                        choosing = false;
                        Redraw();
                    });
                    Resize(top + 20f);
                    return;
                }
                Link("remove all", 0f, 62f, () =>
                {
                    if (adding) return;
                    Message = "remove all " + friends.Count + " friends?";
                    confirm = () => FriendPanel.Clear(book, profile);
                    Redraw();
                });
                Link("clone to profile…", 100f, 62f, () =>
                {
                    if (adding) return;
                    choosing = true;
                    Redraw();
                });
                float row = 90f;
                foreach (Friend friend in friends)
                {
                    Friend selected = friend;
                    Avatar(friend, row + 32f);
                    Text(friend.Name, 80f, row + 24f);
                    Link("✕", 460f, row + 24f, () =>
                    {
                        FriendPanel.Remove(book, profile, selected.Id);
                        Changed();
                    });
                    row += 68f;
                }
                Resize(row + 20f);
            }

            public void ClearHint()
            {
                object? input = Field(names.Input);
                if (input != null && (string?)Invoke(input, "GetText")
                    == "add by osu! username") SetInput("");
            }

            private bool IsClosed()
            {
                return Field(names.Closed) is bool closed && closed;
            }

            public void MoveBin()
            {
                object? bin = Field(names.BinLink);
                if (bin == null) return;
                FieldInfo? position = bin.GetType().GetField(names.Position, Flags);
                object? vector = position?.GetValue(bin);
                if (vector == null) return;
                FieldInfo? x = vector.GetType().GetField("X");
                if (x == null) return;
                x.SetValue(vector, Convert.ToSingle(x.GetValue(vector)) - 65f);
                position!.SetValue(bin, vector);
            }

            private void Resize(float height)
            {
                object? list = Field(names.List);
                if (list == null) return;
                Type vector = screen.GetType().Assembly.GetType(names.VectorType, true)!;
                object size = Activator.CreateInstance(vector,
                    new object[] { 500f, height })!;
                Invoke(list, names.Resize, size);
            }
            private void Avatar(Friend friend, float top)
            {
                Assembly assembly = screen.GetType().Assembly;
                Type userType = assembly.GetType(names.UserType, true)!;
                ConstructorInfo userConstructor = userType.GetConstructors(Flags)
                    .Single(value => value.GetParameters().Length == 2
                        && value.GetParameters()[0].ParameterType == typeof(int)
                        && value.GetParameters()[1].ParameterType == typeof(string));
                object user = userConstructor.Invoke(new object[]
                    { checked((int)friend.Id), friend.Name });
                Type vectorType = assembly.GetType(names.VectorType, true)!;
                object position = Activator.CreateInstance(vectorType,
                    new object[] { 102f, top })!;
                Type spriteType = assembly.GetType(names.SpriteType, true)!;
                ConstructorInfo spriteConstructor = spriteType
                    .GetConstructors(Flags).Single(value =>
                        value.GetParameters().Length == 5);
                object sprite = spriteConstructor.Invoke(new object?[]
                    { null, null, 0, position, 0.94f });
                Invoke(user, names.DrawAvatar, sprite, 64f);
                Invoke(screen, names.AddRow, sprite);
            }

            private void Clone(string target)
            {
                choosing = false;
                int count = book.Of(target).Count;
                Action copy = () => FriendPanel.Clone(book, profile, target);
                if (count == 0) { copy(); Changed(); return; }
                Message = "replace " + target + "'s " + count
                    + " friends with these " + book.Of(profile).Count + "?";
                confirm = copy;
                Redraw();
            }

            private void Changed()
            {
                Message = "";
                FriendRanking.RefreshShared(store, profile);
                Redraw();
            }

            public void Add()
            {
                object? input = Field(names.Input);
                string name = input == null ? ""
                    : (string?)Invoke(input, "GetText") ?? "";
                name = name.Trim();
                if (adding || confirm != null || choosing || name.Length == 0
                    || name == "add by osu! username") return;
                adding = true;
                Message = "looking up username…";
                Redraw();
                ThreadPool.QueueUserWorkItem(state =>
                {
                    Friend? found = null;
                    string? error = null;
                    try
                    {
                        string json = lookup(name);
                        using (MemoryStream stream = new MemoryStream(
                            System.Text.Encoding.UTF8.GetBytes(json ?? "null")))
                        {
                            User? user = (User?)new DataContractJsonSerializer(
                                typeof(User)).ReadObject(stream);
                            if (user != null)
                                found = new Friend(user.Id, user.Name ?? "");
                        }
                    }
                    catch (Exception) { error = "could not look up username."; }
                    calls.OnGameThread(() =>
                    {
                        adding = false;
                        if (IsClosed()) return;
                        Message = error ?? FriendPanel.Add(book, profile, found)
                            ?? "";
                        if (Message.Length == 0)
                        {
                            SetInput("");
                            FriendRanking.RefreshShared(store, profile);
                        }
                        Redraw();
                    });
                });
            }

            public void Text(
                string text, float left, float top, bool quiet = false)
            {
                Make(text, left, top, null, true, quiet);
            }

            public void Link(string text, float left, float top,
                Action action, bool row = true)
            {
                Make(text, left, top, action, row);
            }

            private void Make(string text, float left, float top,
                Action? action, bool row, bool quiet = false)
            {
                Assembly assembly = screen.GetType().Assembly;
                Type textType = assembly.GetType(names.TextType, true)!;
                Type vectorType = assembly.GetType(names.VectorType, true)!;
                Type colorType = assembly.GetType(names.ColorType, true)!;
                float start = row ? 70f : HeaderLeft();
                object vector = Activator.CreateInstance(vectorType,
                    new object[] { start + left, top })!;
                byte red = action != null ? (byte)79 : quiet ? (byte)170 : (byte)255;
                byte green = action != null ? (byte)179 : quiet ? (byte)170 : (byte)255;
                byte blue = action != null ? (byte)246 : quiet ? (byte)170 : (byte)255;
                object color = Activator.CreateInstance(colorType,
                    new object[] { red, green, blue })!;
                ConstructorInfo constructor = textType.GetConstructors(Flags)
                    .First(value => value.GetParameters().Length == 6);
                object sprite = constructor.Invoke(new object[]
                    { text, quiet ? 13f : 16f, vector, 0.95f, true, color });
                if (action != null)
                {
                    FieldInfo? clickable = sprite.GetType()
                        .GetField(names.Clickable, Flags);
                    clickable?.SetValue(sprite, true);
                    MethodInfo register = sprite.GetType().GetMethods(Flags)
                        .First(method => method.Name == names.RegisterClick
                            && method.GetParameters().Length == 1
                            && typeof(Delegate).IsAssignableFrom(
                                method.GetParameters()[0].ParameterType));
                    Type callback = register.GetParameters()[0].ParameterType;
                    Delegate handler = callback == typeof(Action) ? action
                        : new EventHandler((sender, args) => action());
                    register.Invoke(sprite, new object[] { handler });
                }
                if (!row)
                {
                    FieldInfo? origin = sprite.GetType().GetField(names.Origin, Flags);
                    if (origin != null) origin.SetValue(sprite,
                        Enum.ToObject(origin.FieldType, int.Parse(names.TopRight)));
                }
                Invoke(screen, row ? names.AddRow : names.AddSprite, sprite);
            }

            private float HeaderLeft()
            {
                object header = Field(names.Header)!;
                object position = header.GetType()
                    .GetField(names.Position, Flags)!.GetValue(header)!;
                return Convert.ToSingle(position.GetType()
                    .GetField("X")!.GetValue(position));
            }
        }

        private sealed class PanelNames
        {
            public PanelNames(string[] values)
            {
                TextType = values[0];
                VectorType = values[1];
                ColorType = values[2];
                AddRow = values[3];
                Redraw = values[4];
                Input = values[5];
                Header = values[6];
                BinLink = values[7];
                MostPlayedLink = values[8];
                SortLink = values[9];
                PlaysLink = values[10];
                ImportLink = values[11];
                List = values[12];
                MostPlayed = values[13];
                Bin = values[14];
                AddSprite = values[15];
                RegisterClick = values[16];
                Clickable = values[17];
                Origin = values[18];
                TopRight = values[19];
                Position = values[20];
                Resize = values[21];
                Closed = values[22];
                UserType = values[23];
                DrawAvatar = values[24];
                SpriteType = values[25];
            }

            public string TextType { get; }

            public string VectorType { get; }

            public string ColorType { get; }

            public string AddRow { get; }

            public string Redraw { get; }

            public string Input { get; }

            public string Header { get; }

            public string BinLink { get; }

            public string MostPlayedLink { get; }

            public string SortLink { get; }

            public string PlaysLink { get; }

            public string ImportLink { get; }

            public string List { get; }

            public string MostPlayed { get; }

            public string Bin { get; }

            public string AddSprite { get; }

            public string RegisterClick { get; }

            public string Clickable { get; }

            public string Origin { get; }

            public string TopRight { get; }

            public string Position { get; }

            public string Resize { get; }

            public string Closed { get; }

            public string UserType { get; }

            public string DrawAvatar { get; }

            public string SpriteType { get; }

            public string[] HiddenLinks => new[]
            {
                BinLink, MostPlayedLink, SortLink, PlaysLink, ImportLink,
            };
        }

        [DataContract]
        private sealed class User
        {
            [DataMember(Name = "id")]
            public long Id { get; set; }
            [DataMember(Name = "username")]
            public string? Name { get; set; }
        }
    }
}
