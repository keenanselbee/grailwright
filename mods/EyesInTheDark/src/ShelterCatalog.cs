using System;

namespace EyesInTheDark
{
    internal enum ShelterLocationKind
    {
        Shelter,
        Adventure,
        Outdoor
    }

    internal sealed class ShelterLocation
    {
        internal readonly string Guid;
        internal readonly string Name;
        internal readonly ShelterLocationKind Kind;
        internal readonly bool Additive;
        internal readonly bool AllowsWyrdnight;

        internal bool IsIndoor => Kind != ShelterLocationKind.Outdoor;

        internal ShelterLocation(
            string guid,
            string name,
            ShelterLocationKind kind,
            bool additive,
            bool allowsWyrdnight)
        {
            Guid = guid;
            Name = name;
            Kind = kind;
            Additive = additive;
            AllowsWyrdnight = allowsWyrdnight;
        }
    }

    internal static class ShelterCatalog
    {
        private static readonly ShelterLocation[] Locations =
        {
            new ShelterLocation("63861924a328e6e41a6013202c91de87", "ArchspireInterior", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("ef5ed804b2393314cad3ee1703f610e7", "CampaignMap_Cuanacht", ShelterLocationKind.Outdoor, false, true),
            new ShelterLocation("d4ac3bda5d6875f428002f6bb2423c8a", "CampaignMap_Forlorn", ShelterLocationKind.Outdoor, false, true),
            new ShelterLocation("3f87cb1c5e4dacb4bbd48153dcc4b7c8", "CampaignMap_HOS", ShelterLocationKind.Outdoor, false, true),
            new ShelterLocation("12af18e7743b7374f812f1577e40effa", "CampaignMap_Sarras", ShelterLocationKind.Outdoor, false, false),
            new ShelterLocation("a4d3e4458c40dcf45a853287353400d3", "Dungeon_AbhartachCave", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("189618bbf473aab44be30225d37cd174", "Dungeon_AbyssOfSagremor", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("b1c54823f60f4ed47a7b48f1019012d6", "Dungeon_Allmother", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("fb416a5607561c543837a4bbffbbd147", "Dungeon_Archives", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("dc2687ee6eec56c45907115e099cde38", "Dungeon_AsylumRevisited", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("73389228bbe102b41a66bf587e23d006", "Dungeon_AtTheCrestOfTheCurrent", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("5e31b93b1a10cc84186385752e505c2f", "Dungeon_BarrowOftheHornedShadow", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("f6a4880746ae76f4aa934bc413d02ffa", "Dungeon_BloodLake", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("0b23a9ff2de94154b8ac06239de1f5b7", "Dungeon_BrochPrison", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("1796e6cb925892c45ae3bd49bd11ad16", "Dungeon_Caradoc", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("5dd5fb6accb45e342bc4270018561994", "Dungeon_Carnyx", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("e37d9d65e2d157c4283cfb16a4c61f27", "Dungeon_Cave_Flooded", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("6bfb80fd352eaa945b802d68e0445721", "Dungeon_CliffPass_01", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("8257c3562a58a67418c0c91fc73492af", "Dungeon_CobaltArena", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("805da0db88aaca545be4e3fc1893325c", "Dungeon_CorruptedTemple", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("3089fb8e6d486b24290a0edb05ecf498", "Dungeon_CorruptedTempleExterior", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("65b1e8c0707e1d641b0e707797fc345a", "Dungeon_Crypt_01", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("136795c24047246488ec481b20e25703", "Dungeon_Crypt_Denholm", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("7080743f198359649adcbeb037be1edf", "Dungeon_Crypt_Small", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("9c50386ec498b96479b4ecd019818490", "Dungeon_Crypt_Swamp", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("1f1bbe3d562e12342acbcbe57ca8df66", "Dungeon_Crypt_Tower", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("8650ed6a77c2d1446aa2642f16614d90", "Dungeon_Cuanacht_BeastLair", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("76532d7b31268e64b8c47216a18d1524", "Dungeon_Cuanacht_CaveHideout", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("49306a5aff52bf14f99737cd27bac8a4", "Dungeon_DagonetCrypt", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("7ca5295306e076b40a3b2d5bf7d0b2d2", "Dungeon_Diggers", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("da38d3649636fcf4bae0c2a726ff37ed", "Dungeon_DistanceMeaning", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("37dae9061ddf90f4c85dd14c13bb5d68", "Dungeon_Dodheimsgard2", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("8ca81510f06df144886f54c1baa010bd", "Dungeon_Eira", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("b754b8c9ffc1a4b409abcef051f65438", "Dungeon_ElevatorPass", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("bb12a53963e566e4f89e5a1bef28d125", "Dungeon_ElevatorPass_02", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("7a64da45c067af94d82a81f862a1a01a", "Dungeon_ErkhartCave", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("cdfd56dc7219a78498e099da6c51c437", "Dungeon_EtherbloomLove", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("f5a3b7679a7578c49919795644ee3e7c", "Dungeon_FaePortal", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("88722bea885cd2540826b4971a696f96", "Dungeon_Filmore", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("020260f48fa444540a2357cfb7a7b62b", "Dungeon_Foredwellers", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("1b963eb2af93ea74d9682b995d1a98d2", "Dungeon_Forlorn_BonemaskCave", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("db27dd4dece4e6f4ca1ebcb52c4c83c0", "Dungeon_Forlorn_GatesOfKnowledge", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("f377eee96d67bb44c91ad498f2a92c80", "Dungeon_Forlorn_Mine", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("aec3d829a383ce34ea8b0cf9a8148899", "Dungeon_Forlorn_MonsterLair_Bartek", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("4a2f8a6584b24bf45bcfeb7595d5e6dd", "Dungeon_Forlorn_OldWyrdstoneMine", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("d179977c92175334da42bc79e7305dac", "Dungeon_FrostAngel", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("cd1b17e79936b32459193afbbe05c05b", "Dungeon_Galahad", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("db6764ff04a75154b8258cd7197bf68c", "Dungeon_GalahadCrypt", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("5a66a65744860e440bf99adb2b379415", "Dungeon_GawainCrypt", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("0bbb3b4836da561438ececd12f95e1e5", "Dungeon_GongMonster_01", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("a7ad69d5d5e835f46891c04e42da7699", "Dungeon_GoodDriud", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("1b9c64e97437d32459579c9cfca9d3a8", "Dungeon_GrindylowLair", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("99828d6241cef5948946c1459c6f1dfb", "Dungeon_GunnvaldrStronghold", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("a38a21f32023be44ba36aa6fb878ad41", "Dungeon_HarpersTomb", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("c14da484e13d56344ba9670448497926", "Dungeon_Hatchery", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("92dd094fed94e7f4781169a2ded11871", "Dungeon_Hatchery2", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("9456fc4befabbcd41b12f4c1e7287d49", "Dungeon_HeartOfPlague", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("20b3c255d1df96f49b262b4cdc2ca619", "Dungeon_HiddenPassage", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("390326a8e54333f488ceebc07b0ed5f1", "Dungeon_HissHisName", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("d31b2c71115be184cbd26cf5207ba161", "Dungeon_KnightTomb", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("4ffba2bd345b2d748b9810160738cd5e", "Dungeon_LancelotsCrypt_Wyrdness", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("56497cac61992b14eaead8a7071c0ec1", "Dungeon_LirChamber", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("4b47ea26f616bf0448310d71413f0006", "Dungeon_Magdalene_IncenseCave", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("4c1457b3c50b1194bb0c3412ed97eec8", "Dungeon_MathairTemple", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("34107562ef099c14497a1b368ec73079", "Dungeon_Mine_Medium_03_OldSteel_Cultists_v2", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("144695d998938824b8794f27f64ce111", "Dungeon_MinePass", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("67570b69c30a0504ca6846df9067dd76", "Dungeon_NimueTree", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("5a96b302091abef4bb9bee5f4730ad98", "Dungeon_OmenInFlesh", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("9c8a0a87405501a4f92babce36d99445", "Dungeon_PictishHideout", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("d474ac52363389f4b8cc2e48ca3f528c", "Dungeon_RedhatCave", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("70ad3c52a76b09f429c125561a07af85", "Dungeon_SepulchralPath", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("7f19045acca114a46b5e2e1f61d269dd", "Dungeon_Sewal", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("afc1d251169af1e40a67137b3126380d", "Dungeon_Shipwreck", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("51533f4a7e0fc034fa541072bc972917", "Dungeon_Skarnot", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("6277a407fd03c2e46a50f4271df81634", "Dungeon_SmugglersBay", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("7f908189801b54c478b7f26479eb24c9", "Dungeon_SunkenTreasures", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("b873013a525b7c54c9ccc5d14a1296d7", "Dungeon_Sveinn_StagfatherClean", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("0072827f90860a446be9c87b24853196", "Dungeon_TearGarden", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("783ee09800188c941ac0f8e16faded8b", "Dungeon_TheTowerOfBoneAndTimber", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("7a47b94ac169cd14c81e4fe631ab041d", "Dungeon_ThirdGiant", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("3e9c0608016075b43a5c1bf4d89ca9fa", "Dungeon_TrainingGrounds", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("af687398f67308c4fa56b270bc75d5a1", "Dungeon_Ulfr_Interior", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("1831495d94576884cbfba7960f96ed84", "Dungeon_VolkerCliff", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("89b79f029daa41e4180082b86dd04c86", "Dungeon_WarriorGrave", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("1281d333972a10e4da649bd1af9300ba", "Dungeon_Weaver", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("2516c60da736ee840afcbfa56593873f", "Dungeon_Well", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("ffe4132c0dedcf940bfb7e5ada93b73a", "Dungeon_WhisperingCrystals", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("0edcc04c95c90eb47ad09dc41103dc2a", "Dungeon_WithersHideout", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("b758f6844e3bc294580e5037ee66d76f", "DungeonLancelotsCrypt", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("35d575dad7f08ce4ea14ead2ce748ac9", "DungeonLancelotsCrypt_Green", ShelterLocationKind.Adventure, false, false),
            new ShelterLocation("341e8d8db5c06af42bdb6d9c03a8b03c", "Interior_Barracks", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("8bf5470b571e902458d78c6b9389c646", "Interior_Cuanacht_AbandonedBurgherHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("7f835dda682e4a44bba49f22b8719d2f", "Interior_Cuanacht_AileiHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("785b23c5ae5e64e49a0e892793da20a9", "Interior_Cuanacht_AlwynHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("820cef3cea1e80348b581f1502b155c9", "Interior_Cuanacht_AnarchistHut", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("2be98fa71f7fc5845a4976fdb6966585", "Interior_Cuanacht_Barracks", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("830ab8eec2a00324894662bf90012605", "Interior_Cuanacht_BonxieHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("567567b0b3769c845b72f4c9a84639ae", "Interior_Cuanacht_Bookstore", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("7bc0631e46a732d4eb1efc9aa3ccf9d0", "Interior_Cuanacht_BooniesFamilyHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("ca11294c6d27e524fa44ead58eaa0f98", "Interior_Cuanacht_BrochOldJail", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("09a117f98565b8a4a95273bfc17248ff", "Interior_Cuanacht_CaelumHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("038642b7090e3b546913c95f8702e073", "Interior_Cuanacht_DeirdreHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("991161856b95116439fab957de72b3b4", "Interior_Cuanacht_DeliaWorkshop", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("567ac132c9c6a93439636fdd796c2b60", "Interior_Cuanacht_EfyrHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("91f62a7068a2bf64f8acabd4cca6eea9", "Interior_Cuanacht_EliraHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("0d2c6158af5da9f41ac27e9100fadd02", "Interior_Cuanacht_EnoraQuillHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("f9b6bd4368b50e649bcccb1d0609a752", "Interior_Cuanacht_ErwinHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("732736eab4b8c524ebf6795cc33659ea", "Interior_Cuanacht_EtainHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("9578ba6c116682d49838ed26a32c5baa", "Interior_Cuanacht_FirketHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("bad1e36b075b59e4ab27ccf510c3f654", "Interior_Cuanacht_HeroHome", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("200c5b1b293862548af2cefb20880233", "Interior_Cuanacht_Hospital", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("c9eaf57faf8500748a58cdcc8b34fb27", "Interior_Cuanacht_HospitalWarehouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("1942839fd8864694bb3dcebfa4ecf346", "Interior_Cuanacht_House_01", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("22c9ade415d2b1543af16f0d7c87f980", "Interior_Cuanacht_House_02", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("d1f8039621c32de4db2b1bb62fa51056", "Interior_Cuanacht_House_03", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("fb4bc45ba7b4f9046b66bfe1506461b9", "Interior_Cuanacht_LangfordHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("fc7d2abca92111f49bcb627211ec60d2", "Interior_Cuanacht_LileHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("ea43160f7fa20f048aa95c8223449b91", "Interior_Cuanacht_MaireHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("5826623706a2ed2419b2187a33ee0819", "Interior_Cuanacht_MenhirWarehouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("6e5b9441e2aee3144a2040d72b162bba", "Interior_Cuanacht_NeanteHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("a3f6f0d46cbb2c146acb19de6d078061", "Interior_Cuanacht_NinianDadRuinedHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("fda03dc3122cc7349b989d07e54cdf77", "Interior_Cuanacht_OsmondHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("4cde35155d8e7734bbdc09787b606d99", "Interior_Cuanacht_PhaidrosLab", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("251d10c4ca8c14846ac4b3269ba15a05", "Interior_Cuanacht_RuinedHouse_01", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("8bfd1735a778721459f96fe8f410ce24", "Interior_Cuanacht_RuinedHouse_02", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("2e57864edbdb60d46a92ca6ff42c369f", "Interior_Cuanacht_RuinedHouse_Wilbur", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("dd39944011cd22c45b37d436352f0512", "Interior_Cuanacht_SelwynHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("4937dd6dc04c31a419bb7ef082dba066", "Interior_Cuanacht_ShadowbladeHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("e8bcbfbb7f18e8c45bba95482eabf6f2", "Interior_Cuanacht_SineWarehouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("39422c1c152cb764ebdd8e6419d613f5", "Interior_Cuanacht_TalbottHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("c1bad3ead0b0bee45adfc930b43a29b4", "Interior_Cuanacht_Tavern", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("42054cf8e7b4aad439ab8c0ce79cdf42", "Interior_Cuanacht_TwoStory_Redpriest", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("079d35dcb8b6c254c84133b39541a53e", "Interior_Cuanacht_Village_ArevFael", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("d936e1cd3b19bae498a8b0de9b7e7bea", "Interior_Cuanacht_Village_Drevan", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("d36052dd6f55a8043b89f08fcc95d660", "Interior_Cuanacht_Village_FulkoGil", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("3690892f7c666ca42844e2e8adf92534", "Interior_Cuanacht_Village_Maggot", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("4200cf4fe7327ff40b85697d9d38e5e2", "Interior_Cuanacht_Village_MauraReginald", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("1e670fcc6bc2d7143bf16b5f5f7f9054", "Interior_Cuanacht_Village_Mill", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("e9700236bfb60d14988872993fa5a895", "Interior_Cuanacht_Village_RhysEda", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("efe9b351257bea042bd8feddb5aff3b8", "Interior_Cuanacht_Village_Thistle", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("a61fae11d0366a942a1e6ac6aa1a84d7", "Interior_Cuanacht_Warehouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("3aa5ed1bb273d4149b1886f0fa66838a", "Interior_Cuanacht_WhippingPriest", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("be5a9575871e0774fba367b078ccd71c", "Interior_Cuanacht_WulfricHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("3777391f1114e3540806ca5a3aabda9c", "Interior_Cuanacht_YvainCrypt", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("980723c7c80f0dd4ea08c1c1b19b6c18", "Interior_Cuanacht_YvainMansion", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("ab519748f9d86f44a8504f79a6449958", "Interior_Forlorn_AbandonedHouse_01", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("1b3b9130ec077f54e85c137ce62bcc3f", "Interior_Forlorn_AbandonedHouse_02", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("e4e99512f06a8a94aabb2ad26a25bd0e", "Interior_Forlorn_AbandonedHouse_03", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("0f343dfe2a47ca244976021af2d2651b", "Interior_Forlorn_AkiHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("ca2deb9609432eb42a7861188f21f232", "Interior_Forlorn_AngsvarHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("c2efb35c2f53ebb4ea920c78d0bdbd64", "Interior_Forlorn_BarlaamHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("ff5c47c9c7d65ec4b9fdf81d33bf08a1", "Interior_Forlorn_ConchurHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("3be058e8a25b1ff44acf38e2f7d45a79", "Interior_Forlorn_DolfHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("349a36e7c695926498135c5699f1763c", "Interior_Forlorn_ErlendHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("83ff66bbc9229714bb6c5324d11902cc", "Interior_Forlorn_FrigHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("2fc0ddb5507965241b64290925894622", "Interior_Forlorn_GeirrHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("b79c1ade1e803b7449f9ec214eeb4cad", "Interior_Forlorn_GlyrnaHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("a9fa0dc453d7b564990970756bfc4db8", "Interior_Forlorn_HelmiHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("279f3a908ecce314395e59e807eaea41", "Interior_Forlorn_HjarnHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("ff30857d3d8a4d348875f2f3d49ecf59", "Interior_Forlorn_House_01", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("74fc03a2059ddaf41b7eb2964ee6d4de", "Interior_Forlorn_House_02", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("451293b50f8fb9a45855c9c7400e7622", "Interior_Forlorn_House_03", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("39c67464034c32e47b191c6d011dd3fa", "Interior_Forlorn_HrafnHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("c25eab3ab955c6d4da3395a8cb02b83c", "Interior_Forlorn_HuldHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("1325cf17d2ab64546a6fe24057082ea8", "Interior_Forlorn_KjellHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("ce6976dd99f93164f8308fdeb1f14509", "Interior_Forlorn_NessaAndIngeHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("5e849a7d181d1aa41be6b48e9c1c6f4d", "Interior_Forlorn_SaegarHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("20a38ea1b50d75840a78426159118444", "Interior_Forlorn_SeatOfTheElders_01", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("51425de0dfcf81a448eb7ce2a572d3fa", "Interior_Forlorn_SeatOfTheElders_02", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("78c48f665c935de4ebde85606832a458", "Interior_Forlorn_SkuldAndSenjiHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("f65278b490acff341a98e5310919d7f3", "Interior_Forlorn_StigrHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("8b70f6576f1808743b64c8c37de1da2c", "Interior_Forlorn_SveinnSanctuary", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("c2391f6994b847a49a817a74805237bc", "Interior_Forlorn_TheudSleepingHut_01", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("accc6645ab369b443a506dab48ff495f", "Interior_Forlorn_ThrymAndSydara", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("d2178975b0f9fcc4db61b4644d3bb763", "Interior_Forlorn_UlfrBarracks", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("a18c76f9f7ce814439109467493d62f3", "Interior_Forlorn_UlfrBlacksmith", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("8240269dc0d400b42ac259f3bb06c3a2", "Interior_Forlorn_UlfrSleepingHut_01", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("3d8f84aa1c94b144f93372a81a912645", "Interior_Forlorn_UlfrSleepingHut_02", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("2ffa99e177f02f44f822e58a499a0504", "Interior_Forlorn_UlfrSleepingHut_03", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("1aa759fefa7f6744396800e8dd69f0db", "Interior_Forlorn_UlfrSleepingHut_04", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("e5868063f379f7343a1f44577b142525", "Interior_Forlorn_UlfrStonewardens", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("6b100ca6199b21043a977be9196ea744", "Interior_Forlorn_VigdisAndEgillHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("c27765a6100c7e44a941f660ecf0b2a9", "Interior_Forlorn_VolkerBlacksmith", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("260e9cf1da730c6489a35c6d0061981c", "Interior_Forlorn_VolkerShop", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("b99807172f4a2bb40926a8d99e5a42d0", "Interior_Forlorn_VragiAndMyrnaHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("ca714a050d67171458c695237042f691", "Interior_Forlorn_WynneHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("a5dab87dc5ecaba46b2b8ced71a493ec", "Interior_Forlorn_YngviHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("6a6e72aa414285b40b6c2eed427fe50a", "Interior_HoS_AbandonedHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("ee5d016e7e4376e4cbbd1645df527d7c", "Interior_HoS_Captains_Quarters_01", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("386f608c504ca4d48bdbeef82194da30", "Interior_HoS_FearghasHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("94202063109ffe246a9833d8d2bc37c3", "Interior_HOS_FV_Generic_01", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("7ec04b32b1829ef43b3d9e42af714ec9", "Interior_HOS_FV_Generic_02", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("34ae620de1d26ee4894aef558e2682a9", "Interior_HOS_FV_Generic_03", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("7d3a9afb538e9e940b7cd6a3d9ce7607", "Interior_HoS_GuardHouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("e418cf92293de37439578a6c61732032", "Interior_HoS_HeroHome", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("356adf06a78e9cb4988d54ff5bae40f7", "Interior_HoS_HeroHome_01", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("5147ae291cc3d1e4785300e72a32485e", "Interior_HOS_HeroHome_FishingVillage", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("42073438c5ee36d45a3a3c2847a036f9", "Interior_HoS_Jail", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("1fd846bb03deeba43bda6325bb53b366", "Interior_HOS_Kitchen", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("e75a08c852e8993479d84b7877e82860", "Interior_HOS_Lighthouse", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("d64580b4bfe07fe41afaf87b32c4b81c", "Interior_HoS_SleepingHut", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("ae15d1c143c560248a1acd6cb230f794", "Interior_HOS_VillageMill", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("d51e8224005dd7c44a559f9a9e02b08e", "Interior_SeacoastMansion", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("205e02bb2f022774d8334d373fdbd62e", "Interior_Tavern_02", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("1653997f5a4e7fd4381279dcf6520f2c", "Interior_Template_Medium_HoS_Medic", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("4a278822cb88ec24f8fedc25202266fc", "Interior_Template_Medium_HoS_RedPriest", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("8104b1679d16f1d489b523010d7d64e6", "Interior_Template_Small_Cillian_BountyCollector", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("3a7145223ff6324499dc351c27afa4b1", "Interior_Template_Small_HoS_Builder", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("43e5dbd5a5be5134b9bea0ef28ac6caf", "Interior_Template_Small_HOS_LowerLevelGeneric", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("b8edff00a2b311a419e0d4dc8e8e1101", "Interior_Template_Small_Orlaith_Shopkeeper", ShelterLocationKind.Shelter, true, false),
            new ShelterLocation("fd5ca89dc16ed3f41b01c7b6730c20af", "Interior_Template_Small_Osbryhta_Blacksmith", ShelterLocationKind.Shelter, true, false),
        };

        internal static bool TryGet(
            string guid,
            string name,
            bool openWorld,
            bool allowsWyrdnight,
            bool additive,
            bool prologue,
            out ShelterLocation location)
        {
            location = null;
            if (prologue)
            {
                return false;
            }

            for (int index = 0; index < Locations.Length; index++)
            {
                ShelterLocation candidate = Locations[index];
                if (!string.Equals(candidate.Guid, guid, StringComparison.Ordinal)
                    || !string.Equals(candidate.Name, name, StringComparison.Ordinal)
                    || candidate.Additive != additive
                    || candidate.AllowsWyrdnight != allowsWyrdnight)
                {
                    continue;
                }

                if (candidate.IsIndoor)
                {
                    if (openWorld || allowsWyrdnight)
                    {
                        return false;
                    }
                }
                else if (!openWorld || additive)
                {
                    return false;
                }

                location = candidate;
                return true;
            }

            return false;
        }
    }
}
