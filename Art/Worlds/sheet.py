import sys,site; sys.path.append(site.getusersitepackages())
from PIL import Image,ImageDraw,ImageFont
s,o=sys.argv[1:]; f=lambda n,z:ImageFont.truetype('C:/Windows/Fonts/'+n,z)
W=[('cliff','1','Κάθετη πόλη','Σπίτια κρεμασμένα στον γκρεμό, τελεφερίκ, γερανοί'),('wild','2','Η φύση πήρε την πόλη','Κισσοί, δέντρα και ρυάκι μέσα στον δρόμο'),('retro','3','Το μέλλον του 1970','Σπίτια-κάψουλες, εναέριο τρένο, φάρμα σε θόλο'),('tale','4','Σκοτεινό παραμύθι','Στραβά σπίτια, ψηλόλιγνοι άνθρωποι, φεγγάρι'),('craft','5','Χειροποίητη μακέτα','Χαρτόνι, τσόχα, ξύλο και κούκλες'),('desert','6','Πόλη της ερήμου','Σπίτια από πλοία, αεροπλάνα και κοντέινερ')]
w,h,g,c=960,540,28,96; sh=Image.new('RGB',(w*2+g*3,(h+c)*3+g+70),(24,24,26)); d=ImageDraw.Draw(sh)
d.text((g,20),'Πρόχειρα στημένα σε 3D, όχι εικόνες μέσα από το παιχνίδι',font=f('segoeui.ttf',28),fill=(190,188,182))
for i,(n,k,t,u) in enumerate(W):
    im=Image.open(f'{s}/{n}-street.jpg').convert('RGB'); im.save(f'{o}/{k}-{n}.jpg',quality=90); x=g+i%2*(w+g); y=70+i//2*(h+c); sh.paste(im.resize((w,h),Image.LANCZOS),(x,y)); d.text((x,y+h+6),f'{k}. {t}',font=f('segoeuib.ttf',34),fill=(245,243,238)); d.text((x,y+h+48),u,font=f('segoeui.ttf',25),fill=(190,188,182))
sh.save(o+'/0-ola-mazi.jpg',quality=90)
