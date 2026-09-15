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
}
