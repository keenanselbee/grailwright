using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Domains;
using Awaken.TG.MVC.Elements;
using Awaken.TG.MVC.Serialization;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Locations.Shops;
using Awaken.TG.Main.Saving;
using SoulAndService;

// These doubles model admission, identity, framing, ownership, and failure
// boundaries. They do not execute Unity or the native game serializer.
namespace Unity.Collections { public enum Allocator { Temp } }
namespace UnityEngine { public static class Application { public static string version = "fixture"; } }
namespace Awaken.TG.MVC.Domains
{
    public struct Domain : IEquatable<Domain>
    {
        public readonly string Name;
        public readonly bool Modal;
        private Domain(string name, bool modal = false) { Name = name; Modal = modal; }
        public static readonly Domain SaveSlot = new Domain("Game.Save", true);
        public static readonly Domain Gameplay = new Domain("Game.Save.Gameplay");
        public static readonly Domain Scene = new Domain("Game.Save.Archive");
        public static readonly Domain Globals = new Domain("Game.Globals");
        public bool IsChildOf(Domain other, bool includeSelf = false)
        { return (includeSelf && Equals(other)) || (Name != null && Name.StartsWith(other.Name + ".", StringComparison.Ordinal)); }
        public bool Equals(Domain other) { return Name == other.Name; }
        public override bool Equals(object other) { return other is Domain && Equals((Domain)other); }
        public override int GetHashCode() { return Name == null ? 0 : Name.GetHashCode(); }
        public static bool operator ==(Domain left, Domain right) { return left.Equals(right); }
        public static bool operator !=(Domain left, Domain right) { return !left.Equals(right); }
    }
}
namespace Awaken.TG.MVC
{
    public class Model
    {
        public string ID;
        public Domain CurrentDomain;
        public bool MarkedNotSaved;
        public bool IsBeingSaved;
        public bool HasBeenDiscarded;
        public bool ThrowPrepare;
        public bool ThrowSerialize;
        public ushort SerializationType;
        public string Payload = "";
        public Model Owner;
        public virtual bool IsNotSaved { get { return MarkedNotSaved; } }
        public virtual ushort TypeForSerialization { get { return SerializationType; } }
        public void SetDomain(Domain domain) { CurrentDomain = domain; }
        public void PrepareForSaving()
        {
            if (ThrowPrepare) throw new InvalidOperationException("Injected preparation failure");
            Element element = this as Element;
            IsBeingSaved = !IsNotSaved && (element == null || element.GenericParentModel.IsBeingSaved);
            Item item = this as Item;
            if (item != null && item.Owner != null && item.Owner.IsNotSaved) IsBeingSaved = false;
        }
        public void SerializationEnded() { IsBeingSaved = false; }
        public virtual void Serialize(SaveWriter writer)
        {
            if (ThrowSerialize) throw new InvalidOperationException("Injected serialization failure");
            if (CurrentDomain != Domain.Gameplay) throw new Exception("Writer context domain mismatch");
            writer.Body(this);
        }
        public void DiscardFromDomainDrop()
        {
            if (HasBeenDiscarded) return;
            World.Drops.Add(ID);
            // Native character limits destroy a still-live owned location when
            // its owner is discarded. Reverse root ordering must avoid this.
            foreach (Location child in World.Models.OfType<Location>().Where(x => x.Owner == this && !x.HasBeenDiscarded).ToArray())
                child.Kill();
            foreach (Element child in World.Models.OfType<Element>().Where(x => x.GenericParentModel == this).ToArray())
                child.DiscardFromDomainDrop();
            HasBeenDiscarded = true;
            World.Remove(this);
            CurrentDomain = default(Domain);
        }
    }
    public static class World
    {
        public static readonly List<Model> Models = new List<Model>();
        public static readonly List<string> Drops = new List<string>();
        private static readonly Dictionary<string, Model> Index = new Dictionary<string, Model>();
        public static int Kills;
        public static IEnumerable<Model> AllInOrderReadonlyNotValidated() { return Models.ToArray(); }
        public static Model ByID(string id) { Model model; return Index.TryGetValue(id, out model) ? model : null; }
        public static T Add<T>(T model) where T : Model { Models.Add(model); Index[model.ID] = model; return model; }
        public static void Remove(Model model)
        {
            if (ReferenceEquals(ByID(model.ID), model)) Index.Remove(model.ID);
            Models.Remove(model);
        }
        public static void Reset()
        { Models.Clear(); Index.Clear(); Drops.Clear(); Kills = 0; LoadSystem.Reset(); SaveWriter.Fail = false; }
    }
}
namespace Awaken.TG.MVC.Elements
{
    public class Element : Model { public Model GenericParentModel; }
    public sealed class NativeTransient : Element
    { public override bool IsNotSaved { get { return true; } } }
}
namespace Awaken.TG.Main.Locations
{
    public class Location : Model
    {
        public string Template;
        public Location() { SerializationType = 1; }
        public void Kill() { World.Kills++; DiscardFromDomainDrop(); }
    }
}
namespace Awaken.TG.Main.Locations.Shops
{
    public class Shop : Element
    { public Location ParentModel { get { return (Location)GenericParentModel; } } }
}
namespace Awaken.TG.Main.Heroes.Items { public class Item : Model { } }
namespace Awaken.TG.MVC.Serialization
{
    public struct SaveWriterContext { public Domain domain; }
    public sealed class NativeMemoryStream : MemoryStream
    { public NativeMemoryStream(int capacity, Unity.Collections.Allocator allocator) : base(capacity) { } }
    public sealed class SaveWriter : IDisposable
    {
        private readonly BinaryWriter _writer;
        public static bool Fail;
        public SaveWriter(NativeMemoryStream stream, in SaveWriterContext context)
        { _writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true); }
        public void WriteAscii(string text) { _writer.Write(text ?? ""); }
        public void WriteType(ushort type) { _writer.Write(type); }
        public void WriteStart() { _writer.Write((byte)0xA1); }
        public void WriteEnd() { _writer.Write((byte)0xA2); }
        public void Body(Model model)
        {
            if (Fail) throw new IOException("Injected writer failure");
            Element element = model as Element;
            Location location = model as Location;
            _writer.Write(element == null ? "" : element.GenericParentModel.ID);
            _writer.Write(model.Owner == null ? "" : model.Owner.ID);
            _writer.Write(location == null ? "" : location.Template ?? "");
            _writer.Write(model.Payload);
        }
        public void Dispose() { _writer.Flush(); }
    }
}
namespace Awaken.TG.Main.Saving
{
    public sealed class LoadSave
    {
        public static readonly LoadSave Get = new LoadSave();
        public readonly LoadSystem LoadSystem = new LoadSystem();
    }
    public sealed class LoadSystem
    {
        public static int FailAfter = -1;
        public static string OmitId;
        public static bool SawRestoreIdentity;
        public static bool SawOriginalUnsavedFlag;
        public static void Reset()
        { FailAfter = -1; OmitId = null; SawRestoreIdentity = false; SawOriginalUnsavedFlag = false; }
        public void Deserialize(Domain domain, Stream stream, out List<Model> models)
        {
            models = new List<Model>();
            Dictionary<string, Model> definitions = new Dictionary<string, Model>();
            Dictionary<Model, string> parents = new Dictionary<Model, string>();
            Dictionary<Model, string> owners = new Dictionary<Model, string>();
            using (BinaryReader reader = new BinaryReader(stream, System.Text.Encoding.UTF8, true))
            {
                if (reader.ReadString() != UnityEngine.Application.version) throw new Exception("Missing version framing");
                ushort type;
                while ((type = reader.ReadUInt16()) != 0)
                {
                    string id = reader.ReadString();
                    Model model;
                    switch (type)
                    {
                        case 1: model = new Location(); break;
                        case 2: model = new Element(); break;
                        case 3: model = new Item(); break;
                        case 4: model = new Shop(); break;
                        default: throw new Exception("Unexpected serialized type: " + type);
                    }
                    model.ID = id; model.SerializationType = type; model.CurrentDomain = domain;
                    models.Add(model); definitions.Add(id, model);
                }
                if (reader.ReadUInt16() != 0) throw new Exception("World services leaked into stash");
                foreach (Model model in models)
                {
                    if (reader.ReadByte() != 0xA1) throw new Exception("Missing content start");
                    parents.Add(model, reader.ReadString()); owners.Add(model, reader.ReadString());
                    string template = reader.ReadString(); model.Payload = reader.ReadString();
                    if (model is Location) ((Location)model).Template = template;
                    if (reader.ReadByte() != 0xA2) throw new Exception("Missing content end");
                }
                if (stream.Position != stream.Length) throw new Exception("Unexpected trailing content");
            }
            foreach (Model model in models)
            {
                Model target;
                if (model is Element && parents[model] != "")
                    ((Element)model).GenericParentModel = definitions.TryGetValue(parents[model], out target) ? target : World.ByID(parents[model]);
                if (owners[model] != "")
                    model.Owner = definitions.TryGetValue(owners[model], out target) ? target : World.ByID(owners[model]);
            }
            int registered = 0;
            foreach (Model model in models)
            {
                if (model.ID == OmitId) continue;
                if (registered++ == FailAfter) throw new InvalidOperationException("Injected partial restore failure");
                if (!EncounterHostStash.IsRestoring || !EncounterHostStash.ContainsRestoringId(model.ID))
                    throw new Exception("Active restoration provenance is missing");
                SawRestoreIdentity = true;
                World.Add(model);
                // Mirrors the main integration's Model.Restore prefix after native
                // validity filtering; marking before filtering would reject roots.
                if (EncounterHostStash.Restoring.WasMarkedNotSaved(model.ID))
                { model.MarkedNotSaved = true; SawOriginalUnsavedFlag = true; }
            }
        }
    }
}
namespace EncounterHostStashHarness
{
    internal static class Program
    {
        private static int _checks;
        private sealed class Fixture
        {
            internal Location Root, Twin, Child, Foreign;
            internal Item Weapon, ShopItem, ForeignItem;
            internal Element Status;
            internal NativeTransient Runtime;
            internal Location[] Locations { get { return new[] { Root, Twin, Child }; } }
            internal Fixture()
            {
                World.Reset();
                Root = Add(new Location { ID = "root", Template = "wolf", MarkedNotSaved = true }, Domain.Gameplay);
                Add(new Element { ID = "npc", GenericParentModel = Root, SerializationType = 2 }, Domain.Gameplay);
                Status = Add(new Element { ID = "status", GenericParentModel = Root, SerializationType = 2, Payload = "health=.37;duration=19.5" }, Domain.Gameplay);
                Runtime = Add(new NativeTransient { ID = "runtime", GenericParentModel = Root, SerializationType = 0 }, Domain.Gameplay);
                Add(new Element { ID = "tweak", GenericParentModel = Root, SerializationType = 2, MarkedNotSaved = true }, Domain.Gameplay);
                Weapon = Add(new Item { ID = "weapon", Owner = Root, SerializationType = 3, Payload = "unique-gear", MarkedNotSaved = true }, Domain.Gameplay);
                Add(new Element { ID = "weapon-stats", GenericParentModel = Weapon, SerializationType = 2 }, Domain.Gameplay);
                Shop shop = Add(new Shop { ID = "shop", GenericParentModel = Root, SerializationType = 4 }, Domain.Gameplay);
                ShopItem = Add(new Item { ID = "stock", Owner = shop, SerializationType = 3 }, Domain.Scene);
                Twin = Add(new Location { ID = "twin", Template = "wolf" }, Domain.Gameplay);
                Child = Add(new Location { ID = "child", Template = "spider", Owner = Root, MarkedNotSaved = true }, Domain.Scene);
                Add(new Element { ID = "child-npc", GenericParentModel = Child, SerializationType = 2 }, Domain.Scene);
                Foreign = Add(new Location { ID = "foreign", Template = "wolf" }, Domain.Scene);
                ForeignItem = Add(new Item { ID = "foreign-item", Owner = Foreign, SerializationType = 3 }, Domain.Scene);
            }
        }
        private static T Add<T>(T model, Domain domain) where T : Model
        { model.CurrentDomain = domain; return World.Add(model); }
        private static void Check(bool condition, string message)
        { _checks++; if (!condition) throw new Exception(message); }
        private static void Throws(Action action, string message)
        {
            bool threw = false;
            try { action(); } catch { threw = true; }
            Check(threw, message);
        }
        private static void OriginalState(Fixture f)
        {
            Check(f.Root.MarkedNotSaved && f.Child.MarkedNotSaved && f.Weapon.MarkedNotSaved, "Temporary root admission flags leaked");
            Check(f.Child.CurrentDomain == Domain.Scene && f.ShopItem.CurrentDomain == Domain.Scene && f.Root.CurrentDomain == Domain.Gameplay, "Temporary domains leaked");
            Check(World.Models.All(m => !m.IsBeingSaved), "Save preparation state leaked");
        }
        private static void ClosureAndRoundTrip()
        {
            Fixture f = new Fixture();
            EncounterHostStash stash = EncounterHostStash.Capture(f.Locations);
            OriginalState(f);
            Check(stash.OriginalLocations.Count == 3 && stash.OriginalRoots.Count == 5, "Owned location/item closure incomplete");
            Check(stash.ContainsCapturedId("weapon-stats") && stash.ContainsCapturedId("stock"), "Nested inventory closure incomplete");
            Check(!stash.ContainsCapturedId("foreign") && !stash.ContainsCapturedId("foreign-item"), "Unrelated owner included");
            Check(!stash.AdmittedIds.Contains("runtime") && !stash.AdmittedIds.Contains("tweak"), "Native unsaved elements admitted");
            stash.RemoveOriginals();
            Check(World.Kills == 0, "Suspension killed a living descendant");
            Check(World.Drops.IndexOf("child") < World.Drops.IndexOf("root"), "Owner discarded before dependent");
            Check(stash.GetOriginalDomain("child") == Domain.Scene && f.Child.CurrentDomain != Domain.Scene, "Original domains were not retained independently of discarded models");
            Check(ReferenceEquals(World.ByID("foreign"), f.Foreign), "Unrelated original changed during suspension");
            List<Model> restored = stash.Restore();
            Check(LoadSystem.SawRestoreIdentity && LoadSystem.SawOriginalUnsavedFlag, "Restore hook provenance unavailable");
            Check(!EncounterHostStash.IsRestoring, "Restoration latch leaked");
            Location root = (Location)World.ByID("root");
            Check(!ReferenceEquals(root, f.Root) && root.ID == f.Root.ID, "Native identity was not retained");
            Check(((Location)World.ByID("twin")).Template == root.Template && World.ByID("twin") != root, "Same-template servants were conflated");
            Check(ReferenceEquals(World.ByID("weapon").Owner, root), "Inventory owner reference was not rebound");
            Check(World.ByID("status").Payload == f.Status.Payload && World.ByID("weapon").Payload == "unique-gear", "Saved status/equipment payload changed");
            Check(restored.Count == stash.AdmittedIds.Count, "Framing lost serialized models");
            int count = World.Models.Count;
            Throws(() => stash.Restore(), "Repeated restore duplicated host");
            Check(World.Models.Count == count, "Rejected restore changed world");
            stash.RemoveRestored(); stash.RemoveRestored();
            Check(World.ByID("root") == null && ReferenceEquals(World.ByID("foreign"), f.Foreign), "Rollback removed unrelated models");
            stash.Restore();
            Check(World.ByID("root") != null, "Retained immutable snapshot could not be retried");
        }
        private static void CaptureFailures()
        {
            foreach (int failure in new[] { 0, 1, 2 })
            {
                Fixture f = new Fixture();
                if (failure == 0) f.Status.ThrowPrepare = true;
                if (failure == 1) f.Status.ThrowSerialize = true;
                if (failure == 2) SaveWriter.Fail = true;
                Throws(() => EncounterHostStash.Capture(f.Locations), "Capture failure was swallowed");
                OriginalState(f);
                Check(World.Drops.Count == 0 && !f.Root.HasBeenDiscarded && World.Kills == 0, "Failed capture removed originals");
            }
            Fixture invalid = new Fixture(); invalid.Root.SerializationType = 0;
            Throws(() => EncounterHostStash.Capture(invalid.Locations), "Admitted type zero was serialized");
            OriginalState(invalid);
            Fixture busy = new Fixture(); busy.Status.IsBeingSaved = true;
            Throws(() => EncounterHostStash.Capture(busy.Locations), "An ongoing save was modified");
            Check(busy.Status.IsBeingSaved && busy.Root.MarkedNotSaved && busy.Child.CurrentDomain == Domain.Scene, "Ongoing save flags changed");
            Fixture outside = new Fixture(); outside.Child.SetDomain(Domain.Globals);
            Throws(() => EncounterHostStash.Capture(outside.Locations), "Foreign domain was admitted");
        }
        private static void RestoreFailures()
        {
            Fixture collision = new Fixture();
            EncounterHostStash stash = EncounterHostStash.Capture(collision.Locations);
            stash.RemoveOriginals();
            Location foreign = Add(new Location { ID = "root", Template = "foreign-replacement" }, Domain.Gameplay);
            Throws(() => stash.Restore(), "Existing identity was overwritten");
            Check(ReferenceEquals(World.ByID("root"), foreign), "Collision guard replaced the existing model");
            foreach (bool omit in new[] { false, true })
            {
                Fixture f = new Fixture(); stash = EncounterHostStash.Capture(f.Locations); stash.RemoveOriginals();
                if (omit) LoadSystem.OmitId = "status"; else LoadSystem.FailAfter = 4;
                Throws(() => stash.Restore(), "Partial native restore was accepted");
                Check(!EncounterHostStash.IsRestoring && stash.AdmittedIds.All(id => World.ByID(id) == null), "Partial restoration leaked registered models");
                Check(ReferenceEquals(World.ByID("foreign"), f.Foreign), "Partial rollback changed unrelated model");
                LoadSystem.Reset(); stash.Restore();
                Check(World.ByID("status") != null, "Failed native restore consumed immutable snapshot");
            }
            Fixture exact = new Fixture(); stash = EncounterHostStash.Capture(exact.Locations); stash.RemoveOriginals(); stash.Restore();
            Model expected = World.ByID("root");
            Location replacement = Add(new Location { ID = "root", Template = "other-world" }, Domain.Gameplay);
            Throws(() => stash.RemoveRestored(), "Rollback ignored replacement identity");
            Check(ReferenceEquals(World.ByID("root"), replacement) && !replacement.HasBeenDiscarded, "Rollback deleted a same-ID unrelated instance");
            Check(!ReferenceEquals(expected, replacement), "Exact-instance test did not replace identity");
        }
        public static void Main()
        {
            ClosureAndRoundTrip(); CaptureFailures(); RestoreFailures();
            Console.WriteLine("Encounter host stash: " + _checks + " assertions passed.");
            Console.WriteLine("Actual production stash with native-shaped doubles; Unity, game binary encoding, scene loading, and gameplay remain untested.");
        }
    }
}
