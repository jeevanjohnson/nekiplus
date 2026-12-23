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
            view.HeaderLink("friends", 500f, 57f, () => Open(screen));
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
            private const float RowLeft = 70f;
            private const float RightEdge = 472f;
            private const float AvatarDrawSize = 64f;
            private const float AvatarShownSize = 42f;
            private const float RowHeight = 46f;
            private const float ListTop = 72f;
            private const string Notice = "each friend adds ~1s the first"
                + " time a map's friend ranking loads";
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
                ShowHeader(friends.Count);
                Write("← top plays", 0f, 0f, TextStyle.Link, Back);
                Write(Notice, 0f, 24f, TextStyle.Quiet);
                Write(Message, 0f, 42f, TextStyle.Note);
                float bottom = confirm != null ? DrawConfirm()
                    : choosing ? DrawChoices()
                    : DrawFriends(friends);
                Resize(bottom + 20f);
            }

            private void ShowHeader(int count)
            {
                object? header = Field(names.Header);
                if (header != null)
                    Invoke(header, "SetText", "friends · " + count);
                foreach (string name in names.HiddenLinks)
                {
                    object? link = Field(name);
                    if (link != null) Invoke(link, "SetText", "");
                }
            }

            private void Back()
            {
                Active = false;
                SetTitle(profileTitle: false);
                SetInput("");
                Redraw();
            }

            private float DrawConfirm()
            {
                Write("confirm", 0f, ListTop - 8f, TextStyle.Link, () =>
                {
                    Action action = confirm!;
                    confirm = null;
                    action();
                    Changed();
                });
                Write("cancel", 80f, ListTop - 8f, TextStyle.Link, () =>
                {
                    confirm = null;
                    Message = "";
                    Redraw();
                });
                return ListTop + 16f;
            }

            private float DrawChoices()
            {
                float top = ListTop - 8f;
                Write("cancel", 0f, top, TextStyle.Link, () =>
                {
                    choosing = false;
                    Redraw();
                });
                foreach (string target in OtherProfiles())
                {
                    top += 24f;
                    string selected = target;
                    Write(target, 0f, top, TextStyle.Link,
                        () => Clone(selected));
                }
                return top + 24f;
            }

            private IEnumerable<string> OtherProfiles()
            {
                return profiles().Where(name => !string.Equals(
                    name, profile, StringComparison.OrdinalIgnoreCase));
            }

            private float DrawFriends(List<Friend> friends)
            {
                Write("clear all", RightEdge, 2f, TextStyle.SmallLink,
                    () => AskClear(friends.Count), Placement.RowRight);
                Write("clone to…", RightEdge - 76f, 2f, TextStyle.SmallLink,
                    StartChoosing, Placement.RowRight);
                float top = ListTop;
                foreach (Friend friend in friends)
                {
                    DrawFriend(friend, top);
                    top += RowHeight;
                }
                return top;
            }

            private void DrawFriend(Friend friend, float top)
            {
                float middle = top + RowHeight / 2f;
                Avatar(friend, middle);
                Write(friend.Name, AvatarShownSize + 12f, middle - 10f,
                    TextStyle.Plain);
                Write("remove", RightEdge, middle - 8f, TextStyle.Faint, () =>
                {
                    FriendPanel.Remove(book, profile, friend.Id);
                    Changed();
                }, Placement.RowRight);
            }

            private void AskClear(int count)
            {
                if (adding) return;
                Message = "remove all " + count + " friends?";
                confirm = () => FriendPanel.Clear(book, profile);
                Redraw();
            }

            private void StartChoosing()
            {
                if (adding) return;
                choosing = true;
                Redraw();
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
            private void Avatar(Friend friend, float middle)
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
                float half = AvatarShownSize / 2f;
                object position = Activator.CreateInstance(vectorType,
                    new object[] { RowLeft + half, middle })!;
                Type spriteType = assembly.GetType(names.SpriteType, true)!;
                ConstructorInfo spriteConstructor = spriteType
                    .GetConstructors(Flags).Single(value =>
                        value.GetParameters().Length == 5);
                object sprite = spriteConstructor.Invoke(new object?[]
                    { null, null, 0, position, 0.94f });
                Invoke(user, names.DrawAvatar, sprite, AvatarDrawSize);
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
                    calls.OnGameThread(() => FinishAdd(found, error));
                });
            }

            // A player who left the friends view still gets the friend they asked for, but sees nothing change.
            private void FinishAdd(Friend? found, string? lookupError)
            {
                adding = false;
                string? problem = lookupError
                    ?? FriendPanel.Add(book, profile, found);
                bool added = problem == null;
                if (added)
                {
                    FriendRanking.RefreshShared(store, profile);
                }
                if (!Active || IsClosed())
                {
                    return;
                }
                Message = problem ?? "";
                if (added)
                {
                    SetInput("");
                }
                Redraw();
            }

            public void HeaderLink(
                string text, float left, float top, Action action)
            {
                Write(text, left, top, TextStyle.Link, action,
                    Placement.Header);
            }

            private void Write(string text, float left, float top,
                TextStyle style, Action? action = null,
                Placement placement = Placement.Row)
            {
                Assembly assembly = screen.GetType().Assembly;
                Type textType = assembly.GetType(names.TextType, true)!;
                Type vectorType = assembly.GetType(names.VectorType, true)!;
                Type colorType = assembly.GetType(names.ColorType, true)!;
                float start = placement == Placement.Header
                    ? HeaderLeft() : RowLeft;
                object vector = Activator.CreateInstance(vectorType,
                    new object[] { start + left, top })!;
                object color = Activator.CreateInstance(colorType,
                    new object[] { style.Red, style.Green, style.Blue })!;
                ConstructorInfo constructor = textType.GetConstructors(Flags)
                    .First(value => value.GetParameters().Length == 6);
                object sprite = constructor.Invoke(new object[]
                    { text, style.Size, vector, 0.95f, true, color });
                if (action != null) MakeClickable(sprite, action);
                if (placement != Placement.Row) AlignRight(sprite);
                Invoke(screen, placement == Placement.Header
                    ? names.AddSprite : names.AddRow, sprite);
            }

            private void MakeClickable(object sprite, Action action)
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

            private void AlignRight(object sprite)
            {
                FieldInfo? origin = sprite.GetType()
                    .GetField(names.Origin, Flags);
                if (origin == null) return;
                origin.SetValue(sprite, Enum.ToObject(
                    origin.FieldType, int.Parse(names.TopRight)));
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

        private enum Placement
        {
            Row,
            RowRight,
            Header,
        }

        private sealed class TextStyle
        {
            public static readonly TextStyle Plain = new TextStyle(16f, 255, 255, 255);
            public static readonly TextStyle Note = new TextStyle(13f, 255, 255, 255);
            public static readonly TextStyle Quiet = new TextStyle(13f, 170, 170, 170);
            public static readonly TextStyle Faint = new TextStyle(13f, 125, 130, 140);
            public static readonly TextStyle Link = new TextStyle(16f, 79, 179, 246);
            public static readonly TextStyle SmallLink = new TextStyle(13f, 79, 179, 246);

            private TextStyle(float size, byte red, byte green, byte blue)
            {
                Size = size;
                Red = red;
                Green = green;
                Blue = blue;
            }

            public float Size { get; }

            public byte Red { get; }

            public byte Green { get; }

            public byte Blue { get; }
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
