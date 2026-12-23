using dnlib.DotNet;

namespace NekiAvatarPatch.Weaving;

internal static class TypeFit
{
    public static bool Fits(TypeSig given, TypeSig wanted)
    {
        wanted = wanted.RemovePinnedAndModifiers();
        if (given.FullName == wanted.FullName)
        {
            return true;
        }
        if (given.IsValueType)
        {
            return IsWholeNumber(NumberOf(given)) && wanted.ElementType == ElementType.I4;
        }
        return !given.IsByRef && !given.IsPointer
            && (wanted.ElementType == ElementType.Object || IsKindOf(given, wanted));
    }

    public static bool IsSmallNumber(TypeSig type)
    {
        ElementType number = NumberOf(type);
        return number == ElementType.Boolean || IsWholeNumber(number);
    }

    // An enum passes as the number it is made of.
    private static ElementType NumberOf(TypeSig type)
    {
        TypeDef? definition = type.ElementType == ElementType.ValueType
            ? type.ToTypeDefOrRef().ResolveTypeDef()
            : null;
        return definition?.IsEnum == true ? definition.GetEnumUnderlyingType().ElementType : type.ElementType;
    }

    // The runtime takes a 32-bit number for every smaller one; a bool is not a number.
    private static bool IsWholeNumber(ElementType type)
    {
        return type is ElementType.I1 or ElementType.U1 or ElementType.I2 or ElementType.U2
            or ElementType.I4 or ElementType.U4;
    }

    private static bool IsKindOf(TypeSig given, TypeSig wanted)
    {
        for (ITypeDefOrRef? type = given.ToTypeDefOrRef(); type != null; type = BaseOf(type))
        {
            if (IsSameOrLooser(type.ToTypeSig(), wanted) || ContractsOf(type).Any(own => IsSameOrLooser(own, wanted)))
            {
                return true;
            }
        }
        return false;
    }

    private static ITypeDefOrRef? BaseOf(ITypeDefOrRef type)
    {
        ITypeDefOrRef? parent = type.ResolveTypeDef()?.BaseType;
        return parent == null ? null : TypeArguments.FillIn(type, null, parent.ToTypeSig()).ToTypeDefOrRef();
    }

    private static IEnumerable<TypeSig> ContractsOf(ITypeDefOrRef type)
    {
        IEnumerable<InterfaceImpl> contracts = type.ResolveTypeDef()?.Interfaces ?? Enumerable.Empty<InterfaceImpl>();
        return contracts.Select(own => TypeArguments.FillIn(type, null, own.Interface.ToTypeSig()));
    }

    // .NET itself is not at hand to look into, so of two of its generic types only the items are
    // compared: a List of rows passes as an IEnumerable of whatever a row is.
    private static bool IsSameOrLooser(TypeSig given, TypeSig wanted)
    {
        if (given.FullName == wanted.FullName)
        {
            return true;
        }
        return given is GenericInstSig own && wanted is GenericInstSig asked
            && own.GenericArguments.Count == asked.GenericArguments.Count
            && own.GenericArguments.Zip(asked.GenericArguments, ItemFits).All(fits => fits);
    }

    private static bool ItemFits(TypeSig given, TypeSig wanted)
    {
        return given.FullName == wanted.FullName || (!given.IsValueType && Fits(given, wanted));
    }
}
