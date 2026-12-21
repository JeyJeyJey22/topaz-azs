from pathlib import Path
from collections import Counter, defaultdict
import re,sys
source=Path(sys.argv[1]) if len(sys.argv)>1 else Path.home()/'Downloads/topaz-schema.txt'
data=source.read_text('ascii')
rows=[dict(line.strip().split(None,1) for line in block.splitlines()) for block in re.split(r'\n\s*\n',data.strip())]
assert rows[-1]['EXPORT_STATUS']=='TOPAZ_SCHEMA_COMPLETE'
groups=defaultdict(list)
for r in rows: groups[next(iter(r))].append(r)
tabs,keys,procs,trigs=[defaultdict(list) for _ in range(4)]
for g,field,store in [('TABLE_OR_VIEW','TABLE_OR_VIEW',tabs),('REL_NAME','REL_NAME',keys),('PROC_NAME','PROC_NAME',procs),('TRIG_NAME','TRIG_TABLE',trigs)]:
 for r in groups[g]:store[r[field]].append(r)
def col(t):return [r['COLUMN_NAME'] for r in tabs[t]]
if __name__=='__main__':
 print({k:len(v) for k,v in groups.items()})
 print(Counter(v[0]['OBJ_KIND'] for v in tabs.values()), Counter(r['KEY_KIND'] for r in groups['REL_NAME']),len(procs),Counter(r['DISABLED_FLAG'] for r in groups['TRIG_NAME']))
 for t in tabs:print(t,' '.join(col(t)))
 for p in procs:print(p,[(r['ARG_NAME'],r['ARG_DIRECTION']) for r in procs[p]])
