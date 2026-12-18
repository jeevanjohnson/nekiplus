using dnlib.DotNet;

namespace NekiAvatarPatch.Cli;

public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "patch")
        {
            return Patch(args[1], args[2]);
        }
        if (args.Length == 2 && args[0] == "locate")
        {
            return Locate(args[1]);
        }
        Console.Error.WriteLine("usage: NekiAvatarPatch patch <neki.exe> <output.exe>");
        Console.Error.WriteLine("       NekiAvatarPatch locate <neki.exe>");
        return 2;
    }

    private static int Patch(string inputPath, string outputPath)
    {
        NekiPatcher.Patch(inputPath, outputPath);
        Console.WriteLine("Patched: " + outputPath);
        return 0;
    }

    private static int Locate(string exePath)
    {
        ModuleDefMD module = ModuleDefMD.Load(File.ReadAllBytes(exePath));
        MethodDef gate = AvatarGatePatch.FindGate(module);
        MethodDef download = AvatarGatePatch.FindDownload(gate);

        Console.WriteLine($"gate=0x{gate.MDToken.Raw:X8}");
        Console.WriteLine($"download=0x{download.MDToken.Raw:X8}");

        MethodDef? owner = ModuleSearch.MethodsWithBodies(module)
            .FirstOrDefault(method => method.Name == RowAvatarOwnerPatch.OwnerMethodName);
        uint ownerToken = owner?.MDToken.Raw ?? 0;
        Console.WriteLine($"owner=0x{ownerToken:X8}");
        if (owner != null)
        {
            PrintOwnerFields(owner);
        }
        return 0;
    }

    private static void PrintOwnerFields(MethodDef owner)
    {
        List<FieldDef> fields = owner.Body.Instructions
            .Select(instruction => instruction.Operand)
            .OfType<FieldDef>()
            .Distinct()
            .ToList();
        string[] labels = { "userField", "idField", "localUserField", "scoreNameField" };
        for (int index = 0; index < labels.Length && index < fields.Count; index++)
        {
            Console.WriteLine($"{labels[index]}=0x{fields[index].MDToken.Raw:X8}");
        }

        FieldDef? userName = owner.Body.Instructions
            .Select(instruction => instruction.Operand)
            .OfType<MethodDef>()
            .SelectMany(called => called.Body.Instructions)
            .Select(instruction => instruction.Operand)
            .OfType<FieldDef>()
            .FirstOrDefault();
        Console.WriteLine($"userNameField=0x{userName?.MDToken.Raw ?? 0:X8}");
    }
}
