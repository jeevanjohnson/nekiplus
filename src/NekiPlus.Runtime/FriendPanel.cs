using System;
using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime
{
    public static class FriendPanel
    {
        public static string? Add(
            FriendBook book, string profile, Friend? found)
        {
            if (found == null || found.Id <= 0 || string.IsNullOrWhiteSpace(found.Name))
            {
                return "username not found.";
            }
            if (string.Equals(profile, found.Name,
                StringComparison.OrdinalIgnoreCase))
            {
                return "you cannot add yourself.";
            }
            List<Friend> friends = book.Of(profile);
            if (friends.Any(friend => friend.Id == found.Id
                || string.Equals(friend.Name, found.Name,
                    StringComparison.OrdinalIgnoreCase)))
            {
                return "already a friend.";
            }
            friends.Add(found);
            book.Set(profile, friends);
            return null;
        }

        public static void Remove(
            FriendBook book, string profile, long id)
        {
            book.Set(profile, book.Of(profile)
                .Where(friend => friend.Id != id).ToList());
        }

        // Puts a removed friend back where they were.
        public static void Restore(
            FriendBook book, string profile, Friend friend, int place)
        {
            List<Friend> friends = book.Of(profile);
            if (friends.Any(other => other.Id == friend.Id))
            {
                return;
            }
            friends.Insert(Math.Min(place, friends.Count), friend);
            book.Set(profile, friends);
        }

        public static void Clear(FriendBook book, string profile)
        {
            book.Set(profile, new List<Friend>());
        }

        public static void Clone(
            FriendBook book, string source, string target)
        {
            book.Set(target, book.Of(source));
        }
    }
}
