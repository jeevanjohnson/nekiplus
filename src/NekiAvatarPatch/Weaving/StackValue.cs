using dnlib.DotNet;

namespace NekiAvatarPatch.Weaving;

// What one place on the stack can hold when an instruction runs.
// A written-out small number or null has no type of its own: it takes the type it is used as.
internal sealed class StackValue
{
    public static readonly StackValue Null = new(Array.Empty<TypeSig>(), isNull: true, isSmallNumber: false);
    public static readonly StackValue SmallNumber = new(Array.Empty<TypeSig>(), isNull: false, isSmallNumber: true);

    private readonly bool isNull;
    private readonly bool isSmallNumber;

    private StackValue(IReadOnlyList<TypeSig> types, bool isNull, bool isSmallNumber)
    {
        Types = types;
        this.isNull = isNull;
        this.isSmallNumber = isSmallNumber;
    }

    public IReadOnlyList<TypeSig> Types { get; }

    public static StackValue Of(TypeSig type)
    {
        return new StackValue(new[] { type.RemovePinnedAndModifiers() }, isNull: false, isSmallNumber: false);
    }

    public StackValue Or(StackValue other)
    {
        IEnumerable<TypeSig> news = other.Types.Where(type => Types.All(known => known.FullName != type.FullName));
        return new StackValue(
            Types.Concat(news).ToArray(), isNull || other.isNull, isSmallNumber || other.isSmallNumber);
    }

    public bool SameAs(StackValue other)
    {
        return Types.Count == other.Types.Count
            && isNull == other.isNull
            && isSmallNumber == other.isSmallNumber;
    }

    public bool Fits(TypeSig wanted)
    {
        return (!isNull || !wanted.IsValueType)
            && (!isSmallNumber || TypeFit.IsSmallNumber(wanted))
            && Types.All(type => TypeFit.Fits(type, wanted));
    }

    public override string ToString()
    {
        IEnumerable<string> names = Types.Select(type => type.FullName);
        if (isNull)
        {
            names = names.Append("null");
        }
        if (isSmallNumber)
        {
            names = names.Append("a small number");
        }
        return string.Join(" or ", names);
    }
}
