using System;
using System.Collections.Generic;
using FMOD;
using FMOD.Studio;

namespace FMOD
{
    public enum RESULT
    {
        OK,
        ERR_ALREADY_LOCKED,
        ERR_INVALID_HANDLE,
        ERR_INTERNAL
    }

    public struct ChannelGroup
    {
        internal IntPtr handle;

        public bool hasHandle()
        {
            return handle != IntPtr.Zero;
        }

        public RESULT getVolume(out float volume)
        {
            return FmodFixture.GetVolume(this, out volume);
        }
    }
}

namespace FMOD.Studio
{
    public struct Bus
    {
        public IntPtr handle;

        public bool isValid()
        {
            return FmodFixture.IsValid(this);
        }

        public RESULT lockChannelGroup()
        {
            return FmodFixture.Lock(this);
        }

        public RESULT unlockChannelGroup()
        {
            return FmodFixture.Unlock(this);
        }

        public RESULT getChannelGroup(out ChannelGroup group)
        {
            return FmodFixture.GetChannelGroup(this, out group);
        }
    }
}

internal sealed class FixtureBus
{
    internal bool Valid = true;
    internal bool Locked;
    internal RESULT LockFailure = RESULT.OK;
    internal RESULT GroupResult = RESULT.OK;
    internal RESULT VolumeResult = RESULT.OK;
    internal IntPtr GroupHandle;
    internal int LockCalls;
    internal int UnlockCalls;
    internal int GroupCalls;
}

internal static class FmodFixture
{
    private static readonly Dictionary<IntPtr, FixtureBus> Buses =
        new Dictionary<IntPtr, FixtureBus>();
    private static int _nextBus = 1;
    private static int _nextGroup = 100;

    internal static void Reset()
    {
        Buses.Clear();
        _nextBus = 1;
        _nextGroup = 100;
    }

    internal static Bus CreateBus(FixtureBus state)
    {
        IntPtr handle = new IntPtr(_nextBus++);
        Buses.Add(handle, state);
        return new Bus { handle = handle };
    }

    internal static IntPtr CreateGroup()
    {
        return new IntPtr(_nextGroup++);
    }

    internal static bool IsValid(Bus bus)
    {
        FixtureBus state;
        return Buses.TryGetValue(bus.handle, out state) && state.Valid;
    }

    internal static RESULT Lock(Bus bus)
    {
        FixtureBus state = State(bus);
        state.LockCalls++;
        if (!state.Valid)
        {
            return RESULT.ERR_INVALID_HANDLE;
        }
        if (state.LockFailure != RESULT.OK)
        {
            return state.LockFailure;
        }
        if (state.Locked)
        {
            return RESULT.ERR_ALREADY_LOCKED;
        }
        state.Locked = true;
        return RESULT.OK;
    }

    internal static RESULT Unlock(Bus bus)
    {
        FixtureBus state = State(bus);
        state.UnlockCalls++;
        if (!state.Valid)
        {
            return RESULT.ERR_INVALID_HANDLE;
        }
        state.Locked = false;
        return RESULT.OK;
    }

    internal static RESULT GetChannelGroup(Bus bus, out ChannelGroup group)
    {
        FixtureBus state = State(bus);
        state.GroupCalls++;
        group = new ChannelGroup { handle = state.GroupHandle };
        return state.Valid ? state.GroupResult : RESULT.ERR_INVALID_HANDLE;
    }

    internal static RESULT GetVolume(ChannelGroup group, out float volume)
    {
        volume = 1f;
        foreach (FixtureBus state in Buses.Values)
        {
            if (state.GroupHandle == group.handle)
            {
                return state.VolumeResult;
            }
        }
        return RESULT.ERR_INVALID_HANDLE;
    }

    private static FixtureBus State(Bus bus)
    {
        FixtureBus state;
        if (!Buses.TryGetValue(bus.handle, out state))
        {
            throw new InvalidOperationException("Unknown fixture bus.");
        }
        return state;
    }
}

namespace Keenan.TGFoA.BetterMovementAddon
{
    public static class SlideSfxRouteExecutableHarness
    {
        private static int _assertions;

        public static void Run()
        {
            ExistingUnlockedGroupAcquiresLock();
            PendingCreationKeepsLockAndLaterResolves();
            BorrowedLockIsNotReleased();
            ReleasedBorrowedOwnerIsReprotected();
            NonzeroInvalidGroupIsRejected();
            MissingAndReplacementBusReleaseOnlyOwnedLock();
            DisposeIsIdempotent();
            ErrorsNeverExposeStaleGroup();
            Console.WriteLine("Slide SFX route executable regression: " + _assertions + " assertions passed.");
        }

        private static void ExistingUnlockedGroupAcquiresLock()
        {
            FmodFixture.Reset();
            FixtureBus state = new FixtureBus { GroupHandle = FmodFixture.CreateGroup() };
            Bus bus = FmodFixture.CreateBus(state);
            SlideSfxRoute route = new SlideSfxRoute();
            ChannelGroup group;

            Assert(route.TryResolve(bus, out group), "unlocked available group resolves");
            Assert(group.hasHandle(), "resolved group has handle");
            Assert(state.Locked && state.LockCalls == 1, "route protects unlocked group before use");
            Assert(state.GroupCalls == 1, "route reads group after locking");
            route.Dispose();
            Assert(state.UnlockCalls == 1 && !state.Locked, "owner unlocks on dispose");
        }

        private static void PendingCreationKeepsLockAndLaterResolves()
        {
            FmodFixture.Reset();
            FixtureBus state = new FixtureBus { GroupHandle = IntPtr.Zero };
            Bus bus = FmodFixture.CreateBus(state);
            SlideSfxRoute route = new SlideSfxRoute();
            ChannelGroup group;

            Assert(!route.TryResolve(bus, out group), "pending group does not resolve");
            Assert(!group.hasHandle(), "pending group is not exposed");
            Assert(state.Locked && state.UnlockCalls == 0, "pending creation keeps acquired lock");
            Assert(state.GroupCalls == 1, "pending creation polls once without blocking");
            state.GroupHandle = FmodFixture.CreateGroup();
            Assert(route.TryResolve(bus, out group), "later group creation resolves");
            Assert(group.hasHandle() && state.LockCalls == 2, "later resolution retains protection");
            route.Dispose();
            Assert(state.UnlockCalls == 1, "pending owner unlocks only after dispose");
        }

        private static void BorrowedLockIsNotReleased()
        {
            FmodFixture.Reset();
            FixtureBus state = new FixtureBus
            {
                Locked = true,
                GroupHandle = FmodFixture.CreateGroup()
            };
            Bus bus = FmodFixture.CreateBus(state);
            SlideSfxRoute route = new SlideSfxRoute();
            ChannelGroup group;

            Assert(route.TryResolve(bus, out group), "borrowed locked group resolves");
            Assert(state.LockCalls == 1 && state.UnlockCalls == 0, "borrowed route does not claim external lock");
            route.Dispose();
            Assert(state.Locked && state.UnlockCalls == 0, "borrowed lock survives dispose");
        }

        private static void ReleasedBorrowedOwnerIsReprotected()
        {
            FmodFixture.Reset();
            FixtureBus state = new FixtureBus
            {
                Locked = true,
                GroupHandle = FmodFixture.CreateGroup()
            };
            Bus bus = FmodFixture.CreateBus(state);
            SlideSfxRoute route = new SlideSfxRoute();
            ChannelGroup group;

            Assert(route.TryResolve(bus, out group), "initial borrowed group resolves");
            IntPtr firstHandle = group.handle;
            state.Locked = false;
            state.GroupHandle = FmodFixture.CreateGroup();
            Assert(route.TryResolve(bus, out group), "released borrower is reprotected");
            Assert(group.handle != firstHandle && state.Locked, "fresh group is returned under owned lock");
            route.Dispose();
            Assert(state.UnlockCalls == 1 && !state.Locked, "newly owned lock releases once");
        }

        private static void NonzeroInvalidGroupIsRejected()
        {
            FmodFixture.Reset();
            FixtureBus state = new FixtureBus
            {
                GroupHandle = FmodFixture.CreateGroup(),
                VolumeResult = RESULT.ERR_INVALID_HANDLE
            };
            Bus bus = FmodFixture.CreateBus(state);
            SlideSfxRoute route = new SlideSfxRoute();
            ChannelGroup group;

            Assert(!route.TryResolve(bus, out group), "nonzero invalid group is rejected");
            Assert(!group.hasHandle(), "invalid group is never exposed");
            Assert(state.Locked, "invalid group retains lock while creation or replacement is pending");
            route.Dispose();
            Assert(state.UnlockCalls == 1, "rejected owned group still releases on dispose");
        }

        private static void MissingAndReplacementBusReleaseOnlyOwnedLock()
        {
            FmodFixture.Reset();
            FixtureBus first = new FixtureBus { GroupHandle = FmodFixture.CreateGroup() };
            FixtureBus second = new FixtureBus { GroupHandle = FmodFixture.CreateGroup() };
            FixtureBus third = new FixtureBus { GroupHandle = FmodFixture.CreateGroup() };
            Bus firstBus = FmodFixture.CreateBus(first);
            Bus secondBus = FmodFixture.CreateBus(second);
            Bus thirdBus = FmodFixture.CreateBus(third);
            SlideSfxRoute route = new SlideSfxRoute();
            ChannelGroup group;

            Assert(route.TryResolve(firstBus, out group), "first bus resolves");
            first.Valid = false;
            Assert(!route.TryResolve(firstBus, out group), "missing bus rejects route");
            Assert(first.UnlockCalls == 0, "invalid old bus is not unlocked");

            Assert(route.TryResolve(secondBus, out group), "replacement bus resolves after missing bus reset");
            Assert(route.TryResolve(thirdBus, out group), "second replacement bus resolves");
            Assert(first.UnlockCalls == 0 && second.UnlockCalls == 1 && third.Locked,
                "replacement releases only a valid owned old lock");
            route.Dispose();
            Assert(third.UnlockCalls == 1, "replacement-owned lock releases on dispose");
        }

        private static void DisposeIsIdempotent()
        {
            FmodFixture.Reset();
            FixtureBus state = new FixtureBus { GroupHandle = FmodFixture.CreateGroup() };
            Bus bus = FmodFixture.CreateBus(state);
            SlideSfxRoute route = new SlideSfxRoute();
            ChannelGroup group;

            Assert(route.TryResolve(bus, out group), "idempotent fixture resolves");
            route.Dispose();
            route.Dispose();
            Assert(state.UnlockCalls == 1, "dispose twice unlocks only once");
        }

        private static void ErrorsNeverExposeStaleGroup()
        {
            FmodFixture.Reset();
            FixtureBus lockError = new FixtureBus { GroupHandle = FmodFixture.CreateGroup() };
            Bus lockErrorBus = FmodFixture.CreateBus(lockError);
            SlideSfxRoute route = new SlideSfxRoute();
            ChannelGroup group;
            Assert(route.TryResolve(lockErrorBus, out group), "lock error setup resolves");
            lockError.LockFailure = RESULT.ERR_INTERNAL;
            Assert(!route.TryResolve(lockErrorBus, out group), "lock failure rejects route");
            Assert(!group.hasHandle() && lockError.UnlockCalls == 1, "lock failure clears prior owned route");

            FixtureBus getError = new FixtureBus
            {
                Locked = true,
                GroupHandle = FmodFixture.CreateGroup(),
                GroupResult = RESULT.ERR_INTERNAL
            };
            Bus getErrorBus = FmodFixture.CreateBus(getError);
            Assert(!route.TryResolve(getErrorBus, out group), "get failure rejects route");
            Assert(!group.hasHandle(), "get failure cannot expose stale group");
            route.Dispose();
            Assert(getError.UnlockCalls == 0, "borrowed get failure never unlocks external owner");
        }

        private static void Assert(bool condition, string description)
        {
            _assertions++;
            if (!condition)
            {
                throw new InvalidOperationException("Assertion failed: " + description + ".");
            }
        }
    }
}
