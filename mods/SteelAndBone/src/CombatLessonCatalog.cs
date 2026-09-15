using System;
using System.Collections.Generic;

namespace SteelAndBone
{
    internal sealed class CombatLesson
    {
        internal string Id;
        internal string Targets;
        internal string[] TargetIdentities;
        internal string Kind;
        internal string Text;
        internal string Icon;
        internal int Direction;
        internal int Priority;
        internal const int Revision = 1;
    }

    internal static class CombatLessonCatalog
    {
        // IDs describe a durable rule, never an enemy instance, multiplier, preset or release.
        // Direction is checked against the actual resolved component before offering a lesson.
        internal static readonly CombatLesson[] Lessons = Build();

        private static CombatLesson[] Build()
        {
            List<CombatLesson> result = new List<CombatLesson>();
            string[] rows = {
                "flesh-slash|Flesh,Exposed Flesh|Slash|1|Slashing is especially effective against exposed flesh.",
                "light-slash|Light Armor|Slash|1|Slashing has an advantage against lightly armored humans.",
                "flesh-pierce|Flesh,Exposed Flesh,Light Armor|Pierce|1|Piercing has a small advantage against living flesh. Armor can still reduce the damage.",
                "medium-pierce|Medium Armor|Pierce|1|Piercing has an advantage against medium armor. It does not bypass armor.",
                "armor-slash|Medium Armor,Heavy Armor|Slash|-1|Medium and heavy armor resist slashing damage.",
                "heavy-blunt|Heavy Armor|Blunt|1|Blunt damage has a modest advantage against heavy armor.",
                "bone-slash|Bone,Skeleton,Drowned Skeleton|Slash|-1|Bones resist slashing, but blades remain a usable option.",
                "bone-pierce|Bone,Skeleton,Drowned Skeleton|Pierce|-1|Bones resist piercing damage.",
                "bone-blunt|Bone,Skeleton,Drowned Skeleton|Blunt|1|Blunt impacts are especially effective against bones.",
                "stone-slash|Stone,Construct/Stone|Slash|-1|Stone bodies resist slashing damage.",
                "stone-pierce|Stone,Construct/Stone|Pierce|-1|Stone bodies resist piercing damage.",
                "stone-blunt|Stone,Construct/Stone|Blunt|1|Blunt impacts are effective against stone bodies.",
                "flora-slash|Flora,Flora/Wood|Slash|1|Slashing cuts effectively through plant bodies.",
                "flora-axe|Flora,Wood,Flora/Wood|Axe|1|Axes have an extra cutting advantage against plant and wooden bodies.",
                "flora-pierce|Flora,Flora/Wood|Pierce|-1|Plant bodies resist piercing damage.",
                "dead-slash|Undead,Drowned|Slash|1|Slashing remains effective against fleshy undead.",
                "dead-blunt|Undead,Drowned|Blunt|1|Blunt damage has a small advantage against fleshy undead.",
                "dead-pierce|Undead,Drowned|Pierce|-1|Fleshy undead resist piercing damage.",
                "infected-slash|Infected|Slash|1|Infected flesh is vulnerable to slashing damage.",
                "infected-pierce|Infected|Pierce|1|Piercing retains a small advantage against infected flesh.",
                "sea-slash|Sea|Slash|1|Slashing is effective against sea-creature flesh.",
                "sea-pierce|Sea|Pierce|1|Piercing retains a small advantage against sea-creature flesh.",
                "spirit-physical|Spirit|Physical|-1|Spirits resist physical damage.",
                "arrow-heavy|Heavy Armor|Arrow|-1|Heavy armor resists the physical part of an arrow hit.",
                "arrow-bone|Skeleton,Bone,Drowned Skeleton|Arrow|-1|Skeletons resist the physical part of arrows.",
                "arrow-stone|Construct/Stone,Construct,Stone|Arrow|-1|Stone and constructed bodies resist physical arrow damage.",
                "arrow-flora|Flora/Wood,Flora,Wood|Arrow|-1|Plant and wooden bodies resist physical arrow damage.",
                "arrow-spirit|Spirit|Arrow|-1|Spirits resist the physical part of arrows.",
                "arrow-swarm|Swarm|Arrow|-1|Swarms resist physical arrow damage.",
                "arrow-dead|Undead,Drowned,Flesh Undead|Arrow|-1|Fleshy undead resist physical arrow damage.",
                "flora-fire|Flora,Flora/Wood|Fire|1|Fire is effective against plant bodies.",
                "dead-fire|Undead|Fire|1|This fleshy undead is vulnerable to fire. Other undead can have different reactions.",
                "infected-fire|Infected|Fire|1|Fire is effective against infected flesh.",
                "drowned-electric|Drowned,Drowned Skeleton|Electric|1|Electric damage is effective against this drowned foe.",
                "sea-electric|Sea|Electric|1|Electric damage is effective against sea creatures.",
                "sea-cold|Sea|Cold|-1|Sea creatures resist cold damage.",
                "bone-cold|Bone,Skeleton|Cold|-1|These skeletal remains resist cold damage.",
                "construct-cold|Construct|Cold|-1|This constructed body resists cold damage.",
                "spirit-wyrd|Spirit|Wyrd|1|Wyrd damage is effective against this spirit.",
                "fire-wet|Fire-Aligned|Wet|1|Wet damage is effective against this fire-aligned foe.",
                "flesh-blood|Flesh,Sea|Blood|1|Blood magic is effective against living flesh.",
                "bone-blood|Skeleton,Bone|Blood|-1|Skeletal remains resist blood magic.",
                "construct-blood|Construct|Blood|-1|Constructed bodies resist blood magic.",
                "dead-blood|Undead,Drowned|Blood|-1|Dead flesh resists blood magic.",
                "spirit-blood|Spirit|Blood|-1|Spirits resist blood magic.",
                "wyrd-blood|Wyrd|Blood|-1|This Wyrd body resists blood magic.",
                "infected-blood|Infected|Blood|-1|Infected flesh resists blood magic.",
                "flora-blood|Flora/Fungus|Blood|-1|Plant and fungal bodies resist blood magic.",
                "flesh-necrotic|Flesh,Sea|Necrotic|1|Necrotic damage is effective against living flesh.",
                "bone-necrotic|Skeleton,Bone|Necrotic|-1|Skeletal remains resist necrotic damage.",
                "construct-necrotic|Construct|Necrotic|-1|Constructed bodies resist necrotic damage.",
                "dead-necrotic|Undead,Drowned|Necrotic|-1|Dead flesh resists necrotic damage.",
                "spirit-necrotic|Spirit|Necrotic|1|Necrotic damage is effective against spirits.",
                "wyrd-necrotic|Wyrd|Necrotic|-1|This Wyrd body resists necrotic damage.",
                "infected-necrotic|Infected|Necrotic|-1|Infected flesh resists necrotic damage.",
                "flora-necrotic|Flora/Fungus|Necrotic|1|Necrotic damage is effective against plant and fungal bodies.",
                "flesh-bleed|Flesh|Bleed|1|Living flesh takes increased bleed damage.",
                "flesh-poison|Flesh|Poison|1|Living flesh takes increased poison damage.",
                "dead-bleed|Undead,Drowned|Bleed|-1|Dead flesh resists bleed damage.",
                "dead-poison|Undead|Poison|-1|Dead flesh resists poison damage.",
                "bone-bleed|Bone,Skeleton|Bleed|-1|Skeletal remains resist bleed damage.",
                "construct-bleed|Construct|Bleed|-1|Constructed bodies resist bleed damage.",
                "construct-poison|Construct|Poison|-1|Constructed bodies resist poison damage.",
                "spirit-bleed|Spirit|Bleed|-1|Spirits resist bleed damage.",
                "spirit-poison|Spirit|Poison|-1|Spirits resist poison damage.",
                "flora-bleed|Flora|Bleed|-1|Plant bodies resist bleed damage.",
                "flora-poison|Flora|Poison|-1|Plant bodies resist poison damage.",
                "infected-poison|Infected|Poison|-1|Infected flesh resists poison damage.",
                "ogre-pierce|Ogre|Pierce|1|Piercing is effective against ogres.",
                "ogre-blunt|Ogre|Blunt|-1|Ogres resist blunt damage.",
                "ogre-bleed|Ogre|Bleed|1|Bleed damage is effective against ogres.",
                "ogre-poison|Ogre|Poison|1|Poison damage is effective against ogres.",
                "beholder-pierce|Ancient Beholder|Pierce|1|Piercing is effective against Ancient Beholders.",
                "beholder-blunt|Ancient Beholder|Blunt|-1|Ancient Beholders resist blunt damage.",
                "beholder-bleed|Ancient Beholder|Bleed|1|Bleed damage is effective against Ancient Beholders.",
                "beholder-poison|Ancient Beholder|Poison|1|Poison damage is effective against Ancient Beholders.",
                "singworm-slash|Singworm|Slash|1|Slashing is effective against Singworms.",
                "singworm-blunt|Singworm|Blunt|-1|Singworms resist blunt damage.",
                "tentacle-slash|Lir Tentacle|Slash|1|Slashing is effective against Lir's tentacles.",
                "tentacle-blunt|Lir Tentacle|Blunt|-1|Lir's tentacles resist blunt damage.",
                "abomination-slash|Blood Abomination|Slash|1|Slashing is effective against Blood Abominations.",
                "abomination-blunt|Blood Abomination|Blunt|-1|Blood Abominations resist blunt damage.",
                "abomination-cold|Blood Abomination|Cold|1|Cold damage is effective against Blood Abominations.",
                "abomination-wyrd|Blood Abomination|Wyrd|-1|Blood Abominations resist Wyrd damage.",
                "slime-blunt|Wyrd Slime|Blunt|-1|Wyrd Slimes resist blunt damage.",
                "tidewraith-blunt|Tidewraith|Blunt|-1|Tidewraiths resist blunt damage.",
                "wyrdspawn-slash|Wyrdspawn|Slash|1|Slashing is effective against this Wyrdspawn.",
                "straw-fire|Straw Construct|Fire|1|Fire is effective against straw constructs.",
                "straw-slash|Straw Construct|Slash|1|Slashing is effective against straw constructs.",
                "corpse-fire|Corpse Eater|Fire|1|Fire is effective against this Corpse Eater.",
                "corpse-wyrd|Corpse Eater|Wyrd|-1|This Corpse Eater resists Wyrd damage.",
                "mistbearer-fire|Mistbearer|Fire|1|Fire is effective against Mistbearers.",
                "mistbearer-wyrd|Mistbearer|Wyrd|-1|Mistbearers resist Wyrd damage.",
                "wyrdheir-cold|Wyrdheir|Cold|-1|This Wyrdheir resists cold damage.",
                "nivera-fire|Nivera|Fire|1|Fire is effective against Nivera.",
                "rimefiend-fire|Rimefiend|Fire|1|Fire is effective against Rimefiends.",
                "electric-golem-poison|Electric Stagfather Golem|Poison|1|Poison damage is effective against the electric Stagfather golem.",
                "charred-cold|Charred Wyrdspawn|Cold|1|Cold damage is effective against this charred Wyrdspawn.",
                "charred-fire|Charred Wyrdspawn|Fire|-1|This charred Wyrdspawn resists fire damage.",
                "flamegobbler-cold|Flamegobbler|Cold|1|Cold damage is effective against Flamegobblers.",
                "flamegobbler-fire|Flamegobbler|Fire|0|Flamegobblers are immune to fire damage.",
                "inherited-cold|Inherited Cold Weakness|Cold|1|Cold damage is effective against this summoned creature.",
                "crystal-cold|Crystal,Crystal Body|Cold|1|Cold damage is effective against this crystal body.",
                "slime-cold|Wyrd Slime|Cold|1|Cold damage is effective against Wyrd Slimes."
            };
            foreach (string row in rows) Add(result, row, 40);
            string[] frozen = { "Frozen Undead", "Frostgrot", "Frost Wolf", "Frost Angel", "Ice Weaver Champion", "Ice Weaver Wolf", "Ice Trial Wyrd", "Ice Statue" };
            foreach (string target in frozen)
            {
                string id = target.ToLowerInvariant().Replace(' ', '-');
                Add(result, id + "-fire|" + target + "|Fire|1|Fire is effective against this " + target.ToLowerInvariant() + ".", 70);
                Add(result, id + "-cold|" + target + "|Cold|-1|This " + target.ToLowerInvariant() + " resists cold damage.", 70);
            }
            return result.ToArray();
        }

        private static void Add(List<CombatLesson> result, string row, int priority)
        {
            string[] fields = row.Split('|');
            result.Add(new CombatLesson { Id = fields[0], Targets = fields[1], TargetIdentities = fields[1].Split(','), Kind = fields[2],
                Direction = int.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture),
                Text = fields[4], Icon = IconFor(fields[2]), Priority = priority });
        }

        internal static string IconFor(string kind)
        {
            switch (kind)
            {
                case "Slash": return "one_handed_sword";
                case "Axe": return "one_handed_axe";
                case "Pierce": return "one_handed_spear";
                case "Blunt": return "one_handed_blunt";
                case "Arrow": return "archery";
                case "Fire": return "magic_fire";
                case "Cold": return "magic_cold";
                case "Electric": return "magic_electric";
                case "Poison": return "magic_poison";
                case "Wet": return "magic_wet";
                case "Blood": case "Bleed": return "magic_blood";
                case "Necrotic": return "necro";
                case "Wyrd": return "wyrd";
                default: return "combat";
            }
        }

        internal static bool Matches(CombatLesson lesson, string target, string kind, float multiplier)
        {
            if (lesson.Kind != kind && !(lesson.Kind == "Physical"
                && (kind == "Slash" || kind == "Pierce" || kind == "Blunt"))) return false;
            if (lesson.Direction == 0 ? multiplier > 0.0001f
                : lesson.Direction > 0 ? multiplier <= 1.001f : multiplier >= 0.999f || multiplier <= 0.0001f) return false;
            foreach (string alias in lesson.TargetIdentities ?? lesson.Targets.Split(',')) if (alias == target) return true;
            return false;
        }
    }
}
