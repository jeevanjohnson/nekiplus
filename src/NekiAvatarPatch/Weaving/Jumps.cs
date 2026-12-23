namespace NekiAvatarPatch.Weaving;

// What happens to neki's own branches that jump to the place where code is added.
public enum Jumps
{
    RunNewCode,
    SkipNewCode,
}
