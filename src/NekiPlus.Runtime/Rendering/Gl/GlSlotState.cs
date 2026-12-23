using System;

namespace NekiPlus.Runtime.Rendering.Gl
{
    public sealed class GlSlotState : IDisposable
    {
        private readonly int slot;
        private readonly int enabled;
        private readonly int size;
        private readonly int stride;
        private readonly int type;
        private readonly int normalized;
        private readonly int buffer;
        private readonly IntPtr pointer;

        public GlSlotState(int slot)
        {
            this.slot = slot;
            enabled = Ask(GlConstants.SlotEnabled);
            size = Ask(GlConstants.SlotSize);
            stride = Ask(GlConstants.SlotStride);
            type = Ask(GlConstants.SlotType);
            normalized = Ask(GlConstants.SlotNormalized);
            buffer = Ask(GlConstants.SlotBuffer);
            GlCalls.SlotPointer(
                slot, GlConstants.SlotPointer, out pointer);
        }

        public void Dispose()
        {
            GlCalls.BindBuffer(GlConstants.ArrayBuffer, buffer);
            GlCalls.AttributePointer(
                slot, size, type, (byte)normalized, stride, pointer);
            if (enabled == 0)
            {
                GlCalls.DisableAttribute(slot);
            }
        }

        private int Ask(int name)
        {
            GlCalls.SlotNumber(slot, name, out int value);
            return value;
        }
    }
}
