# The grey of the town: takes the colour out of the surfaces that carry it, and keeps it in what is warm, alive or in use.
import sys,os,shutil,glob
import site; sys.path.append(site.getusersitepackages())
from PIL import Image,ImageEnhance
from concurrent.futures import ThreadPoolExecutor
a,b=sys.argv[1:3]; os.makedirs(b,exist_ok=True)
SAT=dict(rough_plaster_broken=(.16,1.02),rock_face_03=(.18,1.0),rock_face_01=(.25,1.),rock_face_02=(.25,1.),drone_rock_02=(.22,1.),mountainside=(.25,1.),lichen_rock=(.22,1.75),wood_table_worn=(.55,1.15),wood_shutter=(.30,.9),wood_peeling_paint_weathered=(.5,1.1),weathered_planks=(.5,1.1),weathered_brown_planks=(.4,1.),worn_corrugated_iron=(.55,1.05),grey_plaster=(.45,1.),grey_plaster_02=(.45,1.),castle_wall_slates=(.35,.95),mossy_stone_wall=(.4,1.1),rock_wall_08=(.6,1.),blue_plaster_weathered=(.45,1.),rough_pine_door=(.5,.9),painted_plaster_wall=(.3,1.),fabric_pattern_07=(.42,.85),painted_wooden_cabinet_02=(.55,.95),planter_pot_clay=(.7,.9),small_lpg_tank=(.6,.9),green_rough_planks=(.4,1.),roof_slates_02=(.4,1.),roof_slates_03=(.4,1.))
def one(p):
    n=os.path.basename(p); k=n[:-9] if '_diff.' in n else ''; q=b+'/'+n
    if k in SAT: im=Image.open(p).convert('RGB'); im=ImageEnhance.Color(im).enhance(SAT[k][0]); ImageEnhance.Brightness(im).enhance(SAT[k][1]).save(q,quality=92)
    elif not os.path.exists(q) or os.path.getsize(q)!=os.path.getsize(p): shutil.copyfile(p,q)
F=glob.glob(a+'/*.*'); list(ThreadPoolExecutor(8).map(one,F)); print(len(F),'textures;', [k for k in SAT if not os.path.exists(f'{b}/{k}_diff.jpg')],'missing')
