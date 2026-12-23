using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Weaving;

// The value an instruction leaves on the stack, given the values it took.
internal sealed class StackTypes
{
    private readonly MethodDef method;
    private readonly ICorLibTypes types;

    public StackTypes(MethodDef method)
    {
        this.method = method;
        types = method.Module.CorLibTypes;
    }

    // In the order they were pushed, with 'this' first.
    public static IReadOnlyList<TypeSig> ParametersOf(IMethod called)
    {
        IEnumerable<TypeSig> parameters = called.MethodSig.Params.Select(type => InContextOf(called, type));
        bool takesThis = called.MethodSig.HasThis && called.Name != ".ctor";
        return takesThis
            ? parameters.Prepend(called.DeclaringType.ToTypeSig()).ToArray()
            : parameters.ToArray();
    }

    public StackValue Pushed(Instruction instruction, IReadOnlyList<StackValue> taken)
    {
        if (instruction.IsLdcI4())
        {
            return StackValue.SmallNumber;
        }
        if (instruction.IsLdarg())
        {
            return StackValue.Of(instruction.GetParameter(method.Parameters).Type);
        }
        if (instruction.IsLdloc())
        {
            return StackValue.Of(instruction.GetLocal(method.Body.Variables).Type);
        }
        return instruction.OpCode.Code switch
        {
            Code.Ldnull => StackValue.Null,
            Code.Ldfld or Code.Ldsfld => StackValue.Of(FieldType((IField)instruction.Operand)),
            Code.Ldflda or Code.Ldsflda => Address(FieldType((IField)instruction.Operand)),
            Code.Ldloca or Code.Ldloca_S or Code.Ldarga or Code.Ldarga_S =>
                Address(((IVariable)instruction.Operand).Type),
            Code.Call or Code.Callvirt => Returned((IMethod)instruction.Operand),
            Code.Newobj => StackValue.Of(((IMethod)instruction.Operand).DeclaringType.ToTypeSig()),
            Code.Box => Boxed((ITypeDefOrRef)instruction.Operand),
            Code.Castclass or Code.Isinst or Code.Unbox_Any or Code.Ldobj or Code.Ldelem =>
                StackValue.Of(((ITypeDefOrRef)instruction.Operand).ToTypeSig()),
            Code.Unbox or Code.Ldelema => Address(((ITypeDefOrRef)instruction.Operand).ToTypeSig()),
            Code.Newarr => StackValue.Of(new SZArraySig(((ITypeDefOrRef)instruction.Operand).ToTypeSig())),
            Code.Ldelem_Ref or Code.Ldind_Ref => ItemOf(taken[0]),
            Code.Add or Code.Sub or Code.Mul or Code.Div or Code.Rem or Code.And or Code.Or or Code.Xor =>
                taken[0].Types.Count > 0 ? taken[0] : taken[1],
            Code.Neg or Code.Not or Code.Shl or Code.Shr or Code.Shr_Un => taken[0],
            _ => StackValue.Of(FixedType(instruction.OpCode)),
        };
    }

    private TypeSig FixedType(OpCode opCode)
    {
        return opCode.Code switch
        {
            Code.Ldstr => types.String,
            Code.Ceq or Code.Cgt or Code.Cgt_Un or Code.Clt or Code.Clt_Un => types.Boolean,
            Code.Ldlen or Code.Ldftn or Code.Ldvirtftn => types.IntPtr,
            _ => opCode.StackBehaviourPush switch
            {
                StackBehaviour.Pushi => types.Int32,
                StackBehaviour.Pushi8 => types.Int64,
                StackBehaviour.Pushr4 => types.Single,
                StackBehaviour.Pushr8 => types.Double,
                _ => types.Object,
            },
        };
    }

    private StackValue Returned(IMethod called)
    {
        return StackValue.Of(InContextOf(called, called.MethodSig.RetType));
    }

    private static StackValue Address(TypeSig type)
    {
        return StackValue.Of(new ByRefSig(type));
    }

    private StackValue Boxed(ITypeDefOrRef type)
    {
        TypeSig boxed = type.ToTypeSig();
        return StackValue.Of(boxed.IsValueType ? types.Object : boxed);
    }

    private StackValue ItemOf(StackValue holder)
    {
        TypeSig? item = holder.Types.FirstOrDefault()?.Next;
        return StackValue.Of(item ?? types.Object);
    }

    private static TypeSig FieldType(IField field)
    {
        return TypeArguments.FillIn(field.DeclaringType, null, field.FieldSig.Type);
    }

    private static TypeSig InContextOf(IMethod called, TypeSig type)
    {
        IList<TypeSig>? methodArguments = (called as MethodSpec)?.GenericInstMethodSig?.GenericArguments;
        return TypeArguments.FillIn(called.DeclaringType, methodArguments, type);
    }
}
