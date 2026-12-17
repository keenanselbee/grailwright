"""Read-only metadata check for the exact optional wheel writer contract."""
import hashlib
import sys
from pathlib import Path
import dnfile


def compressed(data, offset):
    first = data[offset]
    if first < 0x80:
        return first, offset + 1
    if first < 0xC0:
        return ((first & 0x3F) << 8) | data[offset + 1], offset + 2
    return ((first & 0x1F) << 24) | int.from_bytes(data[offset + 1:offset + 4], 'big'), offset + 4


target = Path(sys.argv[1])
pe = dnfile.dnPE(str(target), clr_lazy_load=True)
try:
    types = [t for t in pe.net.mdtables.TypeDef
             if str(t.TypeNamespace) == 'Better_UI.Patches' and str(t.TypeName) == 'ExtraLoadoutWheelPatch']
    assert len(types) == 1, 'Missing or ambiguous parent writer type'
    for name in ['ApplyWheelIcons', 'RestoreSlotLocals']:
        methods = [m.row for m in types[0].MethodList if str(m.row.Name) == name]
        assert len(methods) == 1, 'Missing or ambiguous writer: ' + name
        method = methods[0]
        signature = method.Signature.value
        assert method.Flags.mdStatic and signature[:4] == bytes([0, 1, 1, 0x12]), name + ' must be static void with one class parameter'
        token, end = compressed(signature, 4)
        assert end == len(signature) and token & 3 == 1, name + ' must reference a declared external class'
        parameter = pe.net.mdtables.TypeRef.rows[(token >> 2) - 1]
        actual = str(parameter.TypeNamespace) + '.' + str(parameter.TypeName)
        assert actual == 'Awaken.TG.Main.Heroes.CharacterSheet.QuickUseWheels.VCQuickLoadout', actual
    print('Better UI wheel parent contract passed; SHA256=' + hashlib.sha256(target.read_bytes()).hexdigest())
finally:
    pe.close()
