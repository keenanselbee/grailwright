using System;

namespace Awaken.TG.MVC
{
    // This deliberately has the native-shaped private admission setter. The
    // production Harmony postfix must obtain and call this setter, rather than
    // relying on a harness-only callback.
    public class Model
    {
        public string ID { get; set; }
        public bool MarkedNotSaved { get; set; }
        public bool HasBeenDiscarded { get; set; }
        public bool NativeSaveAllowed { get; set; }
        public bool IsNotSaved { get { return MarkedNotSaved; } }
        public bool IsBeingSaved { get; private set; }
        public Domains.Domain CurrentDomain { get; set; } = Domains.Domain.Gameplay;

        public Model()
        {
            NativeSaveAllowed = true;
        }

        public void PrepareForSaving()
        {
            IsBeingSaved = false;
            Elements.Element element = this as Elements.Element;
            if (!IsNotSaved && (element == null || element.GenericParentModel.AllowElementSave(element)))
                IsBeingSaved = OnSave();
        }

        public bool AllowElementSave(Elements.Element element)
        {
            return IsBeingSaved;
        }

        protected virtual bool OnSave()
        {
            return NativeSaveAllowed;
        }

        public void SerializationEnded()
        {
            IsBeingSaved = false;
        }
    }
}

namespace Awaken.TG.MVC.Elements
{
    using Awaken.TG.MVC;

    public class Element : Model
    {
        public Model GenericParentModel { get; set; }

    }
}

namespace Awaken.TG.Main.Locations
{
    using Awaken.TG.MVC;

    public class Location : Model
    {
    }
}

namespace Awaken.TG.Main.Heroes.Items
{
    using Awaken.TG.MVC;

    public class Item : Model
    {
        public object Owner { get; set; }
    }
}

namespace Awaken.TG.Main.Fights.NPCs
{
    using Awaken.TG.MVC.Elements;

    public sealed class NpcDummy : Element
    {
    }

    public sealed class NpcElement : Element
    {
        public bool IsAlive { get; set; } = true;
    }
}

namespace Awaken.TG.MVC.Domains
{
    public sealed class Domain
    {
        public static readonly Domain Gameplay = new Domain();
    }
}

namespace Awaken.Utility.Collections
{
    using System.Collections.Generic;

    public struct StructList<T>
    {
        private readonly List<T> _items;
        public StructList(IEnumerable<T> items) { _items = new List<T>(items); }
        public int Count { get { return _items.Count; } }
        public T this[int index] { get { return _items[index]; } }
    }
}

namespace Awaken.TG.Main.Heroes
{
    public sealed class Hero : Awaken.TG.MVC.Model
    {
        public static Hero Current;
    }
}

namespace Awaken.TG.Main.AI.SummonsAndAllies
{
    using Awaken.TG.Main.Fights.NPCs;
    using Awaken.TG.Main.Heroes;
    using Awaken.TG.Main.Locations;
    using Awaken.TG.MVC.Elements;

    public class NpcHeroSummon : Element
    {
        public Hero Ally { get; set; }
        public bool RaisedProvenance { get; set; }
        public NpcElement ParentModel { get { return GenericParentModel as NpcElement; } }
        public Location Location { get { return ParentModel == null ? null : ParentModel.GenericParentModel as Location; } }
    }

    public sealed class NpcHeroPetAlly : NpcHeroSummon { }
}

namespace SoulAndService
{
    internal sealed class TestConfig<T>
    {
        internal T Value;
    }

    internal sealed class SoulAndServicePlugin
    {
        internal static SoulAndServicePlugin Instance;
        internal bool ConfiguredEnabled = true;
        internal bool BorrowedHero;
        internal bool KeepVanillaSummonsEffective;
        internal TestConfig<bool> PersistentServants = new TestConfig<bool>();
        internal bool IsEnabled { get { return ConfiguredEnabled && !BorrowedHero; } }
    }

    internal static class SoulSalvageRuntime
    {
        internal static bool HasRaisedProvenance(Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon summon)
        {
            return summon != null && summon.RaisedProvenance;
        }
    }
}

namespace Awaken.TG.MVC.Serialization
{
    public interface IARStream { }
}

namespace Awaken.TG.Main.Saving
{
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    using Awaken.TG.Main.Heroes.Items;
    using Awaken.TG.MVC;
    using Awaken.TG.MVC.Domains;
    using Awaken.TG.MVC.Elements;
    using Awaken.TG.MVC.Serialization;
    using Awaken.Utility.Collections;

    public sealed class FixtureSaveStream : IARStream
    {
        public readonly HashSet<string> Definitions = new HashSet<string>();
        public readonly HashSet<string> References = new HashSet<string>();
        public Action BeforePrepare;
        public Action AfterPrepare;
        public bool ThrowAfterDefinitions;
        public bool PropagateFailure;
    }

    public sealed class SaveSystem
    {
        // An independently authored preparation/write/cleanup model, patched by real Harmony.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public bool Serialize(StructList<Model> allModels, Domain domain, IARStream stream)
        {
            FixtureSaveStream trace = (FixtureSaveStream)stream;
            try
            {
                if (trace.BeforePrepare != null) trace.BeforePrepare();
                for (int index = 0; index < allModels.Count; index++)
                {
                    Model model = allModels[index];
                    if (model.CurrentDomain == domain && !model.HasBeenDiscarded)
                        model.PrepareForSaving();
                }
                if (trace.AfterPrepare != null) trace.AfterPrepare();
                // Record the admitted definitions before SerializationEnded resets the flags.
                for (int index = 0; index < allModels.Count; index++)
                {
                    Model model = allModels[index];
                    if (model.CurrentDomain != domain || !model.IsBeingSaved || model.HasBeenDiscarded)
                        continue;
                    trace.Definitions.Add(model.ID);
                    Element element = model as Element;
                    if (element != null)
                        trace.References.Add(model.ID + "->" + element.GenericParentModel.ID);
                    Item item = model as Item;
                    Model owner = item == null ? null : item.Owner as Model;
                    if (owner != null)
                        trace.References.Add(model.ID + "->" + owner.ID);
                }
                if (trace.ThrowAfterDefinitions)
                    throw new InvalidOperationException("fixture serialization failed");
                return trace.Definitions.Count != 0;
            }
            catch
            {
                if (trace.PropagateFailure) throw;
                return false;
            }
            finally
            {
                for (int index = 0; index < allModels.Count; index++)
                    if (allModels[index].CurrentDomain == domain)
                        allModels[index].SerializationEnded();
            }
        }
    }
}
