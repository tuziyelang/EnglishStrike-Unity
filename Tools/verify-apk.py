#!/usr/bin/env python3
"""Structural evidence only. This does NOT establish playability or compatibility."""
import hashlib,json,pathlib,sys,zipfile
p=pathlib.Path(sys.argv[1])
with zipfile.ZipFile(p) as z:
    names=set(z.namelist())
    required={'AndroidManifest.xml','classes.dex','lib/arm64-v8a/libunity.so','lib/arm64-v8a/libil2cpp.so'}
    missing=sorted(required-names)
    bad=z.testzip()
    if missing or bad:raise SystemExit(f'Invalid Unity ARM64 IL2CPP APK: missing={missing}, corrupt={bad}')
report={'file':str(p.resolve()),'size_bytes':p.stat().st_size,'sha256':hashlib.sha256(p.read_bytes()).hexdigest(),
        'arm64_il2cpp_structure':'PASS','signature':'NOT_TESTED','startup_and_gameplay':'NOT_TESTED','physical_device':'NOT_TESTED'}
print(json.dumps(report,indent=2))
p.with_suffix('.verification.json').write_text(json.dumps(report,indent=2))
