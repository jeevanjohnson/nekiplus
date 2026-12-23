namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class SavedLook
    {
        public string Name { get; set; } = string.Empty;

        public Look Look { get; set; } = new Look();
    }
}
