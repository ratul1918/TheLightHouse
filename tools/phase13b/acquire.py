"""The LightHouse asset staging. Powered by Poly Haven and ambientCG."""
from pathlib import Path
import concurrent.futures as cf, hashlib, json, shutil, time, zipfile, requests
C=Path("Logs/13B/cache");C.mkdir(exist_ok=True,parents=True)
assets="""coast_rocks_01 rock_moss_set_01 rock_moss_set_02 pine_tree_01 fir_tree_01 pine_sapling_small pine_sapling_medium grass_medium_01 fern_02 dry_branches_medium_01 tree_stump_01 dead_tree_trunk rocky_trail forest_ground_04 stone_wall rustic_stone_wall mossy_stone_wall wood_planks_grey old_wood_floor weathered_brown_planks wood_peeling_paint_weathered grey_roof_tiles painted_wooden_cabinet painted_wooden_table painted_wooden_chair_02 vintage_cabinet_01 wooden_crate_01 wooden_crate_02 Lantern_01 qwantani_sunrise_puresky overcast_soil_puresky kloppenheim_06_puresky coastal_rocks Metal063""".split()
UA={'User-Agent':'TheLightHouseAssetPipeline/1.0'}
def fetch(url,**kw):
 headers=UA|kw.pop('extra',{})
 for n in range(4):
  try:
   r=requests.get(url,headers=headers,timeout=45,**kw)
   r.raise_for_status()
   return r
  except requests.RequestException as e:
   if n==3 or (e.response is not None and e.response.status_code in [403,404]):raise
   time.sleep(max(2**n,int(e.response.headers.get('Retry-After','0')) if e.response is not None else 0))
def meta(a):
 assert a in assets
 p=C/a;p.mkdir(exist_ok=True)
 try:
  for k in (['ambient'] if a=='Metal063' else ['info','files']):
   url='https://ambientcg.com/api/v2/full_json?id=Metal063&include=downloadData' if k=='ambient' else f'https://api.polyhaven.com/{k}/{a}'
   f=p/(k+'.json')
   if not f.exists():f.write_text(json.dumps(fetch(url).json(),indent=2))
   if k=='info':
    data=json.loads(f.read_text())
    if any(c.startswith('vault:') for c in data['categories']) or data.get('staging') or data.get('vaulted') or data['date_published']>time.time():raise ValueError('restricted or pending')
  print(a,'resolved',flush=True)
 except Exception as e:
  print(a,str(e),flush=True);return str(e)
def pool(fn,items):
 with cf.ThreadPoolExecutor(3) as ex:return list(ex.map(fn,items))
def plan(a):
 p=C/a
 if a=='Metal063':
  item=json.loads((p/'ambient.json').read_text())['foundAssets'][0]
  assert item['assetId']==a
  def walk(o):
   if isinstance(o,dict):
    if o.get('attribute')=='2K-JPG':yield o
    for v in o.values():yield from walk(v)
   elif isinstance(o,list):
    for v in o:yield from walk(v)
  z=next(walk(item))
  return {z['fileName']:dict(url=z['downloadLink'],size=z['size'])}
 f=json.loads((p/'files.json').read_text())
 t=json.loads((p/'info.json').read_text())['type']
 if t==0:return {'sky.exr':f['hdri']['2k']['exr']}
 if t==1:return {k+'.jpg':f[k]['2k']['jpg'] for k in ('Diffuse','arm','nor_gl')}
 if a in ('pine_tree_01','fir_tree_01','pine_sapling_medium'):
  return {k+'.jpg':f[k]['1k']['jpg'] for k in ('twig_alpha','twig_diff','bark_diff')}
 extra={}
 for k in ['Alpha','twig_alpha']:
  if k in f:extra['opacity.jpg']=f[k]['1k']['jpg']
 g=f['gltf']['1k']['gltf']
 return {a+'.gltf':{k:g[k] for k in ('url','size','md5')},**g['include'],**extra}
def digest(p,kind='md5'):
 with p.open('rb') as stream:return hashlib.file_digest(stream,kind).hexdigest()
def save(a,n,r):
 p=C/a/n
 if not p.resolve().is_relative_to((C/a).resolve()):raise ValueError(n)
 p.parent.mkdir(exist_ok=True,parents=True)
 tmp=p.with_suffix(p.suffix+'.part')
 def valid(x):return x.exists() and x.stat().st_size==r['size'] and ('md5' not in r or digest(x)==r['md5'])
 if not valid(p):
  if shutil.disk_usage(C).free<r['size']+1500000000:raise OSError('low disk')
  for attempt in range(3):
   try:
    off=tmp.stat().st_size if tmp.exists() else 0
    if off>=r['size']:off=0
    with fetch(r['url'],stream=True,extra={'Range':f'bytes={off}-'} if off else {}) as resp:
     with tmp.open('ab' if resp.status_code==206 and off else 'wb') as out:
      for chunk in resp.iter_content(262144):out.write(chunk)
    if not valid(tmp):tmp.unlink();raise ValueError('integrity '+n)
    tmp.replace(p);break
   except Exception:
    if attempt==2:raise
    time.sleep(2**attempt)
 if p.suffix=='.zip':
  with zipfile.ZipFile(p) as z:
   if sum(i.file_size for i in z.infolist())>300000000 or z.testzip():raise ValueError('archive')
   for file in z.namelist():
    if Path(file).name==file and file.startswith('Metal063_') and file.endswith(('Color.jpg','Metalness.jpg','NormalGL.jpg','Roughness.jpg','AmbientOcclusion.jpg')):(p.parent/file).write_bytes(z.read(file))
 return dict(path=n,url=r['url'],bytes=r['size'],sha256=digest(p,'sha256'))
def run():
 print('Powered by Poly Haven and ambientCG',flush=True)
 rows=[];budget=3000000000
 for a,err in zip(assets,pool(meta,assets)):
  row=dict(id=a,source='https://ambientcg.com/view?id=Metal063' if a=='Metal063' else 'https://polyhaven.com/a/'+a,files=[])
  rows.append(row)
  if err:row['status']=err;continue
  try:
   todo=plan(a)
   size=sum(f['size'] for f in todo.values())
   if size>budget:raise ValueError('budget')
   budget-=size;row['todo']=todo
  except Exception as e:row['status']=str(e)
 def task(row):
  if 'todo' not in row:return
  try:
   for n,r in row.pop('todo').items():
    row['files'].append(save(row['id'],n,r));print(row['id'],n,r['size'],flush=True)
   row.update(status='verified',license='CC0-1.0')
  except Exception as e:row['status']=str(e);print('ERROR',row['id'],e,flush=True)
 pool(task,rows)
 seen={}
 for row in rows:
  for f in row['files']:
   other=seen.setdefault(f['sha256'],row['id']+'/'+f['path'])
   if other!=row['id']+'/'+f['path']:f['duplicateOf']=other
 Path('LIGHTHOUSE_FREE_ASSET_MANIFEST.json').write_text(json.dumps(rows,indent=2))
if __name__=='__main__':run()
