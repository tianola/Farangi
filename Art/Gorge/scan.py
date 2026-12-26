# Brings new CC0 scans into our own brush and keeps the list of where each came from.
# python scan.py <folder of downloads> <folder of game textures>
import sys,os,json,glob,hashlib,site,shutil
sys.path.append(site.getusersitepackages())
here=os.path.dirname(os.path.abspath(__file__)); src,out=sys.argv[1:3]
sys.path.insert(0,os.path.join(here,'..','Rim'))
import numpy as np,cv2
import paint

# name, relief strength, stroke length, passes, saturation, how much of the uneven light of the photograph is removed
J=[('worn_planks',14,6,2,1.15,.6)]

# The painted pictures go into git as well, so that every copy of the project can build without the scans.
kept=os.path.join(here,'textures')

def means():
    M={os.path.basename(p)[:-6]:[float(v) for v in ((cv2.imread(p)[:,:,::-1]/255.)**2.2).mean((0,1))] for p in sorted(glob.glob(out+'/*_c.png'))}
    json.dump(M,open(out+'/means.json','w'),indent=0)
    os.makedirs(kept,exist_ok=True)
    for name,*_ in J:
        for end in ('_c.png','_n.png'): shutil.copyfile(f'{out}/{name}{end}',f'{kept}/{name}{end}')
    json.dump({name:M[name] for name,*_ in J},open(kept+'/means.json','w'),indent=0)

def record():
    rows={}
    for name,*_ in J:
        files={os.path.basename(p):hashlib.md5(open(p,'rb').read()).hexdigest() for p in sorted(glob.glob(f'{src}/{name}/*_2k.*'))}
        rows[name]={'source':f'https://polyhaven.com/a/{name}','licence':'CC0 1.0 (https://polyhaven.com/license)','md5':files}
    json.dump(rows,open(os.path.join(here,'..','provenance-scans.json'),'w'),indent=1)

if __name__=='__main__':
    # paint.py reads the same two folders from the command line when it is imported.
    with paint.f.ThreadPoolExecutor(4) as ex:
        for r in ex.map(paint.one,J): print(*r)
    means(); record()
