# Packs textures for URP: colour, normal, and metal/occlusion/smoothness in one mask. Models are read through their glTF, so every
# file carries the name of its material.
import sys,os,glob,json,site,concurrent.futures as f
sys.path.append(site.getusersitepackages())
from PIL import Image
src,dst=sys.argv[1:3]; out=dst+'/Textures'; os.makedirs(out,exist_ok=True)
def save(im,path,size):
    if max(im.size)>size: im=im.resize((size,size),Image.LANCZOS)
    im.save(path,quality=91) if path.endswith('.jpg') else im.save(path)
def mask(ao,ro,me,path,size): save(Image.merge('RGBA',(me,ao,Image.new('L',ro.size,0),ro.point(lambda v:255-v))),path,size)
def surface(d):
    n=os.path.basename(d); g=lambda k:(glob.glob(f'{d}/{n}_{k}_2k.*') or [None])[0]
    save(Image.open(g('diff')).convert('RGB'),f'{out}/{n}_diff.jpg',2048); save(Image.open(g('nor_gl')).convert('RGB'),f'{out}/{n}_normal.jpg',2048); ao,ro,me=Image.open(g('arm')).convert('RGB').split(); mask(ao,ro,me,f'{out}/{n}_mask.png',1024); return {}
def model(d):
    n=os.path.basename(d); j=json.load(open(f'{d}/{n}.gltf',encoding='utf-8')); r={}
    im=lambda t:Image.open(d+'/'+j['images'][j['textures'][t['index']]['source']]['uri'].replace('%20',' '))
    for m in j.get('materials',[]):
        k=m['name']; p=m.get('pbrMetallicRoughness',{}); cut=m.get('alphaMode','OPAQUE'); big=2048 if n in('mountainside','namaqualand_cliff_02','rock_face_01','rock_face_02','painted_wooden_cabinet_02','barrel_stove') else 1024
        r[k]=dict(model=n,alpha=cut,both=m.get('doubleSided',False),base=p.get('baseColorFactor',[1,1,1,1]),metal=p.get('metallicFactor',1),rough=p.get('roughnessFactor',1),glow=m.get('emissiveFactor',[0,0,0]),ext=list(m.get('extensions',{})))
        if 'baseColorTexture' in p: q=im(p['baseColorTexture']); a=cut!='OPAQUE' and q.mode in('RGBA','LA','P'); save(q.convert('RGBA' if a else 'RGB'),f'{out}/{k}_diff.'+('png' if a else 'jpg'),big)
        if 'normalTexture' in m: save(im(m['normalTexture']).convert('RGB'),f'{out}/{k}_normal.jpg',big)
        if 'metallicRoughnessTexture' in p:
            _,ro,me=im(p['metallicRoughnessTexture']).convert('RGB').split(); ao=im(m['occlusionTexture']).convert('RGB').split()[0].resize(ro.size) if 'occlusionTexture' in m else Image.new('L',ro.size,255); mask(ao,ro,me,f'{out}/{k}_mask.png',1024)
    return r
if __name__=='__main__':
    with f.ProcessPoolExecutor(8) as ex:
        list(ex.map(surface,glob.glob(src+'/textures/*'))); A={}
        for r in ex.map(model,glob.glob(src+'/models/*')): A.update(r)
    json.dump(A,open(dst+'/materials.json','w'),indent=1); print(len(A),'materials')
    for k,v in A.items():
        if v['alpha']!='OPAQUE' or v['ext'] or any(v['glow']): print(k,v['alpha'],v['base'],v['ext'],v['glow'])
