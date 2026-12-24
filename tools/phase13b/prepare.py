"""Run after acquire.py. Mesh data is staged outside Unity for the editor baker."""
import json, math, random, struct
from pathlib import Path
import meshoptimizer as opt,numpy as np,trimesh,OpenEXR
from PIL import Image,ImageOps
from acquire import C
out=C.parent/'Prepared';out.mkdir(exist_ok=True)
log={}
def write(key,mats,parts):
 with (out/(key+'.bin')).open('wb') as stream:
  stream.write(struct.pack('<i',len(parts)))
  for v,f in parts:
   stream.write(struct.pack('<ii',len(v),len(f)))
   stream.write(np.asarray(v,'<f4').tobytes());stream.write(np.asarray(f,'<i4').tobytes())
 log[key]=dict(materials=mats,triangles=sum(len(f) for v,f in parts))
def reduce(v,f,budget):
 if len(f)>budget:
  src=np.ascontiguousarray(f.flatten(),np.uint32);dst=np.empty_like(src)
  pos=np.ascontiguousarray(v[:,:3],np.float32)
  n=opt.simplify(dst,src,pos,target_index_count=budget*3,target_error=.25)
  if n>budget*4:n=opt.simplify_sloppy(dst,src,pos,target_index_count=budget*3,target_error=.25)
  if n:
   used,idx=np.unique(dst[:n],return_inverse=True)
   return v[used],idx.reshape(-1,3)
 return v,f
def img(p):return Image.open(p).convert('RGB')
def material(name,d,n=None,arm=None,alpha=None,size=1024):
 def fit(x):
  x.thumbnail((size,size),Image.Resampling.LANCZOS);return x
 base=fit(img(d))
 if alpha:
  base.putalpha(Image.open(alpha).convert('L').resize(base.size))
  base.save(out/(name+'_color.png'))
 else:base.save(out/(name+'_color.jpg'),quality=93,subsampling=0)
 if n:fit(img(n)).save(out/(name+'_normal.jpg'),quality=95,subsampling=0)
 if arm:
  ao,r,m=fit(img(arm)).split()
  Image.merge('RGBA',(m,ao,Image.new('L',m.size),ImageOps.invert(r))).save(out/(name+'_mask.png'),compress_level=2)
def model(a):
 p=C/a
 scene=trimesh.load_scene(p/(a+'.gltf'),process=False)
 pieces={}
 nodes=sorted(scene.graph.nodes_geometry)
 if a.startswith(('rock_moss','fern','dry_branches')):nodes=nodes[:1]
 if a.startswith('grass'):nodes=[min(nodes,key=lambda k:abs(len(scene.geometry[scene.graph[k][1]].faces)-220))]
 if a=='pine_sapling_small':nodes=[n for n in nodes if '_c_' in n]
 for node in nodes:
  transform,k=scene.graph[node];mesh=scene.geometry[k].copy();mesh.apply_transform(transform)
  mat=mesh.visual.material.name
  if 'glass' in mat:continue
  if a.startswith('vintage'):mat=a+'_a'
  v=np.column_stack((mesh.vertices,mesh.vertex_normals,mesh.visual.uv));v[:,0]*=-1;v[:,3]*=-1
  f=mesh.faces[:,::-1]
  pieces.setdefault(mat,[]).append((v,f))
 parts=[];mats=[]
 for mat,raw in pieces.items():
  verts=[];faces=[];offset=0
  for v,f in raw:verts.append(v);faces.append(f+offset);offset+=len(v)
  v=np.vstack(verts);f=np.vstack(faces)
  prefix=mat if (p/'textures'/(mat+'_diff_1k.jpg')).exists() else a
  tex=lambda t:p/'textures'/(prefix+'_'+t+'_1k.jpg')
  alpha=p/'opacity.jpg'
  if not tex("arm").exists():
   r=img(tex("rough")).convert("L");Image.merge("RGB",(Image.new("L",r.size,255),r,Image.new("L",r.size))).save(tex("arm"),quality=96)
  material(mat,tex('diff'),tex('nor_gl'),tex('arm'),alpha if alpha.exists() and 'bark' not in mat else None)
  budget=3200 if a.startswith(('Lantern','tree_','dead_','dry_')) else 5800
  if 'twig' in mat:budget=10000
  parts.append(reduce(v,f,budget));mats.append(mat)
 write(a,mats,parts)
 write(a+'_far',mats,[reduce(v,f,max(100,len(f)//5)) for v,f in parts])
def tree(a,index):
 p=C/a;rg=random.Random(index)
 for far in (False,True):
  vs=[];fs=[]
  layers=(7 if far else 10)+index
  for i in range(layers):
   h=i/layers;count=(4 if far else 6)
   spread=rg.uniform(.7,1.2)
   for j in range(count):
    angle=2*math.pi*j/count+i*2.4+rg.uniform(-.2,.2)
    u=np.array([math.cos(angle),0,math.sin(angle)]);side=np.cross(u,[0,1,0]);up=np.array([0,1,0])
    length=(1-h*.88)**[.56,.96,.66][index]*rg.uniform(.62,1.22)*spread*(1+.19*u[0])
    for k in range(1 if far else 4):
     root=up*(h*2+rg.uniform(-.09,.09))+u*length*k*.17
     axis=u*(1-.14*k)+side*(.38 if k%2 else -.38)*min(k,1)+up*(h*.46+rg.uniform(-.25,.12)+.048*k)
     for tilt in (-.65,.65):
      width=(side+up*tilt)*length*(.26+.025*index)
      tip=root+axis*length
      start=len(vs)
      for v,uv in zip((root-width,root+width,tip+width,tip-width),[(0,0),(1,0),(1,1),(0,1)]):
       vs.append([*v,*((up+u)*.707),*uv])
      fs.extend([[start,start+1,start+2],[start,start+2,start+3]])
  write(a+('_far' if far else ''),[a],[(vs,fs)])
 box=(.29,.44,.62,.81) if index==1 else (.012,.012,.207,.44)
 def crop(k):
  x=img(p/(k+'.jpg'));return x.crop(tuple(round(i*x.width) for i in box))
 base=crop('twig_diff');alpha=crop('twig_alpha').convert('L')
 mask=np.array(alpha);mask[:,0:3]=0;mask[:,-3:]=0
 if index!=1:
  mask[int(len(mask)*.64):,:int(mask.shape[1]*.17)]=0
  mask[int(len(mask)*.86):,int(mask.shape[1]*.76):]=0
 base.putalpha(Image.fromarray(mask));base.save(out/(a+'_color.png'))
 img(p/'bark_diff.jpg').save(out/(a+'_bark_color.jpg'),quality=90)
def sky():
 chans=[]
 for a in ['qwantani_sunrise_puresky','overcast_soil_puresky','kloppenheim_06_puresky']:
  with OpenEXR.File(str(C/a/'sky.exr')) as x:
   c=next(iter(x.channels().values())).pixels[:,:,:3].astype('f')
   y=np.log1p(np.maximum(0,c[:len(c)//2].mean(axis=2)))
   lo,hi=np.percentile(y,[3,97]);chans.append(np.uint8(np.clip((y-lo)/(hi-lo),0,1)*255))
 Image.fromarray(np.stack(chans,axis=2)).save(out/'SkyDensity.png')
if __name__=='__main__':
 for x in json.load(open('LIGHTHOUSE_FREE_ASSET_MANIFEST.json')):
  if x['status']!='verified':continue
  a=x['id'];p=C/a;print(a,flush=True)
  if (p/(a+'.gltf')).exists():model(a)
  elif (p/'twig_alpha.jpg').exists():tree(a,['pine_tree_01','fir_tree_01','pine_sapling_medium'].index(a))
  elif (p/'Diffuse.jpg').exists():material(a,p/'Diffuse.jpg',p/'nor_gl.jpg',p/'arm.jpg',size=2048 if a in ('rocky_trail','rustic_stone_wall','wood_planks_grey','forest_ground_04') else 1024)
  elif a=='Metal063':
   get=lambda k:next(p.glob('*_'+k+'.jpg'))
   m=img(get('Metalness')).convert('L');r=img(get('Roughness')).convert('L')
   Image.merge('RGB',(Image.new('L',m.size,255),r,m)).save(p/'arm.png')
   material(a,get('Color'),get('NormalGL'),p/'arm.png')
 sky()
 (out/'counts.json').write_text(json.dumps(log,indent=2))
 (out/'meshes.txt').write_text('\n'.join(k+' '+','.join(v['materials']) for k,v in log.items()))
