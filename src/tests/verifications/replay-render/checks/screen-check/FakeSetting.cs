namespace ScreenCheck
{
    // Has the shape of neki's own setting objects.
    public sealed class FakeSetting
    {
        private string value;

        public FakeSetting(string value)
        {
            this.value = value;
        }

        public void SetValue(string wanted)
        {
            value = wanted;
        }

        public void Turn(bool isOn)
        {
            value = isOn ? "1" : "0";
        }

        public override string ToString()
        {
            return value;
        }
    }
}
