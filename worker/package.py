from pathlib import Path
import os,zipfile,hashlib
base=Path(__file__).resolve().parent
cache=Path(os.environ.get("NUGET_PACKAGES",Path.home()/'.nuget/packages'))
dest=base.parent/'StationWorker-0.3.2-win-x64.zip'
dist=base/'bin/win'
def windows(name,encoding):
    return (base/name).read_text('utf-8').replace('\n','\r\n').encode(encoding)
with zipfile.ZipFile(dest,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for name in ['Test-send.cmd','Connect.cmd','Update-service.cmd','Export-Catalog.cmd','Check.cmd','Install-service.cmd','Status.cmd']:
        z.writestr(name,windows(name,'ascii'))
    z.writestr('README.txt',windows('README.md','utf-8-sig'))
    for f in sorted((dist/'Worker').rglob('*')):
        if f.is_file() and f.suffix.lower() in {'.dll','.exe','.json'}:
            z.write(f,f.relative_to(dist))
    for f in ['microsoft.netcore.app.runtime.win-x64/10.0.16/LICENSE.TXT','microsoft.netcore.app.runtime.win-x64/10.0.16/THIRD-PARTY-NOTICES.TXT','firebirdsql.data.firebirdclient/10.3.4/license.txt']:
        z.write(cache/f,'Licenses/'+f.split('/')[0]+'-'+Path(f).name)
    z.write(base/'packages.lock.json','Licenses/packages.lock.json')
with zipfile.ZipFile(dest) as z:
    assert z.testzip() is None
    assert z.read('Worker/StationWorker.exe')[:2]==b'MZ'
    for s in ['StationWorker.dll','StationWorker.runtimeconfig.json','StationWorker.deps.json','FirebirdSql.Data.FirebirdClient.dll','e_sqlite3.dll','coreclr.dll','System.ServiceProcess.ServiceController.dll']:
        assert 'Worker/'+s in z.namelist()
    assert not any(n.endswith(('.db','.dpapi','.log','.pdb')) for n in z.namelist())
    print(len(z.namelist()), dest.name,dest.stat().st_size,hashlib.sha256(dest.read_bytes()).hexdigest())
