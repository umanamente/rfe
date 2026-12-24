"""Writes overlay.ass: scene ids, a map grid with sector names, a clock and a small map. The camera keys repeat PromoCast.cs."""
import sys
OPEN=[(0,-60,1.6,5),(4.6,-60,1.6,5),(6.8,-39,.2,7.1),(13.8,-39,.2,7.1),(15.6,-5.5,.5,8.6),(20.5,-5.5,.5,8.6),
 (22.6,27,1.5,10.5),(27.4,39,-1,10.5),(32.4,53.5,.5,10.5),(37.4,68,-1.5,10.5),(42.6,82,.5,10.5),(44.6,82,.5,10.5)]
CUT=38
SCENES=[[(0,-57,28.2,7.8),(3.5,-53,28.2,7.8),(12.5,8,25.6,8.9),(16,14.5,25.6,8.9)],
 [(0,84.5,-3.6,9),(16,87,-4.4,7.6)],[(0,-9,-15,8.6),(8,-3,-15.5,7.6)],[(0,46,-29.6,9.6),(8,54,-29.6,9.6)],
 [(0,81,30.5,8.2),(8,90,31.5,8.2)],[(0,47.5,43.5,7.4),(6,53,38.5,9.6),(7.2,52,37,11.8),(10.4,8,7,49),(12,0,2,54.4),(17.617,0,2,56.2)]]
# overlay.py out.ass [first second] [frames per second] [last second of the grid]
FROM=float(sys.argv[2]) if len(sys.argv)>2 else 0
FPS=int(sys.argv[3]) if len(sys.argv)>3 else 30
TOP=20
def at(k,s):
    i=0
    while i<len(k)-2 and s>=k[i+1][0]: i+=1
    def slope(i,c):
        if i in(0,len(k)-1): return 0
        a=(k[i][c]-k[i-1][c])/(k[i][0]-k[i-1][0]); b=(k[i+1][c]-k[i][c])/(k[i+1][0]-k[i][0])
        return 0 if a*b<=0 else 2*a*b/(a+b)
    sp=k[i+1][0]-k[i][0]; u=min(1,max(0,(s-k[i][0])/sp)); u2=u*u; u3=u2*u
    return [(2*u3-3*u2+1)*k[i][c]+(u3-2*u2+u)*slope(i,c)*sp+(3*u2-2*u3)*k[i+1][c]+(u3-u2)*slope(i+1,c)*sp for c in(1,2,3)]
starts=[CUT]
for s in SCENES: starts.append(starts[-1]+s[-1][0])
def camera(t):
    if t<CUT: return at(OPEN,t)
    n=max(i for i in range(len(SCENES)) if t>=starts[i]-1e-6)
    return at(SCENES[n],t-starts[n])
ROOMS=[(26,'4A','Factory: furnaces'),(42,'4B','Factory: workshop'),(63,'4C','Factory: assembly'),(78,'4D','Factory: kitchen'),(999,'4E','Factory: storage')]
def scene(t,x):
    if t<5.7: return '1','Pasture: cowboy and claw'
    if t<14.7: return '2','Pasture: four machines'
    if t<21.5: return '3','Workshops: butchery, tailor, kitchen'
    if t<CUT:
        for e,i,n in ROOMS:
            if x<e: return i,n
    n=max(i for i in range(len(SCENES)) if t>=starts[i]-1e-6)
    if n==0: return ('5A','Mine') if x<-15 else ('5B','Main bus and furnaces')
    return [None,('6','Storage: loading wagons'),('7','Fields and drones'),('8','Building site'),('9','Greenhouse'),('10','Laboratory') if t<101.2 else ('11','Whole map and logo')][n]
X0,Z0,S=-80,-45,5   # sector C17: row letter from the bottom, column number from the left
GRID_END=104   # the letters of the logo start here
MAP_END=101.6
def sector(c,r): return f'{chr(65+r)}{c+1}'
ZONES=[(-80,-15,-24,16,'5B8C3A','Pasture'),(-76,20,-9,36,'8A5A3A','Mine'),(-8,20,36,35,'B5651D','Smelting'),(-22,-8,9,9,'8899AA','Workshops'),
 (9,-13,100,12,'4A7FA5','Factory'),(-21,-37,13,-9,'3FA34D','Fields'),(22,-43,70,-25,'A58B4A','Site'),(73,21,99,41,'7FC34D','Greenhouse'),(39,26,69,51,'8E6BBF','Science')]
def bgr(h): return h[4:6]+h[2:4]+h[0:2]
def tc(cs):
    cs=max(0,cs-round(FROM*100))
    return f'{cs//360000}:{cs//6000%60:02d}:{cs//100%60:02d}.{cs%100:02d}'
out=['[Script Info]','ScriptType: v4.00+','PlayResX: 1920','PlayResY: 1080','ScaledBorderAndShadow: yes','YCbCr Matrix: TV.709','','[V4+ Styles]',
 'Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding',
 'Style: T,Arial,34,&H00FFFFFF,&H00FFFFFF,&H00101010,&H00000000,-1,0,0,0,100,100,0,0,1,3,0,7,0,0,0,1',
 'Style: D,Arial,20,&H00FFFFFF,&H00FFFFFF,&H00000000,&H00000000,0,0,0,0,100,100,0,0,1,0,0,7,0,0,0,1','',
 '[Events]','Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text']
def ev(layer,a,b,style,text): out.append(f'Dialogue: {layer},{tc(a)},{tc(b)},{style},,0,0,0,,{text}')
def rect(x1,y1,x2,y2): return f'm {x1:.0f} {y1:.0f} l {x2:.0f} {y1:.0f} l {x2:.0f} {y2:.0f} l {x1:.0f} {y2:.0f}'
N=round(starts[-1]*FPS); END=N*100//FPS+1
# the small map
M=2.4; mw,mh=180*M,(TOP*S)*M; mx,my=1920-mw-24,1080-mh-24
def mp(x,z):
    return mx+(x-X0)*M,my+mh-(z-Z0)*M
RIGHT=1920-mw-24
# The map moves to the left side in the loading scene, because the wagons stand in the right corner.
for t0,t1,side in ((0,starts[1],RIGHT),(starts[1],starts[2],24),(starts[2],MAP_END,RIGHT)):
    if t1<=FROM: continue
    mx=side; A,B=round(t0*100),round(t1*100)
    ev(5,A,B,'D','{\\pos(0,0)\\c&H101010&\\alpha&H50&\\p1}'+rect(mx-8,my-8,mx+mw+8,my+mh+8))
    for x1,z1,x2,z2,col,name in ZONES:
        a,b=mp(x1,z2); c,d=mp(x2,z1)
        ev(6,A,B,'D',f'{{\\pos(0,0)\\c&H{bgr(col)}&\\alpha&H30&\\p1}}'+rect(a,b,c,d))
        ev(7,A,B,'T',f'{{\\an5\\pos({(a+c)/2:.0f},{(b+d)/2:.0f})\\fs18\\bord2}}{name}')
cs=lambda f:f*100//FPS
prev=None
for f in range(round(FROM*FPS),N):
    t=f/FPS; x,z,h=camera(t); p=540/h; a,b=cs(f),cs(f+1)
    sx=lambda w:960+(w-x)*p
    sz=lambda w:540-(w-z)*p
    lines=[];hw=960/p;hh=540/p
    import math
    c0,c1=max(0,math.floor((x-hw-X0+.5)/S)),min(35,math.floor((x+hw-X0+.5)/S))
    r0,r1=max(0,math.floor((z-hh-Z0+.5)/S)),min(TOP-1,math.floor((z+hh-Z0+.5)/S))
    for c in range(c0,c1+2):
        X=sx(X0+c*S-.5); lines.append(rect(X-1,0,X+1,1080))
    for r in range(r0,r1+2):
        Y=sz(Z0+r*S-.5); lines.append(rect(0,Y-1,1920,Y+1))
    if t<GRID_END: ev(1,a,b,'D','{\\pos(0,0)\\alpha&H70&\\p1}'+' '.join(lines))
    for c in range(c0,c1+1):
        for r in range(r0,r1+1):
            X=max(sx(X0+c*S-.5),0)+8; Y=max(sz(Z0+(r+1)*S-.5),0)+5
            if X>sx(X0+(c+1)*S-.5)-60 or Y>sz(Z0+r*S-.5)-32 or X>1870 or Y>1050: continue
            if Y<120 and (X<900 or X>1560): Y=max(Y,112) if sz(Z0+r*S-.5)-32>112 else -99
            if Y<0: continue
            ev(2,a,b,'T',f'{{\\pos({X:.1f},{Y:.1f})\\fs28\\bord2.5\\alpha&H20&}}{sector(c,r)}')
    i,name=scene(t,x)
    mx=24 if starts[1]<=t+1e-6 and t<starts[2]-1e-6 else RIGHT
    x1,y1=mp(max(X0,x-hw),min(Z0+TOP*S,z+hh)); x2,y2=mp(min(100,x+hw),max(Z0,z-hh))
    if t<MAP_END: ev(8,a,b,'D','{\\pos(0,0)\\c&H00E0FF&\\p1}'+' '.join([rect(x1,y1,x2,y1+3),rect(x1,y2-3,x2,y2),rect(x1,y1,x1+3,y2),rect(x2-3,y1,x2,y2)]))
    ev(9,a,b,'T',f'{{\\an9\\pos(1896,20)\\fs54\\c&H00E0FF&}}{t:05.2f} s')
    ev(9,a,b,'T','{\\an9\\pos(1896,78)\\fs26}'+(f'track {t-3:05.2f}' if t>=3 else 'before music'))
    if (i,name)!=prev:
        if prev: ev(9,since,a,'T',f'{{\\pos(24,18)\\fs54\\c&H00E0FF&}}Scene {prev[0]}{{\\c&HFFFFFF&\\fs36}}  {prev[1]}')
        since,prev=a,(i,name)
ev(9,since,END,'T',f'{{\\pos(24,18)\\fs54\\c&H00E0FF&}}Scene {prev[0]}{{\\c&HFFFFFF&\\fs36}}  {prev[1]}')
ev(4,0,END,'D','{\\pos(0,0)\\c&H101010&\\alpha&H70&\\p1}'+rect(0,0,900,92)+' '+rect(1600,0,1920,112))
open(sys.argv[1],'w',encoding='utf-8-sig').write('\n'.join(out)+'\n')
