"""Read-only installed asset contracts for the exact talent/garb hooks. No exports."""
import hashlib
import importlib.util
import json
import math
from pathlib import Path
import struct
import sys
import uuid
import dnfile

ROOT = Path(__file__).resolve().parents[3]
GAME = Path(sys.argv[1])
spec = importlib.util.spec_from_file_location("asset_audit", ROOT / "tools/game-inspection/Export-FoodPotionAudit.py")
audit = importlib.util.module_from_spec(spec)
spec.loader.exec_module(audit)
import UnityPy
UnityPy.config.FALLBACK_UNITY_VERSION = audit.UNITY_VERSION
aa = GAME / audit.ADDRESSABLE_ROOT
catalog, _ = audit.read_catalog(aa / "catalog.json")
skills_path = aa / "StandaloneWindows64/templates.skills_assets_all.bundle"
items_path = aa / "StandaloneWindows64" / audit.ITEM_BUNDLE
templates_path = next((aa / "StandaloneWindows64").glob("templates_assets_all_*.bundle"))
archive_path = GAME / "Fall of Avalon_Data/StreamingAssets/Skills/skills.arch"
skills = UnityPy.load(str(skills_path))
items = UnityPy.load(str(items_path))
templates = UnityPy.load(str(templates_path))
archive = next(iter(UnityPy.load(str(archive_path)).files.values()))
checks = 0


def require(condition, message):
    global checks
    assert condition, message
    checks += 1


def trees(env, guid):
    reader = env.container[catalog[guid]]
    return audit.component_trees(reader.read()) if reader.type.name == "GameObject" else [reader.read_typetree()]


def graph(guid):
    tree = next(t for t in trees(skills, guid) if "graphGuid" in t)
    raw = b"".join(struct.pack("<i", tree["graphGuid"][f"_guidPart{i}"]) for i in range(1, 5))
    forms = {raw.hex(), uuid.UUID(bytes_le=raw).hex, "".join(raw[i:i+4][::-1].hex() for i in range(0, 16, 4))}
    members = [name for name in archive.files if any(f in name.lower() for f in forms)]
    require(len(members) == 1, "Exact archived graph must resolve uniquely")
    data = audit.raw_bundle_file(archive, members[0])
    return json.loads(data[data.index(b"{\x00"):].decode("utf-16-le"))["graph"]["elements"]


best = "400cd277bbcc15b4dbca53e11747ef5c"
best_graph = "e3d919df2c6ac1d43bef2082226d8807"
respite = "eff9b527060186948b916f6c7250c371"
respite_graph = "3eeca72ba85ad934c9d7ec1d1a071926"
garb_graph = "0ca1671654218694fad03deeb1e5bf11"
for talent, graph_id, values in [(best, best_graph, [.2, .4, .6]), (respite, respite_graph, [.2, .3, .4])]:
    levels = next(t["levels"] for t in trees(templates, talent) if "levels" in t)
    require(len(levels) == 3, "Known three-rank talent")
    for level, value in zip(levels, values):
        require(len(level["skills"]) == 1, "Exactly one native skill per rank")
        skill = level["skills"][0]
        require(skill["skillGraphRef"]["_guid"] == graph_id, "Exact per-rank graph identity")
        variables = {v["name"]: v["value"] for v in skill["variables"]}
        require(abs(variables["ValueMultiplier" if talent == best else "Chance"] - value) < .00001, "Native rank coefficient/chance")
        if talent == respite:
            require(math.isinf(variables["StatValue"]) and variables["StatValue"] > 0, "Native full-bar amount")
            datums = {v["name"]: v["value"]["simpleValue"]["rawValue"] for v in skill["datums"]}
            require(datums["OnCriticalAttack"] == 1 and sum(datums.values()) == 1, "Only critical eligibility enabled")

best_nodes = graph(best_graph)
require(sum(n.get("$type", "").endswith("BeforeDamageDealtUnit") for n in best_nodes) == 1, "Exact late listener exists once")
require(any(n.get("member", {}).get("name") == "ArmorValue" for n in best_nodes), "Native resolved armor query retained")
require(any(n.get("member", {}).get("name") == "IsMelee" for n in best_nodes), "Native melee predicate retained")
require(not any(n.get("member", {}).get("name") == "IsPrimary" for n in best_nodes), "Primary-only behavior is an explicit mod eligibility change")
garb_nodes = graph(garb_graph)
amount = [n for n in garb_nodes if n.get("guid") == "9b1016a6-d6ac-4d35-a112-43b68aaf523e"]
require(len(amount) == 1 and amount[0]["member"]["name"] == "Amount", "Exact garb nominal amount node")
require(amount[0]["member"]["targetType"] == "Awaken.TG.Main.Fights.DamageInfo.DamageOutcome", "Garb node is outcome, not a raw-damage property")
require(any(n.get("member", {}).get("name") == "IsPrimary" for n in garb_nodes), "Native primary return filter remains in graph")
for item, coefficient in [("4066d05b1855e4d4b85c9ea8ebd71281", .1), ("a506079ce861234469da8d50c3ff2659", .15)]:
    bindings = [s for t in trees(items, item) for s in t.get("skills", []) if s["skillGraphRef"]["_guid"] == garb_graph]
    require(len(bindings) == 1, "Exact garb skill binding")
    binding = bindings[0]
    values = {v["name"]: v["value"] for v in binding["variables"]}
    require(abs(values["ModifyValue"]-coefficient) < .00001 and values["ValueGain"] == 0, "Native garb percentage/growth retained")
    require(any(v["name"] == "StatEnum" and v["enumReference"]["_enumRef"].endswith(":Stamina") for v in binding["enums"]), "Exact stamina return enum")
respite_nodes = graph(respite_graph)
require(any(n.get("member", {}).get("name") == "IsPrimary" for n in respite_nodes), "Native Respite primary filter")
require(any(n.get("member", {}).get("targetType") == "UnityEngine.Random" for n in respite_nodes), "Native Respite chance roll retained")
require(any(n.get("$type", "").endswith("IncreaseStatBy") for n in respite_nodes), "Native direct return action retained")
print(f"Installed talent/garb asset contracts passed: {checks} checks.")
for path in [aa / "catalog.json", skills_path, items_path, templates_path, archive_path]:
    with path.open("rb") as source:
        digest = hashlib.file_digest(source, "sha256").hexdigest()
    print(path.name, digest)

# Resolve the exact reflection targets without loading Unity/Harmony into the test runtime.
def check_methods(path, expected):
    pe = dnfile.dnPE(str(path))
    tables = pe.net.mdtables
    nested = {id(r.NestedClass.row): r.EnclosingClass.row for r in tables.NestedClass.rows}

    def typename(row):
        if id(row) in nested:
            return typename(nested[id(row)]) + "+" + str(row.TypeName)
        namespace = str(row.TypeNamespace)
        return (namespace + "." if namespace else "") + str(row.TypeName)

    def signature(blob):
        offset = 0

        def number():
            nonlocal offset
            first = blob[offset]
            offset += 1
            if first < 128:
                return first
            if first < 192:
                value = ((first & 63) << 8) | blob[offset]
                offset += 1
                return value
            value = ((first & 31) << 24) | int.from_bytes(blob[offset:offset+3], "big")
            offset += 3
            return value

        def typ():
            code = number()
            primitive = {1: "System.Void", 2: "System.Boolean", 8: "System.Int32", 9: "System.UInt32", 12: "System.Single", 14: "System.String", 28: "System.Object"}
            if code in primitive:
                return primitive[code]
            if code == 16:
                return typ() + "&"
            if code in (17, 18):
                token = number()
                table = tables.TypeDef if token & 3 == 0 else tables.TypeRef
                return typename(table.rows[(token >> 2)-1])
            if code in (19, 30):
                return ("!" if code == 19 else "!!") + str(number())
            if code == 21:
                name = typ()
                return name + "<" + ",".join(typ() for _ in range(number())) + ">"
            raise AssertionError(f"Unsupported relevant signature code {code}")

        call = number()
        if call & 16:
            number()
        count = number()
        returned = typ()
        args = [typ() for _ in range(count)]
        return returned, args

    for type_name, method_name, parameters, returned in expected:
        owners = [r for r in tables.TypeDef.rows if typename(r) == type_name]
        require(len(owners) == 1, "Exact native target type: " + type_name)
        matches = [signature(m.row.Signature.value) for m in owners[0].MethodList if str(m.row.Name) == method_name]
        require(sum(args == parameters and result == returned for result, args in matches) == 1,
                "Exact native target signature: " + type_name + "." + method_name)
    pe.close()

managed = GAME / "Fall of Avalon_Data/Managed"
base = "Awaken.TG.Main."
skill = base + "Skills.Skill"
damage = base + "Fights.DamageInfo.Damage"
flow = "Unity.VisualScripting.Flow"
check_methods(managed / "TG.Main.dll", [
    (base + "Skills.Units.Passives.PassiveListenerUnit", "Enable", [skill, flow], "System.Void"),
    (base + "Skills.Units.Passives.PassiveListenerUnit", "Disable", [skill, flow], "System.Void"),
    (base + "Skills.Units.Passives.PassiveListenerUnit", "Trigger", ["Awaken.TG.VisualScripts.Units.Utils.AutoDisposableFlow", "System.UInt32"], "System.Void"),
    (base + "Skills.Units.Passives.PassiveListenerWithPayloadUnit`2", "Trigger", ["Unity.VisualScripting.GraphReference", "!1"], "System.Void"),
    (base + "Character.HealthElement", "OnDamage", [damage], "System.Void"),
    (base + "Character.HealthElement", "BeforeHealthDecreaseEvents", [damage], "System.Void"),
    (base + "Fights.DamageInfo.DamageTypeDataBase", "CalculateMultiplier", [damage + "&", base + "Character.IAlive"], "System.Single"),
    (skill, "GetVariable", ["System.String", base + "Character.ICharacter"], "System.Nullable`1<System.Single>"),
    (base + "Heroes.Stats.Stat", "IncreaseBy", ["System.Single", base + "Heroes.Stats.ContractContext"], "System.Boolean"),
    (base + "Heroes.Development.Talents.TalentTemplate+Level", "Description", [base + "Heroes.Development.Talents.Talent", "System.Int32"], "System.String"),
    (base + "Heroes.Items.Tooltips.Descriptors.ExistingItemDescriptor", "get_ItemDescription", [], "System.String"),
])
check_methods(managed / "Unity.VisualScripting.Flow.dll", [
    ("Unity.VisualScripting.GetMember", "Value", [flow], "System.Object"),
    (flow, "GetValue", ["Unity.VisualScripting.ValueOutput"], "System.Object"),
])
print(f"Installed native reflection overload contracts passed; {checks} total asset/metadata checks.")
