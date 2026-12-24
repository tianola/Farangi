import sys,json,urllib.request,os
UA={'User-Agent':'asset-fetcher/1.0'}; out=sys.argv[1]
g=lambda u:urllib.request.urlopen(urllib.request.Request(u,headers=UA),timeout=40).read()
al=json.loads(g('https://api.polyhaven.com/assets?type=textures'))
print([k for k,v in al.items() if any(t in ('fabric','cloth') for t in v['categories']+v['tags'])][:60])
print([k for k in al if 'corrug' in k or 'shutter' in k or 'soil' in k or 'farm' in k or 'mud' in k][:30])
print({k:al[k].get('dimensions') for k in os.listdir(out) if k in al})
for n in sys.argv[2:]:
    f=json.loads(g('https://api.polyhaven.com/files/'+n)); os.makedirs(f'{out}/{n}',exist_ok=True)
    for a,b in(('Diffuse','diff'),('nor_gl','nor_gl'),('arm','arm')):
        if a in f: u=f[a]['2k']['jpg']['url']; open(f'{out}/{n}/{n}_{b}_2k.jpg','wb').write(g(u))
    print('GOT',n,al[n]['dimensions'])
