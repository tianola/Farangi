import sys,os,glob,site,concurrent.futures as f
sys.path.append(site.getusersitepackages())
from PIL import Image
src,dst=sys.argv[1:3]
def save(im,path,size):
    if max(im.size)>size: im=im.resize((size,size),Image.LANCZOS)
    im.save(path,quality=90) if path.endswith('.jpg') else im.save(path,optimize=False)
def one(job):
    folder,name,size=job
    out=os.path.join(dst,'Textures'); os.makedirs(out,exist_ok=True)
    pick=lambda k:(glob.glob(f'{folder}/{name}_{k}_2k.*') or [None])[0]
    d=Image.open(pick('diff')); save(d.convert('RGBA') if d.mode in('RGBA','LA','P') else d.convert('RGB'),f'{out}/{name}_diff.'+('png' if d.mode in('RGBA','LA','P') else 'jpg'),size)
    save(Image.open(pick('nor_gl')).convert('RGB'),f'{out}/{name}_normal.jpg',size)
    arm=pick('arm')
    if arm and arm: ao,ro,me=Image.open(arm).convert('RGB').split()
    else:
        ro=Image.open(pick('rough')).convert('L'); ao=Image.new('L',ro.size,255); me=Image.new('L',ro.size,0)
    save(Image.merge('RGBA',(me,ao,Image.new('L',ro.size,0),ro.point(lambda v:255-v))),f'{out}/{name}_mask.png',min(size,1024))
    return name
jobs=[]
for d in sorted(glob.glob(f'{src}/textures/*')): jobs.append((d,os.path.basename(d),2048))
for m in sorted(glob.glob(f'{src}/models/*')):
    for p in glob.glob(f'{m}/textures/*_diff_2k.*'): jobs.append((os.path.dirname(p),os.path.basename(p).split('_diff_2k')[0],1024))
if __name__=="__main__":
    with f.ProcessPoolExecutor(4) as ex: print(len(list(ex.map(one,jobs))),"sets")
