"""Run with v8unpack 1.2.15, tree-sitter 0.27.0, tree-sitter-bsl 0.1.6."""
from pathlib import Path
from tempfile import TemporaryDirectory
import hashlib,json,subprocess,sys,zipfile
import tree_sitter as ts
import tree_sitter_bsl

base=Path(__file__).resolve().parent
src=base/'src'
meta='ExternalDataProcessor.json'
module='ExternalDataProcessor.obj.bsl'
def content(path):
    return path.read_text(encoding="utf-8-sig").strip()
code=content(src/module)
parser=ts.Parser(ts.Language(tree_sitter_bsl.language()))
tree=parser.parse(code.encode('utf8'))
assert not tree.root_node.has_error, "BSL syntax tree has errors"
assert 'РежимЗаписиДокумента.Проведение' not in code
assert 'РежимЗаписиДокумента.Запись' in code
settings=json.loads(content(base/'settings.example.json'))
assert all(not x['allowWrite'] and x['scope']=='test' and all(not y['token'] for y in x['sites']) for x in settings['bases'])
tool=Path(sys.executable).parent/('v8unpack.exe' if sys.platform=='win32' else 'v8unpack')
with TemporaryDirectory() as tmp:
    path=Path(tmp)
    out=path/'SoloRetail.epf'
    for mode,x,y in [('-B',src,out),('-E',out,path/'verify')]:
        subprocess.run([tool,mode,x,y,'--processes','1'],check=True,cwd=path)
    unpack=path/'verify'
    assert content(unpack/module)==code
    assert {x.name for x in unpack.iterdir()}=={module,meta}
    doc=json.loads(content(unpack/meta))
    assert doc['header']==json.loads(content(src/meta))['header']
    assert doc['name']=='СолоПриемка'
    (base/out.name).write_bytes(out.read_bytes())
    print('BSL parse and EPF round trip OK',hashlib.sha256(out.read_bytes()).hexdigest())
with zipfile.ZipFile(base/'SoloRetail-Windows.zip','w',zipfile.ZIP_DEFLATED) as z:
    for name in ['SoloRetail.epf','settings.example.json','README.md','src/'+module,'src/'+meta,'build.py','NOTICE.txt']:
        z.write(base/name,name)
    assert z.testzip() is None
