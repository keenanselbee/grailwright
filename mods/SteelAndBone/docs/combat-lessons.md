# Combat lessons

Steel and Bone 4.5.0 teaches demonstrated combat rules through the optional Grail
Floating Text 2.7.0 `OnceEvents` capability. `ShowCombatLessons` defaults to true
and is independent of diagnostics and damage-number modes. Older or absent GFT
leaves this feature inactive. Disabling lessons or Steel and Bone cancels its
pending messages without forgetting learned lessons.

Version 4.5.9 resolves GFT only through its registered plugin assembly and caches
unsupported providers. A late or replaced provider can still become available;
transient delivery failures retain the existing retry cooldown. Combat does not
scan loaded assemblies for this optional integration. Status-immunity teaching
rejects positive, successful, non-player, and friendly-target applications before
checking the provider. The reported first-hit hitch still needs in-game comparison;
these changes remove a known expensive lookup without establishing its cause.

## Presentation and history

Each lesson uses Discovery style, the Combat category, Low priority, the configured
Long duration (4.5 seconds by default), and an appropriate built-in icon. GFT owns
the display and history. There is at most one contextual lesson on screen, at
least ten seconds between starts for a source, and at most three recent pending
candidates per source. Pending candidates expire after thirty seconds and never
survive a restart. Existing higher-priority messages get space first.

GFT records a lesson when its eligible canvas presentation is about to render,
with a visible text view and valid font. Enqueue acceptance is not a display
receipt. Loading, transitions, cutscenes, focus, opacity, source controls, and the
Combat category can prevent presentation without consuming the lesson. Learned
history lives beside GFT's config in `ks.tgfoa.grail-floating-text.shown-lessons.txt`.
It spans saves and characters using that local config directory and survives
configuration schema resets. An unreadable ledger fails closed instead of
discarding history; write failure pauses further learning in the session.

`ResetCombatLessons` is a one-shot source-only reset. Semantic IDs and revisions
identify rules, not enemies, text translations, presets, numeric multipliers, or
mod versions. Ordinary tuning keeps the same receipt. Change a semantic revision
only when an already-learned statement becomes materially wrong.

## Evidence and selection

Candidates come from the real per-part damage resolution and are offered only
after an outgoing hero damage outcome. A component must contribute at least 25%
of the original hit to teach its matchup. Favorable component lessons also
require a favorable combined material result. Critical color, damage magnitude,
and visual sensitivity never establish a matchup. A fully blocked hit teaches
nothing unless the resolved material result itself proves immunity.

Direct hits cover physical and magical damage. Hero-attributed bleed and poison
damage can teach their damage rule from a tick; the same stable receipt prevents
repeated teaching. Damage resistance does not imply status immunity. The separate
status-immunity lesson requires a real `CharacterStatuses.AddStatus` attempt,
its rejected native result, and a matching exact or inherited native immunity.
It does not infer immunity from an unchanged buildup meter.

Applied custom rules provide their target identity. When native data supersedes
a rule, existing exact-target flags or confirmed material/family classification
can provide that identity. A rule that did not run is not claimed to have run.
Native multipliers must agree with the direction of the authored statement.
Each damage outcome selects at most one unseen lesson, prioritizing immunity,
resistance, and specific frost exceptions over ordinary favorable matchups.

Techniques require an applied pommel, heavy-breach, area-swarm, or armored-spell
rule. Tenacity teaching requires the actual health-damage Tenacity path and
positive relief. The status event is independently observable from the damage
event. These notifications never alter damage or status application.

## Authored coverage

The [full catalog of 120 matchup lessons](combat-lesson-catalog.md) mirrors
[`CombatLessonCatalog.cs`](../src/CombatLessonCatalog.cs). Its stable IDs, matching
targets, damage kind, expected direction, icon mapping, and player text are kept
together and exercised by the executable balance harness.

Covered families include exposed flesh; light, medium, and heavy humanoid armor;
bone; stone; flora and wood; fleshy undead; drowned, infected, and sea flesh;
spirits; constructs; swarms; and the distinct Blood and Necrotic rules. Bleed and
Poison lessons explicitly discuss damage. Exact lessons cover the physical
exceptions and frost, fire, crystal, and Wyrd reactions already identified by
Steel and Bone's runtime classifiers.

Additional applied-rule lessons use these stable identities:

| ID | Trigger | Player lesson |
|---|---|---|
| `pommel-impact` | Favorable applied pommel rule | Pommel strikes can exploit a body's blunt-impact weakness. |
| `heavy-material-breach` | Applied heavy material breach | Heavy attacks soften some physical material resistance. They do not bypass armor or native immunity. |
| `area-swarm` | Favorable applied swarm area rule | Area attacks have an advantage against swarms. |
| `spell-{material}-{kind}` | Applied armored-spell rule with a positive material contribution | The observed spell gains an advantage against the observed armor material. |
| `spell-armor` | Positive armored-spell rule without a material-specific contribution | Some direct spells gain an armor matchup bonus. Numerical armor can still reduce the final damage. |
| `weakspot-tenacity` | Actual direct-health Tenacity relief on a weak spot | Weak-spot hits halve direct-hit Tenacity. Material weakness does not stack extra relief on top. |
| `material-tenacity` | Actual direct-health Tenacity relief from material advantage | Material advantages reduce direct-hit Tenacity, up to half at a 20% advantage. |
| `status-immunity` | Rejected status attempt matching native immunity | This foe is immune to the status you just attempted. Status immunity is separate from damage resistance. |

Potential named status-immunity variants, independent Chill success, and additional
native-only enemy-specific lessons remain outside this catalog until they have
equally reliable identity and outcome evidence. No Holy/Silver system, enemy-name
guess, immunity claim from low damage, or arbitrary weapon recommendation is added.

## Verification

Run `mods/SteelAndBone/tools/Test-CombatBalanceExecutable.ps1` and
`mods/GrailFloatingText/tools/Test-OnceEventsExecutable.ps1` from the repository
root. `mods/GrailFloatingText/tools/Test-OnceEventsPresentation.ps1` exercises the
production presentation flow with isolated UI doubles, including render receipts
and suppression. Build both mods through the root
`tools/Build-Mod.ps1`. Provider rendering, optional-dependency behavior, readable
timing, and gameplay balance require the authored in-game test matrices; isolated
tests are not proof of gameplay acceptance.

`mods/SteelAndBone/tools/Test-CombatLessonProviderExecutable.ps1` executes the
production provider binding and status-immunity hook against isolated doubles.
It covers absent, missing-API, unsupported, late, replaced, and removed providers,
delegate reuse, delivery failure recovery, and eligible versus irrelevant statuses.
