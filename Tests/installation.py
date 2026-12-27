"""Black-box checks in disposable copies only. Run after building release/."""
from pathlib import Path
import tempfile,sys,shutil,subprocess
src=Path(sys.argv[1])
with tempfile.TemporaryDirectory() as temp:
    root=Path(temp)/"Тест SPT 1.0"
    shutil.copytree(src,root)
    plugin=root/"BepInEx/plugins/Nocturne"
    server=root/"SPT_Runtime/user/mods/Nocturne/Nocturne.Server.dll"
    tools=root/"Tools/Nocturne"
    runner=["dotnet",str(tools/"Nocturne.Profile.dll"),"--verify",str(root)]
    def test(rc,match):
        output=subprocess.run(runner,capture_output=True,timeout=60)
        result=output.stdout+output.stderr
        assert rc==output.returncode and match in result,(match,result)
    def replace(name,body,key,rc=1):
        previous=name.read_bytes()
        try:
            if body is None:name.unlink()
            else:name.write_bytes(body)
            test(rc,key)
        finally:name.write_bytes(previous)
    test(0,b'errors 0')
    replace(plugin/'Assets/NOC.png',None,b'MISSING')
    replace(plugin/'Assets/nocturne.geo',b'bad',b'CONTENT')
    replace(plugin/'Nocturne.dll',b'broken',b'UNREADABLE')
    if len(sys.argv)>2:
        old=Path(sys.argv[2])
        for path in (server,plugin/'Nocturne.dll'):
            replace(path,(old/path.relative_to(root)).read_bytes(),b'VERSION')
    duplicate=plugin.parent/'old installation'/ 'Nocturne.dll'
    duplicate.parent.mkdir()
    shutil.copyfile(plugin/'Nocturne.dll',duplicate)
    test(1,b'DUPLICATE');duplicate.unlink()
    sha=tools/'runtime.sha256';raw=sha.read_bytes()
    replace(sha,b'0'*64+b'  ../../outside\n',b'Invalid release manifest')
    replace(sha,raw+raw,b'Invalid release manifest')
    replace(sha,None,b'FAIL')
    replace(plugin/'Assets/noc-pa.wav',b'truncated',b'CONTENT')
    replace(plugin/'Assets/noc-pa.wav',(plugin/'Assets/noc-sweep.wav').read_bytes(),b'CUSTOM AUDIO',0)
    test(0,b'errors 0')
    assert all(f.read_bytes()==(root/f.relative_to(src)).read_bytes() for f in src.rglob('*') if f.is_file())
    print('Release verification OK / clean, missing, corrupt, duplicate, malformed manifest, custom audio, Cyrillic path, original files intact.')
    if len(sys.argv)>2:print('Version mismatch detected with both 0.9.0 assemblies separately.')
