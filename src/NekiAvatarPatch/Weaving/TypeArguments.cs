using dnlib.DotNet;

namespace NekiAvatarPatch.Weaving;

// Turns the T of a generic type or method into the type it stands for.
internal static class TypeArguments
{
    public static TypeSig FillIn(
        ITypeDefOrRef holder,
        IList<TypeSig>? methodArguments,
        TypeSig type)
    {
        return type switch
        {
            GenericMVar own when methodArguments != null => methodArguments[(int)own.Number],
            GenericVar own when holder.ToTypeSig() is GenericInstSig known => known.GenericArguments[(int)own.Number],
            GenericInstSig generic => new GenericInstSig(
                generic.GenericType,
                generic.GenericArguments.Select(item => FillIn(holder, methodArguments, item)).ToArray()),
            SZArraySig => new SZArraySig(FillIn(holder, methodArguments, type.Next)),
            ByRefSig => new ByRefSig(FillIn(holder, methodArguments, type.Next)),
            _ => type,
        };
    }
}
