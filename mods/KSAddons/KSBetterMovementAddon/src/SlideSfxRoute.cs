using System;
using FMOD;
using FMOD.Studio;

namespace Keenan.TGFoA.BetterMovementAddon
{
    internal sealed class SlideSfxRoute : IDisposable
    {
        private Bus _bus;
        private bool _ownsLock;

        internal bool TryResolve(Bus bus, out ChannelGroup group)
        {
            group = default(ChannelGroup);
            if (!bus.isValid())
            {
                Dispose();
                return false;
            }
            if (_bus.handle != bus.handle)
            {
                Dispose();
                _bus = bus;
            }

            // This is a single bus-wide flag, not a reference-counted lease.
            // Recheck even a borrowed lock so we acquire protection if its owner
            // has released it. Never claim ownership of ERR_ALREADY_LOCKED.
            RESULT lockResult = bus.lockChannelGroup();
            if (lockResult == RESULT.OK)
            {
                _ownsLock = true;
            }
            else if (lockResult != RESULT.ERR_ALREADY_LOCKED)
            {
                Dispose();
                return false;
            }

            ChannelGroup current;
            float volume;
            if (bus.getChannelGroup(out current) != RESULT.OK
                || !current.hasHandle()
                || current.getVolume(out volume) != RESULT.OK)
            {
                // Creation is asynchronous. Keep an acquired lock while the
                // caller waits for another frame instead of cancelling it.
                return false;
            }

            group = current;
            return true;
        }

        public void Dispose()
        {
            if (_ownsLock && _bus.isValid())
            {
                _bus.unlockChannelGroup();
            }
            _ownsLock = false;
            _bus = default(Bus);
        }
    }
}
