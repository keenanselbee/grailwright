"""Validate retained parent identities and every adapter member without loading vendor code."""
import hashlib
import os
from pathlib import Path

import dnfile


def verify(path, expected_hash, modern):
    data = path.read_bytes()
    assert hashlib.sha256(data).hexdigest() == expected_hash, f"Parent identity changed: {path}"
    pe = dnfile.dnPE(str(path))
    types = {str(t.TypeNamespace) + "." + str(t.TypeName): t for t in pe.net.mdtables.TypeDef.rows}
    plugin = types["WyrdSight.Plugin"]

    def method(owner, name, signature, static=False):
        matches = [m.row for m in types[owner].MethodList if str(m.row.Name) == name]
        assert len(matches) == 1, f"{owner}.{name}: absent or ambiguous"
        row = matches[0]
        assert row.Signature.value.hex() == signature, f"{owner}.{name}: signature"
        assert row.Flags.mdStatic == static, f"{owner}.{name}: static/instance"

    for name in ["HandleInput", "OnSceneChanged"]:
        method("WyrdSight.Plugin", name, "200001")
    if modern:
        fields = [f.row for f in plugin.FieldList if str(f.row.Name) == "_toggledOn"]
        assert len(fields) == 1 and fields[0].Signature.value.hex() == "0602"
        assert not fields[0].Flags.fdStatic and not fields[0].Flags.fdInitOnly
        method("WyrdSight.Plugin", "get_IsOn", "200002")
        method("WyrdSight.Plugin", "UpdateWyrdnight", "200001")
        method("WyrdSight.Plugin", "Notify", "0001010e", True)
        method("WyrdSight.Glow.Helpers.GlowConfigEvaluator", "NotifyChanged", "000001", True)
        method("WyrdSight.Utils.StorageTransformDumper", "DumpNearby", "000001", True)
    else:
        for name in ["get_IsToggledOn", "get_IsToggleTargetOn"]:
            method("WyrdSight.Plugin", name, "200002")
        for name in ["ToggleWyrdSight", "ToggleIllegalItemDisplay"]:
            method("WyrdSight.Plugin", name, "200001")

    config = {str(f.row.Name): f.row.Signature.value for f in types["WyrdSight.WyrdConfig"].FieldList}
    # ECMA-335 generic instance fields: ConfigEntry<bool> or ConfigEntry<KeyCode>.
    assert config["Enabled"][-2:] == bytes([1, 2])
    assert config["IllegalItemHotkey"] == config["Hotkey"]
    if modern:
        assert config["DumpStorageTransformsHotkey"] == config["Hotkey"]
        assert config["EnableIllegalDisplay"] == config["Enabled"]
    keys = ["Enabled", "Highlight Key", "Illegal Item Hotkey"]
    if modern:
        keys += ["Dump Storage Transforms Key", "Enable Illegal Item Display"]
    assert all(key.encode("utf-16-le") in data for key in keys), "Required config key absent"
    print(f"Passed actual {'1.3.0' if modern else '1.2.0'} parent identity, adapter signatures, and config metadata.")
    pe.close()


staging = Path(os.environ["APPDATA"]) / "Vortex/taintedgrailthefallofavalon/mods"
verify(
    staging / "Wyrd Sight-94-1--1768358824/WyrdSight.dll",
    "3bbebb1034cd531b7a76c169acc556a1b1ebcfe604fa2b688ff7d10d96af0921",
    False,
)
verify(
    staging / "vdb-import-5bd3b9577177451395df27d59e592b27e087a4072fd35d97998a5954a0bd3da2/WyrdSight.dll",
    "421e6e5501e8ff4dc785c148cd1e71715190d41eeb754faad6c07420aba63f5b",
    True,
)
