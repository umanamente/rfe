# crop.py <list-file> <out-dir> name:start[:count[:step]] ... : central squares 380 px for the plates
import sys,re,os
from PIL import Image
from concurrent.futures import ThreadPoolExecutor
r=open(sys.argv[1]).read().strip();S={}
for l in open(r+'/../results.txt',errors='ignore'):
    m=re.search(r'Stand (\w+) from frame (\d+)',l)
    if m:S[m[1]]=int(m[2])
def one(a):
    f,o=a;Image.open(f).convert('RGB').crop((420,0,1500,1080)).resize((380,380),Image.LANCZOS).save(o,quality=95,subsampling=0)
J=[]
for a in sys.argv[3:]:
    p=a.split(':');n=p[0];s=int(p[1]);c=int(p[2]) if len(p)>2 else 112;st=int(p[3]) if len(p)>3 else 1
    os.makedirs(f'{sys.argv[2]}/{n}',exist_ok=True)
    J+=[(f'{r}/frame{S[n]+s+i*st:06d}.png',f'{sys.argv[2]}/{n}/{i:03d}.jpg') for i in range(c)]
with ThreadPoolExecutor(8) as e:list(e.map(one,J))
