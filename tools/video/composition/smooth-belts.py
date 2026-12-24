import subprocess,sys,os
T=os.path.dirname(os.path.abspath(__file__)); old,new,out=sys.argv[1:4]
M='' # Both runs are given as full paths.
os.chdir(T)
def text(name,s): open(name,'w',encoding='utf-8').write(s); return name
F="fontfile='C\\:/Windows/Fonts/segoeuib.ttf'"
parts=[]
S=[('flow',0,240,'Free flow, normal speed'),('flow',240,320,'Same scene, 4x slow motion'),
   ('queue',0,420,'Blocked ahead: queue and return, normal speed'),('queue',420,440,'Same scene, 4x slow motion'),
   ('dense',0,240,'Dense flow, normal speed'),('dense',240,240,'Same scene, 4x slow motion')]
for i,(sc,start,n,title) in enumerate(S):
    a=['ffmpeg','-y','-v','error']
    for r in (old,new): a+=['-framerate','60','-start_number',str(start),'-i',os.path.join(M,r,'colony',sc,'frame%06d.png')]
    lab=lambda f,x,y,size:f"drawtext={F}:textfile={f}:x={x}:y={y}:fontsize={size}:fontcolor=white:box=1:boxcolor=black@0.65:boxborderw=12"
    text('a.txt','BEFORE'); text('b.txt','AFTER'); text(f't{i}.txt',title)
    g=f"[0]crop=1920:534:0:270,{lab('a.txt',24,24,40)}[p];[1]crop=1920:534:0:270,{lab('b.txt',24,24,40)}[q];[p]pad=1920:546:0:0:white[p2];[p2][q]vstack,{lab(f't{i}.txt','w-tw-24',24,30)},format=yuv420p"
    o=f'part{i}.mp4'; subprocess.run(a+['-filter_complex',g,'-frames:v',str(n),'-r','60','-c:v','libx264','-preset','medium','-crf','15',o],check=True); parts.append(o)
open('list.txt','w').write(''.join(f"file '{p}'\n" for p in parts))
subprocess.run(['ffmpeg','-y','-v','error','-f','concat','-i','list.txt','-c','copy','-movflags','+faststart',out],check=True)
print(os.path.getsize(out))
