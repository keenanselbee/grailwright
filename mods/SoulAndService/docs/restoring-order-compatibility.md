Restoring Order Compatibility
============================

Implemented in 3.8.1 and extended in 3.8.2; see
[quest-compatibility.md](quest-compatibility.md) for Forge and encounter cleanup.
The four-camp behavior below remains covered. Native assembly compilation and executable regression
coverage are separate from in-game verification; SAS-SMOKE-70 through 74 in
[TEST-MATRIX.md](TEST-MATRIX.md) remain unrun.

Run `tools/Test-RestoringOrderExecutable.ps1` from this mod's directory for the
actual-source harness and integration contracts. It uses native test doubles;
the full mod also compiles against the installed game assemblies.

Version 3.8.3 defers scene-listener setup until World.EventSystem exists.
Native SceneLifetimeEvents construction subscribes to that event system; an
earlier access faults the native static initializer for the entire session and
can block application initialization. Listener setup still precedes hero or
servant creation so startup story events are observed. Shutdown also tolerates
services that have not initialized. The executable harness reproduces the
early-access failure with a faulting static constructor and verifies deferred
subscription, no duplicate listeners, and subsequent quest repair. The cold
launch check SAS-SMOKE-79 remains Not run.

The four Horns of the South objectives count live locations by camp enemy tag.
Claim already kills the original correctly, but the raised copy inherited the
same tag from its location template. Native objective trackers cache matching
locations when they register, so removing a tag after spawning is too late.
The shared HOS_Retake story also checks those tags independently.

| Camp | Enemy tag | Quest template GUID |
| --- | --- | --- |
| Little Grove | PostHOS:AbandonedVillageEnemy | ba60ab23923c60142ade0e1d47ead532 |
| The Gallows | PostHOS:GallowEnemy | f29af16d609c07447b431cf523a41016 |
| King's Road | PostHOS:KingsRoadEnemy | 460430485454f5e41901ae40fc8fe181 |
| Merchant Ruins | PostHOS:MerchRuinsEnemy | 7580de83591f7d54385e24926c558a0f |

RestoringOrderRuntime creates servant locations with the same native defaults as
LocationTemplate.SpawnLocation, removes these instance tags (plus the reviewed
3.8.2 encounter tags documented above), then registers
the location through World.Add. Ordinary raising (including Claim and Raise All)
and persistent reconstruction use that helper. Original enemies, corpses, shared
templates, unrelated tags, and existing eligibility protections stay intact.

Confirmed S&S roots retain camp provenance from their unchanged LocationSpec.
After main-scene startup stories and scene initialization finish, a throttled
repair visits the four active quests' matching alive-only, zero-target,
lesser-or-equal trackers in their correct scene. It removes cached servant copies
through native RemoveLocation, preserving listener cleanup, counts, UI updates,
and native quest completion.

When restored with no matching locations, the native tracker can remain inactive
at zero. The repair activates that exact tracker only with affected owned-servant
provenance, an empty cache/counter, and no remaining native-countable targets.
It follows the native IAlive/dead-dummy rules; an unknown target blocks recovery.
Native CheckIfCompleted still owns objectives, rewards, story callbacks, and
repeat-completion guards. No death events or quest-completion flags are forged.
Missing private tracker APIs disable counter repair with a warning while new
copy tag isolation remains independent.

The separately reported servant disappearance is not reproduced. The complete
shared camp story contains no enemy-tag kill/discard operation, and the nine
bandit NPC template families behind the 18 affected reusable location templates
are not Wyrd-bound. Neither a broad discard exemption nor a repeller exemption
is justified by the inspected data.

With Diagnostics enabled, affected servants log at most one death, Destroy,
and non-domain discard trace per lifetime, including source/copy/template IDs,
camp quest state, hold state, scene readiness, position, and caller stack.
Normal domain unload does not emit a discard trace. Death listeners and scene
listeners are disposed on their respective lifecycle boundaries. These traces
collect evidence without blocking ordinary servant death or service endings.

Inspection baseline: installed TG.Main.dll SHA-256
`749aabbfbec121bb69bda0ae226223154406d2c990df3312ad12365d513fa982`.
The exact serialized HOS_Retake story was parsed through all 5,760 bytes.
