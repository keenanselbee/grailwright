using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Awaken.TG.Assets;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes.HUD.Summons;
using Awaken.TG.MVC;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace SoulAndService
{
    internal static class RaisedServantPortraitRuntime
    {
        private sealed class PortraitAssignment
        {
            internal string Filename;
        }

        private static readonly Dictionary<string, string> PortraitsByNpcTemplateGuid =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                // Ogres. Ordinary and elite Cuanacht templates deliberately share
                // one portrait because the census confirms the same visual prefab.
                { "757f193bd25cf8f4e9f51e5f9b086512", "ogre.png" },
                { "600d876ac2f5f074aa3fb6eb200c87db", "ogre.png" },
                { "bce91cbbe6d55af4aa0ce2467f5be5b1", "ogre_cuanacht.png" },
                { "ac9330736104895449a94ed80309fc45", "ogre_cuanacht.png" },
                { "8ae71a8c2d8cd094489cd0f3bef79b43", "ogre_forlorn.png" },

                // Reanimatable minibosses. Archspire deliberately shares the
                // Blood Abomination portrait because both use the exact visual
                // asset. Each Rootambusher material/mesh variant remains distinct.
                { "9f14199b71fc33847babc9df3ac610fd", "sleepwalker.png" },
                { "3c9102f4f0e54434eb8be984bf10bf02", "ice_weavers_champion.png" },
                { "8a709501a390f4141baa2bc4dcfef4ab", "blood_abomination.png" },
                { "afe81c0ae17b3f2488f11872c71722cc", "blood_abomination.png" },
                { "86fe83f56653eb44497ebc6526f8e93e", "rootambusher.png" },
                { "12ef9ba53b049af499d0b743a9141e07", "rootambusher_forlorn.png" },
                { "61f291a7f98df8d46816af23bad76acb", "rootambusher_stronger.png" },
                { "148d1f3c9ae0dbe43849753a144a0ccf", "wight.png" },
                { "c58abbec6fa7f294f92084481a6b3988", "cairnguard.png" },
                { "700f1027ba90b464581e5b49f3208e2d", "eldritch_reaver.png" },
                { "9220824b875fcec438769c4c0d58e77c", "fae_sin.png" },
                { "53043da3f5163ac44ac2b2283ceabeb9", "tibby.png" },
                { "81599521c97a7f84592b338f743cb49d", "elemental_golem_fire.png" },
                { "4ac50927d38ade84eb1c1d7acc2ee1f0", "elemental_golem_ice.png" },
                { "22def49c0a7df6f4cb29835d3cd8dafc", "elemental_golem_lightning.png" },
                { "f8ac21b096f2fc94f82b337ccf04acfb", "elemental_golem_poison.png" },
                { "047c5028d57a6244e8b65ef839c90961", "drowner_knight.png" },
                { "a2ab5d1f3714248488c82c2601be4485", "drowned_knight_female.png" },

                // Reference audit 2026-09-06: exact reusable ordinary templates,
                // existing identity/role artwork, no change to bind eligibility.
                { "8c9f2039c1cdcb341b288e67631a8b1b", "dark_priestess.png" },
                { "b0dfb29a5c3533d468a20925cc91c71e", "poisoned_warrior_two_handed.png" },
                { "22795659916e87c4a8b103b2f3c745c0", "archivist.png" },
                { "262e3fd6c07048c419f025b4fa3c1d1a", "archivist.png" },
                { "cdd32deb79c2051469b1e7581fd4f0f3", "bee_swarm.png" },
                { "b14aa81065cd7314bab4ae8add5871fb", "humanoid_caster.png" },

                // Common human roles. These assets are equipped-role portraits, so
                // the exact template identity is retained rather than guessing from
                // a localized name at runtime.
                { "cd607ea044fdfd04aab5a842cba1dea8", "humanoid_melee.png" },
                { "e5c7760bf65f215469efca6b005199e0", "humanoid_heavy.png" },
                { "9257184245e8d194084131804ffe6f1b", "humanoid_ranged.png" },
                { "f164d147c7a02eb4fae235378c1eb6bc", "humanoid_ranged.png" },
                { "7d21b31eb69468343b15cc12bebbe92b", "humanoid_melee.png" },
                { "d9c8a672c9512a34cb38f59f44d69186", "humanoid_heavy.png" },
                { "b0971c17afcef6547964cd8f953a261e", "humanoid_melee.png" },
                { "e43501633c7dddf499b474962353c743", "humanoid_heavy.png" },
                { "c42189eb9e1bd464496d5e934160d7e6", "humanoid_melee.png" },
                { "3bbe256a3e394a84fab75e7aa168aed0", "humanoid_heavy.png" },
                { "f95d93b2e0e51e942933542cb8728e97", "humanoid_shield.png" },
                { "c38b828458a96d74e9f228cf79366d24", "outlaw_archer.png" },
                { "a679d49cb1406e9429ff9534aa282515", "humanoid_melee.png" },
                { "2d4f4aaffbee6774b9b502329dee3f60", "humanoid_heavy.png" },
                { "ad4ca96e1ad1a9740b9bf5dc89355ef4", "highwayman_archer.png" },
                { "977f0a10a9dc4ab48afbb3b1a14d9fb2", "humanoid_melee.png" },
                { "0a93365fa407bc6418cc0a7ad6a06b83", "humanoid_heavy.png" },
                { "18feee2403b61b448bfa0d1c0b3a5ac2", "humanoid_heavy.png" },
                { "c0d5beb171fb04344bf41220837ee5be", "humanoid_melee.png" },
                { "f6576f3825fdc9643816cb0a4257ba14", "humanoid_heavy.png" },
                { "ea7b8fe791516bf4f9e9db66ec7e7c98", "humanoid_melee.png" },
                { "70f55fe9e44253548924d81aebdaac23", "humanoid_heavy.png" },
                { "1014bdb1a7a56144b9878e708c170b03", "outlaw_archer.png" },
                { "1d16e09447261434698f91ac374242ee", "humanoid_ranged.png" },
                { "1c2abb79f06866e44ae4e2d5f50c7089", "humanoid_ranged.png" },
                { "fb3c83f9f3c8a9643a2abe34393c5751", "humanoid_melee.png" },
                { "a56cdc52b1171fe4b87a5f93609296a9", "humanoid_melee.png" },
                { "b9cc1144c285a9445b8a01e6e4bfd04a", "humanoid_heavy.png" },
                { "8fb5c1dd6ded949408e18d9788fca072", "humanoid_ranged.png" },
                { "565b55fb34077414794605317468e363", "humanoid_melee.png" },
                { "ceb26b5c495896d4390ebdc64a867717", "humanoid_heavy.png" },
                { "11d671065898ca349ab1c1ef1ffb9c9d", "humanoid_ranged.png" },
                { "129b0c6f268d4f240ba045d75b7e6ba3", "humanoid_ranged.png" },
                { "246bc91b106cf424b99dfadd7db67ee6", "humanoid_shield.png" },
                { "39479d8a888667c4193f637c35fe6f36", "humanoid_melee.png" },
                { "816d2601f80aded44a29f93073a03b14", "humanoid_heavy.png" },
                { "7e51f0b74062cf847839a0cccad92998", "humanoid_ranged.png" },
                { "22d44e4b199575b4ea44b4a75456282d", "humanoid_shield.png" },
                { "d278a94be1d5a8c42a3c97b58d8e47fd", "humanoid_melee.png" },
                { "5669de0e751649043bbcc4344d485729", "humanoid_ranged.png" },
                { "ee031f767ea10374f949f9c45f5f6dd9", "humanoid_shield.png" },
                { "382ba830891d2e245ad4b59a5e9ee8f4", "humanoid_melee.png" },
                { "9ab9e2c146a26f14a81d47963f24e814", "humanoid_melee.png" },
                { "ce8cb5b07104c7f4085acf1e8257ea74", "kamelot_deserter_two_handed.png" },
                { "f73940d736832ed47bd78d1685c68d1d", "kamelot_deserter_two_handed.png" },
                { "524e11c181ce06549aaf752328a2c468", "kamelot_deserter_shield.png" },
                { "999e29ef80cb0d949bd1398717418f1c", "humanoid_shield.png" },

                // Skeletons share a body model unless the template is the separate
                // Dal Riata or mage model. No invented weapon-specific art is used.
                { "f1b446cd47126904a8de6d0cda44e755", "skeleton_melee.png" },
                { "49dd2dc3bc8b7f148a214eff4058a2f6", "skeleton_melee.png" },
                { "9d39a031019b07340b6bf1088f7f63af", "skeleton_melee.png" },
                { "e4889b0eff66b284c96452bd84da5bd3", "skeleton_melee.png" },
                { "ece9d791617ced447982217091a7a614", "skeleton_melee.png" },
                { "9311070e59aae6149a9cd5e5d052b869", "skeleton_melee.png" },
                { "832982313dcda9f48aa91785c4d73c7c", "skeleton_melee.png" },
                { "2372ca7c452ec8d43b3d4df7311a98a4", "skeleton_melee.png" },
                { "009b7d15c104b0a4fa1a7302384825b9", "skeleton_melee.png" },
                { "1fa90577d3f15f3489bce40fc4ea307e", "skeleton_melee.png" },
                { "a8eefac7baf28c04b8162a9ce6943b5c", "skeleton_melee.png" },
                { "8e32870876742e44b99b44b4a5d1ad18", "skeleton_melee.png" },
                { "79f45ae581a902246a532a6fa60eda04", "skeleton_dal_riata.png" },
                { "0d2ffa0b170ba784f844034516a78801", "skeleton_dal_riata.png" },
                { "d7c1d7539a09e21419c02f274569144a", "skeleton_dal_riata.png" },
                { "b96fece76ca1ec345b6f2fc0695c3cce", "skeleton_mage.png" },

                // Ordinary zombies and the distinct Drowner combat variants.
                { "0823822484162284eaaa1a4df61701ba", "zombie.png" },
                { "bb0f037d74e053a4f8fa285c83c0d92e", "zombie.png" },
                { "de73d2fc9b989a7449906421175bb296", "zombie.png" },
                { "d68a5c4c0e142854482bb5ef09b28659", "zombie.png" },
                { "0fe782a1adbf9c4469788769cce6b101", "zombie.png" },
                { "37489e8baf6ac794889dc64528b731f5", "zombie.png" },
                { "6bcc069948e06fd48b85fb8ebe432a27", "zombie.png" },
                { "6bace0f5692525b49bdb9674b811da13", "zombie.png" },
                { "9ee6c655a2aff7040882dadd0c5d9b70", "zombie.png" },
                { "1708be9fb65a3c34c8d3a60779bbe735", "zombie.png" },
                { "a1ac30d1aba18db488fe5a1f7b0aec03", "drowner.png" },
                { "3be26ba0a76b77c4fb4980b7dce018c3", "drowner.png" },
                { "3ff0c0aefd32b824ab9642883b7d2ae7", "drowner.png" },
                { "5c77d8639469b0940aa4eb0b9350714e", "drowner_armored.png" },
                { "ac1e08e0d114f4644a9f9326b2690b57", "drowner.png" },
                { "c86e44f8d49ccc646b4818829434243d", "drowner_armored.png" },
                { "e94cf0afe1a66614b9ac4078a93feb27", "drowner_armored.png" },
                { "e59e15e1bb2ac5e47b7d7b48d30e4094", "drowner_two_handed.png" },
                { "4a9643f4d2ae9a945ad4b1cafcad2878", "drowner_two_handed.png" },
                { "4c9a56ae0bf6ce7458577ce773131da7", "drowner_two_handed_elite.png" },
                { "38e9ef8a27409934ea1fc615cc71147f", "drowned_deckhand.png" },
                { "12c0d96e2fbed4243ad4c967ad2ca5a8", "drowned_deckhand.png" },
                { "6f1d6cf59bb932940b852d827158cbdf", "drowned_deckhand.png" },
                { "40517e953e4f7c1408dbc344f3b47bf3", "drowned_mariner.png" },
                { "c236ecca11b67e0408f0172980d20b35", "drowned_mariner.png" },
                { "0a23fdf4e671dfc418ca9fa930fe1056", "drowned_mariner.png" },
                { "3d70b0dc1b5ac6c489db7412226d37cb", "drowned_knight.png" },
                { "4b5d941e8bfc3c34aad1bc90e1b50e98", "drowned_knight.png" },
                { "2b8fa623e95811e42829f2b19b74299d", "drowned_knight.png" },
                { "985b27e2f3ca1e7408981356fd39a823", "drowned_knight_female.png" },
                { "07f2bc8fdd4e0894f88b2047ee5b435a", "drowned_knight_female.png" },

                // Bonemasks and Foredwellers have distinct stable prefabs.
                { "61234e3e2b8e0b044a845e6fadc0a61f", "bonemask_melee.png" },
                { "04c77dfa85b866944bb03254a3c1f8ac", "bonemask_ranged.png" },
                { "860af8ee04e5c954fa3cf58c2f4578d3", "bonemask_mage.png" },
                { "167a33f5764218842a7dd81c00800f60", "foredweller.png" },
                { "439a2dc3cf64e4e4aa792be5b4034cf1", "foredweller_knight.png" },
                { "0f3ebde739b6d864ca51e0731f5b2555", "foredweller_threshold_warden.png" },
                { "6c604fbcafa1119448d858d9564c0dce", "foredweller_warrior.png" },
                { "2d104fa19d2f6ea4eb61eee373c09b3b", "wyrdstalker.png" },
                { "21b8afae1209d934fbe31d501a0a4c65", "wyrdstalker.png" },
                { "c1f3a6c1f3cbee84bbd394c8d8a3b6b0", "wyrdstalker.png" },
                { "1bb5f56ceeae534439cf256aabbbc5f2", "wyrdstalker.png" },
                { "62534d764c8103c4ca369c15a1afc5aa", "wyrdstalker.png" },

                // Animals. Polar variants share the polar-bear art; all wolf
                // variants use the same wolf silhouette, including summons.
                { "edfff6e340c86294d8086f13b62fd786", "bear.png" },
                { "373bc241f803de747b8bff2b19f04df8", "bear.png" },
                { "12d492c8691a1a249a2272f8c8d98af1", "bear.png" },
                { "f7c75b5b760253e4fa279cd226fc3600", "bear.png" },
                { "e6af0722c53b63b4aa200787093ea006", "polar_bear.png" },
                { "6931801be9404524b881f44b3ced5ac1", "polar_bear.png" },
                { "4a3cc470a27576844baf1286b1c0e433", "polar_bear.png" },
                { "65e780cedc8a6a84f8f0bfd743d8ae52", "wolf.png" },
                { "bc80fecbb12aa06409ea44fc9cec53ce", "wolf.png" },
                { "9143397e937cb124b9d1a4148238891e", "wolf.png" },
                { "1a75aa5129676524a9818221e9c297e4", "wolf.png" },
                { "2d4d306d8d6ff224092ebda56b7c8d20", "wolf.png" },

                // Wyrd family. Tier, trial, and colour variants intentionally use
                // their family silhouette unless a dedicated visual asset exists.
                { "3c6f13e6f926144419a6756bbdf7f4f8", "wyrdspawn.png" },
                { "15fd9e7cb719e1a4ba5213d81668b25f", "wyrdspawn.png" },
                { "9a5f80c4ecacdfa4498ff46f80d8d9c8", "wyrdspawn.png" },
                { "624bf72daf3544c4ab16672a60821470", "wyrdspawn.png" },
                { "08fa854dcdd31b5438dc7d10d1df006d", "wyrdspawn.png" },
                { "f4c58e6f1d112e345bf40bb721695f08", "wyrdspawn.png" },
                { "b3a3e258ca9aeb749bc97fdfac77d5d0", "wyrdspawn.png" },
                { "d8342f2ca8c101b4a9a40fc222c70367", "wyrdspawn.png" },
                { "cdfb9cd87635b154d920bf54e1e0929f", "wyrdspawn.png" },
                { "654d09671017a2c4287af8c7d14bb5c3", "wyrdspawn.png" },
                { "6f2218fc1f18aef429f3b0a88bd46bc2", "wyrdspawn.png" },
                { "898a15dce07bc9143b88c7cd10519579", "wyrdspawn.png" },
                { "4e6d2a7ead3099d41bf2f84b6d2f3017", "wyrdspawn.png" },
                { "6cf057d557523c54d948b67ee276f47c", "wyrdspawn.png" },
                { "d568eec98e4137247b5f657da2a95e9f", "fae_sin.png" },
                { "ad8936ad1473ad545a78455a31f54592", "wyrdslime.png" },
                { "419ed4e62fcb7d34091bdde38d1ae2d0", "wyrdslime.png" },
                { "bc0b2dafae034ae4eb9774bd91d1d5cb", "wyrdspirit.png" },
                { "66e21f2d80cf6044f8cabd4cc7876e64", "wyrdspirit.png" },
                { "c1d0d7b72a10e92498b9c33b91e5c0c7", "wyrdspirit_ice.png" },
                { "be8e0342b3991bb4aa4ff71c5c467224", "wyrdheir.png" },
                { "06224cc74af5ddd4581b3dec02fb5422", "wyrdheir.png" },
                { "8c8ba54cdd567e6469d8dace51c0711d", "wyrddeer.png" },
                { "b378b9deab5a3ad46afe87efaa6529fb", "wyrddeer.png" },
                { "4c996ad394eafcd4b831c32ea7cdde83", "eldritch_reaver.png" },
                { "d5e5a980cddb48642a8ef6d93ce9980c", "eldritch_reaver.png" },
                { "d90c1716a44496a4e92d957ec328fca6", "eldritch_reaver.png" },

                // Other repeated, model-backed families with approved art.
                { "fd0ac99da3fceb14dbe0bb30c52ffdc1", "corpse_eater.png" },
                { "fea85a902627b8e419899fb6aab76b83", "corpse_eater.png" },
                { "6200015172ef3c74f8c1619089692dfa", "corpse_eater.png" },
                { "ae6caf66b1ba6a240a91e094a35ae205", "corpse_eater.png" },
                { "08d1bfa9c8dbe034b8479ffa0c0c6969", "corpse_eater_big.png" },
                { "be3cf2a084edcae4782aa65b0e7bc13e", "flamegobbler.png" },
                { "5953dd7c472abb54db1c4be18c714738", "flamegobbler.png" },
                { "2d73287c4f9887446ae0f0d362a8665f", "flamegobbler.png" },
                { "35e748a0637734544a066a58a939d940", "grindylow.png" },
                { "80b6b24bc2ad09c4291b325b4afc5b8d", "grindylow.png" },
                { "a8b21e8a88808f64cad06b9cdb02c19d", "crystal_crawler.png" },
                { "d276b5a001e8bdc4cb597e0230ecb5f6", "fleshtree.png" },
                { "eed20da5bb9b51f4380f161cced66362", "reefback_fleshtree.png" },
                { "7610c7b2cb3e90d4f951c62e7d640b16", "reefback_fleshtree.png" },
                { "26cd6f9800dfba240b348211b862039a", "ice_weaver.png" },
                { "5fe27b558abd08c4998cf0095624f769", "lost_knight.png" },
                { "2d02fe0aeb736a54cbd6913cb6d50065", "lost_knight.png" },
                { "99126ecf23d1d5249b51a606683bbbd2", "lost_knight.png" },
                { "8e858b51649580a4a9d0b5ce70153780", "mistling.png" },
                { "c5402e1720d86fb4f904307442a8e116", "mistling.png" },
                { "1c9dd772331d84849a54f861d9b68f67", "mistling_mistbearer.png" },
                { "704d274309c465c4687455fde065f08c", "mistling_forlorn.png" },
                { "566f38185b023484898c6fdd35d40303", "nuckelavee.png" },
                { "88ae2c4e1982a8c4fab0d98913bf2fb9", "nuckelavee.png" },
                { "f4d3398a0951f4d49b460c45ebe6f475", "redcap.png" },
                { "c710a02d613a6b64aa602d630c4bf185", "redcap.png" },
                { "635d43807b382ec4ea84f70c0395a8d2", "redcap.png" },
                { "b53e1b30b175afe47a7b65ce4b271371", "sharg_hos.png" },
                { "1c7c4a332aa4eee4dbeb2dde0e91cee0", "sharg_hos.png" },
                { "e19ed2ca0c83d034e8840bac647af3d4", "sharg_forlorn.png" },
                { "92ca75444940a744687947022358f03e", "sharg_forlorn.png" },
                { "f3f6d8c7c5e8cc646994845af7623c76", "finbled_heavy.png" },
                { "86b29bb691e35604b983d6940f2b8005", "finbled_heavy.png" },
                { "30c9152812d7dcf44bb1b2cceb2e1c66", "finbled_heavy.png" },
                { "5d866454c35f34a42aa18ee3b28c72ff", "finbled_javelin.png" },
                { "31822a8cf87c7724881aeff539d7f3aa", "finbled_light.png" },
                { "f39d850bc35b4de438c90f9fd45cc18c", "finbled_light.png" },
                { "4c871a598f05c824ba45d64ff1de9c85", "finbled_light.png" },
                { "20da6419ccfc2504bb5457f9a5c05e1c", "finbled_light.png" },
                { "4611de4cbc5a5314e8f2babf5779f100", "floatling.png" },
                { "4af13662b165d0a42aac1d6ff4f77fa6", "floatling.png" },
                { "a54ff53d1dc12d841a832cd82bf26266", "floatling_red.png" },
                { "064584a5bac0e834cb1d5619cf0e086a", "tadpole.png" },
                { "d8efc4e8819325a40b35e9a5b46f62a5", "tadpole.png" },
                { "3d4dd17a9973dd54baa931aff984666e", "wailcap.png" },
                { "1816d0b8ebf419c45a1ad35f60e22cf2", "wailcap.png" },
                { "569583d30fb478145b07605af7548204", "kelpie.png" },
                { "b0933c463c64c58409c7fdb8ca73706f", "tidewraith.png" },
                // Both named Scion minibosses use the exact SonOfTheDepths visual.
                { "8e5c2387c20c61744baae1b8c591689d", "scion_of_the_depths.png" },
                { "3756f86fde1e5e6468b09ac83dc509a4", "scion_of_the_depths.png" },
                { "dde7bff2db17cab46b07ef1e2e35683f", "scion_of_the_depths.png" },
                { "4251f87bd81e94446aa962d3d6e38daa", "frostbitten_female.png" },
                { "cd9ef79b03bf7c846bb9926f29fe313b", "frostbitten_male.png" },
                { "e55941f4903ba7e49a3f86400d45e650", "rimefiend.png" },
                { "9e56bd8810c9f1943a2a7d2682718c99", "plaguewraith.png" },
                { "2295bffda1277d74fa5633143cce3d23", "banshee.png" },
                { "ee1b4d1825c20684fa358f87a2810399", "ancient_beholder.png" },
                { "c867d14ad473bf349854b706e8d6de0e", "ancient_beholder.png" },
                { "af1ac6847ab7db742bbf7a45f2e3b27c", "dryad.png" },
                { "ae0781ca75e96d647b3daeed60c0d282", "dryad.png" },
                { "4449b06bc34b95c48a329caeb9e9ac2a", "dryad.png" },
                { "4a1378d3670badd4196ccae5fad7139c", "dryad.png" },
                { "ee0e2cc972e7e7c4991a9837e14bcdc6", "dryad.png" },
                { "24bf880e26c0f4747bb3bdfb804ee3ce", "dryad.png" },
                { "b2a712b909c245540a6220cc1ee34227", "ghost_human.png" },
                { "e7bd70884401c004883ad422b61e92ad", "ghost_human.png" },
                { "31e6ee4bb554df44db170a4716b1758d", "ghost_human.png" },
                { "29bd1669bee469446b5669c35a5a8501", "ghost_human.png" },
                { "1bc656dc26d493b4f8a7ab9336a7eef1", "ghost_human.png" },
                { "30f98a53f082a6148a2b6b9292592716", "ghost_human.png" },
                { "630113f26d61f90488e62a326ef0cc8e", "ghost_human.png" },
                { "a6930644181ff924fa79632683a33375", "ghost_human.png" },
                { "2039115c1bf6be742b6889346a7c07c5", "ghost_human.png" },
                { "ce1c526481123244cbde5fffbfc3a41d", "fae_sin.png" },
                { "4f662b8518380a04390f9f9450e6e9e5", "fae_sin.png" },
            };

        private static readonly Dictionary<NpcElement, PortraitAssignment> Assignments =
            new Dictionary<NpcElement, PortraitAssignment>();
        private static readonly Dictionary<string, Sprite> Sprites =
            new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> FailedFiles =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        internal static void Patch(Harmony harmony)
        {
            MethodInfo register = AccessTools.Method(
                typeof(SpriteReference),
                nameof(SpriteReference.RegisterAndSetup),
                new[]
                {
                    typeof(IReleasableOwner),
                    typeof(Image),
                    typeof(Action<Image, Sprite>)
                });
            if (register == null)
            {
                throw new MissingMethodException(
                    typeof(SpriteReference).FullName,
                    "RegisterAndSetup(IReleasableOwner, Image, Action<Image, Sprite>)");
            }
            harmony.Patch(
                register,
                prefix: new HarmonyMethod(
                    typeof(RaisedServantPortraitRuntime),
                    nameof(BeforeRegisterAndSetup)));
        }

        internal static void TrackRaisedServant(NpcElement npc)
        {
            if (npc == null || npc.Template == null)
            {
                return;
            }

            string filename;
            if (PortraitsByNpcTemplateGuid.TryGetValue(npc.Template.GUID, out filename)
                || TryGetFamilyPortrait(npc.Template.DebugName, out filename))
            {
                Assignments[npc] = new PortraitAssignment { Filename = filename };
            }
        }

        internal static string GetAssignedPortraitFilename(NpcElement npc)
        {
            PortraitAssignment assignment;
            return npc != null
                && Assignments.TryGetValue(npc, out assignment)
                && assignment != null
                    ? assignment.Filename
                    : string.Empty;
        }

        private static bool TryGetFamilyPortrait(string templateName, out string filename)
        {
            filename = null;
            if (string.IsNullOrEmpty(templateName))
            {
                return false;
            }

            // DebugName is the canonical, non-localized template asset name. Keep
            // these fallbacks only for families with an unambiguous shared model.
            if (templateName.StartsWith(
                    "NPCTemplate_AnimalBear_",
                    StringComparison.Ordinal))
            {
                filename = templateName.IndexOf(
                    "White",
                    StringComparison.Ordinal) >= 0
                    ? "polar_bear.png"
                    : "bear.png";
                return true;
            }
            if (templateName.StartsWith(
                    "NPCTemplate_AnimalWolf",
                    StringComparison.Ordinal))
            {
                filename = "wolf.png";
                return true;
            }
            if (templateName.StartsWith(
                    "NPCTemplate_EnemyForedweller_",
                    StringComparison.Ordinal))
            {
                filename = "foredweller.png";
                return true;
            }
            if (templateName.IndexOf("Wyrdspawn", StringComparison.Ordinal) >= 0)
            {
                filename = "wyrdspawn.png";
                return true;
            }
            if (templateName.IndexOf("Wyrdspirit", StringComparison.Ordinal) >= 0)
            {
                filename = "wyrdspirit.png";
                return true;
            }
            if (templateName.StartsWith(
                    "NPCTemplate_EnemyZombie_Classic",
                    StringComparison.Ordinal))
            {
                filename = "zombie.png";
                return true;
            }
            return false;
        }

        internal static void Shutdown()
        {
            Assignments.Clear();
            FailedFiles.Clear();
            foreach (Sprite sprite in Sprites.Values)
            {
                if (sprite == null)
                {
                    continue;
                }
                Texture texture = sprite.texture;
                UnityEngine.Object.Destroy(sprite);
                if (texture != null)
                {
                    UnityEngine.Object.Destroy(texture);
                }
            }
            Sprites.Clear();
        }

        private static bool BeforeRegisterAndSetup(
            IReleasableOwner owner,
            Image image,
            Action<Image, Sprite> afterAssign)
        {
            VHeroSummonPreview preview = owner as VHeroSummonPreview;
            NpcHeroSummon summon = preview == null ? null : preview.Target;
            NpcElement npc = summon == null ? null : summon.ParentModel as NpcElement;
            PortraitAssignment assignment;
            Sprite sprite;
            if (npc == null
                || !Assignments.TryGetValue(npc, out assignment)
                || !TryGetSprite(assignment.Filename, out sprite))
            {
                return true;
            }

            image.sprite = sprite;
            if (afterAssign != null)
            {
                afterAssign(image, sprite);
            }
            return false;
        }

        private static bool TryGetSprite(string filename, out Sprite sprite)
        {
            if (Sprites.TryGetValue(filename, out sprite))
            {
                return sprite != null;
            }
            if (FailedFiles.Contains(filename))
            {
                sprite = null;
                return false;
            }

            try
            {
                string assemblyDirectory = Path.GetDirectoryName(
                    typeof(SoulAndServicePlugin).Assembly.Location);
                string path = Path.Combine(
                    assemblyDirectory,
                    "icons",
                    "raised-servants",
                    filename);
                byte[] bytes = File.ReadAllBytes(path);
                Texture2D texture = new Texture2D(
                    2,
                    2,
                    TextureFormat.RGBA32,
                    true);
                texture.name = "SoulAndService_" + Path.GetFileNameWithoutExtension(filename);
                if (!ImageConversion.LoadImage(texture, bytes, true))
                {
                    UnityEngine.Object.Destroy(texture);
                    throw new InvalidDataException("Unity could not decode the PNG.");
                }
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Trilinear;
                sprite = Sprite.Create(
                    texture,
                    new Rect(0.0f, 0.0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    100.0f);
                sprite.name = texture.name;
                Sprites[filename] = sprite;
                return true;
            }
            catch (Exception exception)
            {
                FailedFiles.Add(filename);
                sprite = null;
                Debug.LogWarning(
                    "[Soul and Service] Could not load raised-servant portrait "
                    + filename + ": " + exception.Message);
                return false;
            }
        }
    }
}
