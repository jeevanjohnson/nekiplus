using System.Reflection;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Moves neki's places, which are values and not objects, so a
    // changed one has to be written back.
    public static class Sideways
    {
        public static float Of(FieldInfo field, object target)
        {
            object place = field.GetValue(target)!;
            return (float)field.FieldType.GetField("X")!.GetValue(place)!;
        }

        public static void AddTo(FieldInfo field, object target, float right)
        {
            object place = field.GetValue(target)!;
            FieldInfo x = field.FieldType.GetField("X")!;
            x.SetValue(place, (float)x.GetValue(place)! + right);
            field.SetValue(target, place);
        }
    }
}
