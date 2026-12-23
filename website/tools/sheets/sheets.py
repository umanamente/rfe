"""Lays a sheet over the hidden sculptures of the mod and draws it: game/Art/Scenery/Sheet*.png.

A small cloth simulation (sheet.c) drops the sheet on a body made from the outline of each sculpture.
Run it again after a sculpture changes: python tools/sheets/sheets.py <path to the mod>
It needs gcc, numpy, scipy and Pillow.
"""
import subprocess, sys, tempfile
from pathlib import Path
here = Path(__file__).parent
mod, art = Path(sys.argv[1]), here.parent.parent / 'game/Art/Scenery'
work = Path(tempfile.mkdtemp())
subprocess.run(['gcc', '-O3', '-ffast-math', str(here / 'sheet.c'), '-o', str(work / 'sheet'), '-lm'], check=True)

# How the finished cloth is drawn.
import numpy as np,sys
from PIL import Image,ImageFilter
from scipy import ndimage as nd
N=181
OY=.82
def load(f):
  r=np.fromfile(f,'u1');p=r[:3*N*N*4].view('f4').reshape(N,N,3);return p.copy(),r[3*N*N*4:].reshape(N,N)>0
def render(f,mode,W=1024,tilt=.36,under=None,scale=1.0):
  p,on=load(f);U=10
  # extend outside points smoothly by nearest valid
  idx=nd.distance_transform_edt(~on,return_distances=False,return_indices=True)
  P=p[idx[0],idx[1]]
  n=(N-1)*U+1; g=np.linspace(0,N-1,n)
  yy,xx=np.meshgrid(g,g,indexing='ij'); r=np.hypot(xx-(N-1)/2,yy-(N-1)/2)
  sm=lambda a:nd.gaussian_filter(a,.9)
  Q=np.stack([nd.zoom(sm(P[...,c]),n/N,order=3,grid_mode=False) for c in range(3)],-1)
  rad=(N-1)/2-1.5; ok=(r<=rad)
  du=np.gradient(Q,axis=1);dv=np.gradient(Q,axis=0);nn=np.cross(du,dv);nn/=np.linalg.norm(nn,axis=-1,keepdims=True)+1e-9
  # camera: looks along +y (front at -y), tilted down
  c,s=1.0,tilt
  sx=(Q[...,0]*scale+.5)*W; sy=(OY-Q[...,2]*scale*c-Q[...,1]*scale*s)*W
  view=np.array([0,-1,s])/np.hypot(1,s)
  depth=Q@view
  flip=(nn@view)<0; nn=np.where(flip[...,None],-nn,nn)
  ix=np.round(sx).astype(int);iy=np.round(sy).astype(int);m=ok&(ix>=0)&(ix<W)&(iy>=0)&(iy<W)
  order=np.argsort(depth[m]);k=(iy[m]*W+ix[m])[order]
  D=np.full(W*W,np.nan);D[k]=depth[m][order]
  NN=np.zeros((W*W,3));NN[k]=nn[m][order];RR=np.zeros(W*W);RR[k]=r[m][order]/rad
  D=D.reshape(W,W);NN=NN.reshape(W,W,3);RR=RR.reshape(W,W)
  M=np.isfinite(D);F=nd.binary_closing(np.pad(M,6),iterations=4)[6:-6,6:-6]
  if (F&~M).any():
    i=nd.distance_transform_edt(~M,return_distances=False,return_indices=True)
    D=D[i[0],i[1]];NN=NN[i[0],i[1]];RR=RR[i[0],i[1]]
  M=nd.gaussian_filter(F.astype(float),5)>.5
  i=nd.distance_transform_edt(~F,return_distances=False,return_indices=True);D=D[i[0],i[1]];NN=NN[i[0],i[1]];RR=RR[i[0],i[1]]
  D0=np.where(M,D,0)
  bl=lambda a,s:nd.gaussian_filter(np.where(M,a,0),s)/(nd.gaussian_filter(M.astype(float),s)+1e-6)
  D=np.where(M,nd.median_filter(D,7),D);NN=np.stack([nd.median_filter(NN[...,c],9) for c in range(3)],-1)
  NN=np.stack([bl(NN[...,c],2.2) for c in range(3)],-1);NN/=np.linalg.norm(NN,axis=-1,keepdims=True)+1e-9
  L=np.array([-.55,-.6,.62]);L/=np.linalg.norm(L)
  dif=np.clip(NN@L,0,1)
  ao=np.clip((bl(D,22)-D)*7,0,.45)+np.clip((bl(D,7)-D)*10,0,.3)
  v=.30+.78*dif-ao
  return M,D0,NN,v,RR
def rgba(M,D,v,mode,RR):
  W=M.shape[0]
  if mode=='toon':
    st=[(-9,(150,158,172)),(.50,(186,193,203)),(.70,(219,222,226)),(.90,(244,244,241))]
    v=nd.gaussian_filter(v,2.0);col=np.zeros(M.shape+(3,))
    for t,c in st:
      a=np.clip((v-t)/.035+.5,0,1)[...,None];col=col*(1-a)+np.array(c)*a
  else:
    t=np.clip((v-.07)/.95,0,1)[...,None];col=np.array([104,112,130])*(1-t)+np.array([254,253,248])*t
  # inner lines where cloth overlaps itself
  e=nd.maximum_filter(np.where(M,D,-9),5)-np.where(M,D,9);jump=M&(e>.05)&(e<5)
  ln=nd.gaussian_filter(jump.astype(float),1.0)[...,None]*(.8 if mode=='toon' else .35);col=col*(1-ln)+np.array([70,76,90])*ln
  hem=M&(np.abs(RR-.955)<.006)
  h=nd.gaussian_filter(hem.astype(float),.8)[...,None]*.45;col=col*(1-h)+np.array([140,146,160])*h
  O=nd.binary_dilation(M,iterations=7)
  a=nd.gaussian_filter(O.astype(float),1);im=nd.gaussian_filter(M.astype(float),1)[...,None]
  col=col*im+np.array([24,24,28])*(1-im)
  return Image.fromarray(np.dstack([col.clip(0,255),a*255]).astype('u1'),'RGBA')

# Bodies of the four sculptures.
import numpy as np,sys
from PIL import Image
from scipy import ndimage as nd
T=str(mod/'Modules/Memorials/Graphics/Textures')+'/'
BASE={'Printer':.115,'InfinityBelt':.11,'Handover':.105,'SharedPlan':.11}
for n,b in BASE.items():
  a=np.asarray(Image.open(T+n+'.png').convert('RGBA'))[...,3]>128
  ys,xs=np.where(a);bot=ys.max();cx=(xs.min()+xs.max())/2
  NX,NY,NZ=140,110,140
  # z = height above bottom, x centred on the pedestal; one voxel = 2 px
  F=nd.binary_fill_holes(a);X=(np.arange(NX)/128-.547)*256+cx;Z=bot-np.arange(NZ)*2
  yy,xx=np.meshgrid(Z,X,indexing='ij')
  s=lambda m:nd.map_coordinates(m.astype(float),[yy,xx],order=1,cval=0)>.5
  A,Fi=s(a),s(F)
  z=np.arange(NZ)/128; body=Fi&(z[:,None]>b); 
  dt=nd.distance_transform_edt(np.pad(Fi,1))[1:-1,1:-1]/128; ds=nd.distance_transform_edt(np.pad(A,1))[1:-1,1:-1]/128
  dep=np.where(A,np.sqrt(np.clip(ds,0,.08)*.22)+.015,.05)
  dep=nd.gaussian_filter(dep,1)
  Y=np.arange(NY)/128-.43
  V=body[:,None,:]&(np.abs(Y)[None,:,None]<dep[:,None,:])
  w=(xs.max()-xs.min())/2/256
  x=np.arange(NX)/128-.547
  disc=((x[None]/w)**2+(Y[:,None]/(w*.8))**2)<1
  V|=disc[None]&(z[:,None,None]<=b)
  sd=nd.distance_transform_edt(~V)-nd.distance_transform_edt(V)
  sd=nd.gaussian_filter(sd,.7)/128
  sd.astype('f4').tofile(work/(n+'.sdf'))
  top=z[np.where(V.any((1,2)))[0].max()]; print(n,cx,bot,round(w,3),round(top,3))

# The sheet at the foot of Pegasus.
import numpy as np
from scipy import ndimage as nd
NX,NY,NZ=140,110,140
x=np.arange(NX)/128-.547;y=np.arange(NY)/128-.43;z=np.arange(NZ)/128
Z,Y,X=np.meshgrid(z,y,x,indexing='ij')
V=((X/.30)**2+(Y/.24)**2<1)&(Z<.035)
# low folds around the pedestal
for k in range(9):
  a=k*2*np.pi/9+.35;cx,cy=.395*np.cos(a),.315*np.sin(a);t=a+np.pi/2+.35*(-1)**k
  u=(X-cx)*np.cos(t)+(Y-cy)*np.sin(t);v=-(X-cx)*np.sin(t)+(Y-cy)*np.cos(t)
  V|=(u/.13)**2+(v/.035)**2+(Z/(.075+.02*(k%3)))**2<1
sd=nd.distance_transform_edt(~V)-nd.distance_transform_edt(V);(nd.gaussian_filter(sd,.8)/128).astype('f4').tofile(work/'foot.sdf')
N=181;g=np.linspace(-1,1,N);xx,yy=np.meshgrid(g,g);r=np.hypot(xx,yy);t=np.arctan2(yy,xx)
R=.74;k=.80+.05*np.sin(7*t)+.04*np.sin(11*t+1)
p=np.stack([xx*R*k*1.02,yy*R*k*.86,.15+.03*np.sin(9*t)*r+.02*np.sin(17*r)],-1).astype('f4');p.tofile(work/'foot.init')

# Radius, center, pull towards the body, steps, seed, stiffness and height of the drop.
JOBS={'Printer':'.88 -.05 5 380 2 .02 .805','InfinityBelt':'.74 .02 5 380 2 .02 .602','Handover':'.74 0 5 380 2 .02 .578','SharedPlan':'.78 0 5 380 2 .02 .664','foot':'.74 0 5 260 2 .04 .3 foot.init'}
running=[subprocess.Popen(['./sheet',n+'.sdf',n+'.out',*a.split()],cwd=work) for n,a in JOBS.items()]
for n,p in zip(JOBS,running):
  if p.wait(): sys.exit(f'{n}: the simulation failed')
  M,D,NN,v,R=render(work/(n+'.out'),0,scale=.8,W=768)
  rgba(M,D,v,'soft',R).resize((512,512),Image.LANCZOS).save(art/('Sheet'+('Fallen' if n=='foot' else n)+'.png'))
