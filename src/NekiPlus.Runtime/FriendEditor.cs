using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NekiPlus.Runtime
{
    // Changes one profile's friend list, one step at a time, and says what
    // happened. The friends page only shows it.
    public sealed class FriendEditor
    {
        private readonly FriendBook book;
        private readonly FriendEditorCalls calls;
        private Friend? removed;
        private int removedPlace;
        private bool isAdding;

        public FriendEditor(
            FriendBook book, string profile, FriendEditorCalls calls)
        {
            this.book = book;
            this.calls = calls;
            Profile = profile;
        }

        public event Action? Changed;

        public event Action? Added;

        public string Profile { get; }

        public List<Friend> Friends => book.Of(Profile);

        public FriendEditorStep Step { get; private set; }

        // The profiles this list can be copied to, read when picking starts.
        public List<string> OtherProfiles { get; private set; } =
            new List<string>();

        public string Target { get; private set; } = string.Empty;

        public string Note { get; private set; } = string.Empty;

        public FriendNoteTone Tone { get; private set; }

        public bool CanUndo => removed != null;

        public int FriendsOf(string profile)
        {
            return book.Of(profile).Count;
        }

        public void Add(string typed)
        {
            string name = typed.Trim();
            if (isAdding || name.Length == 0)
            {
                return;
            }
            isAdding = true;
            Show(FriendEditorStep.List, "looking up username…");
            calls.InBackground(() => LookUp(name));
        }

        public void Remove(Friend friend)
        {
            int place = Friends.FindIndex(other => other.Id == friend.Id);
            if (place < 0 || !Save(() =>
                FriendPanel.Remove(book, Profile, friend.Id)))
            {
                return;
            }
            Show(FriendEditorStep.List, "removed " + friend.Name + ".");
            removed = friend;
            removedPlace = place;
        }

        public void Undo()
        {
            if (removed is Friend friend && Save(() =>
                FriendPanel.Restore(book, Profile, friend, removedPlace)))
            {
                Show(FriendEditorStep.List,
                    friend.Name + " is back.", FriendNoteTone.Good);
            }
        }

        public void AskClear()
        {
            if (!isAdding && Friends.Count > 0)
            {
                Show(FriendEditorStep.AskClear);
            }
        }

        public void PickProfile()
        {
            if (isAdding || Friends.Count == 0)
            {
                return;
            }
            OtherProfiles = calls.Profiles().Where(name => !string.Equals(
                name, Profile, StringComparison.OrdinalIgnoreCase)).ToList();
            if (OtherProfiles.Count == 0)
            {
                Show(FriendEditorStep.List, "there is no other profile yet.");
                return;
            }
            Show(FriendEditorStep.PickProfile);
        }

        public void CloneTo(string target)
        {
            Target = target;
            if (FriendsOf(target) > 0)
            {
                Show(FriendEditorStep.AskReplace);
                return;
            }
            Clone();
        }

        public void Confirm()
        {
            if (Step == FriendEditorStep.AskReplace)
            {
                Clone();
            }
            else if (Step == FriendEditorStep.AskClear
                && Save(() => FriendPanel.Clear(book, Profile)))
            {
                Show(FriendEditorStep.List);
            }
        }

        public void Cancel()
        {
            Show(FriendEditorStep.List);
        }

        private void Clone()
        {
            if (Save(() => FriendPanel.Clone(book, Profile, Target)))
            {
                Show(FriendEditorStep.List,
                    "copied to " + Target + ".", FriendNoteTone.Good);
            }
        }

        private void LookUp(string name)
        {
            Friend? found = null;
            string? problem = null;
            try
            {
                found = FriendLookup.Read(calls.LookUp(name));
            }
            catch (Exception)
            {
                problem = "could not look up username.";
            }
            calls.OnGameThread(() => FinishAdd(found, problem));
        }

        // The page may be closed by now. The friend is still added.
        private void FinishAdd(Friend? found, string? problem)
        {
            isAdding = false;
            if (problem == null && !Save(() =>
                problem = FriendPanel.Add(book, Profile, found)))
            {
                return;
            }
            if (problem != null)
            {
                Show(FriendEditorStep.List, problem, FriendNoteTone.Bad);
                return;
            }
            Show(FriendEditorStep.List,
                "added " + found!.Name + ".", FriendNoteTone.Good);
            Added?.Invoke();
        }

        private bool Save(Action change)
        {
            try
            {
                change();
            }
            catch (Exception problem) when (problem is IOException
                || problem is UnauthorizedAccessException)
            {
                Show(FriendEditorStep.List,
                    "could not save the list.", FriendNoteTone.Bad);
                return false;
            }
            calls.Saved();
            return true;
        }

        private void Show(FriendEditorStep step, string note = "",
            FriendNoteTone tone = FriendNoteTone.Quiet)
        {
            Step = step;
            Note = note;
            Tone = tone;
            removed = null;
            Changed?.Invoke();
        }
    }
}
