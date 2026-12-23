#include <stdio.h>
#include <stdlib.h>
#include <math.h>
#define N 181
static float *S;int NX=140,NY=110,NZ=140;float H=1.f/128;
static float sd(float x,float y,float z){float fx=(x+.547f)/H,fy=(y+.43f)/H,fz=(z+.0f)/H;
 if(fx<0)fx=0;if(fy<0)fy=0;if(fz<0)fz=0;if(fx>NX-1.01f)fx=NX-1.01f;if(fy>NY-1.01f)fy=NY-1.01f;if(fz>NZ-1.01f)fz=NZ-1.01f;
 int a=fx,b=fy,c=fz;fx-=a;fy-=b;fz-=c;
#define V(i,j,k) S[((c+k)*NY+(b+j))*NX+(a+i)]
 return (1-fz)*((1-fy)*((1-fx)*V(0,0,0)+fx*V(1,0,0))+fy*((1-fx)*V(0,1,0)+fx*V(1,1,0)))+fz*((1-fy)*((1-fx)*V(0,0,1)+fx*V(1,0,1))+fy*((1-fx)*V(0,1,1)+fx*V(1,1,1)));}
static float p[N*N][3],q[N*N][3];static char on[N*N];
static void con(int i,int j,float L,float k){if(!on[i]||!on[j])return;float d[3];float l=0;for(int c=0;c<3;c++){d[c]=p[j][c]-p[i][c];l+=d[c]*d[c];}l=sqrtf(l)+1e-9f;float f=.5f*k*(l-L)/l;for(int c=0;c<3;c++){p[i][c]+=f*d[c];p[j][c]-=f*d[c];}}
int main(int n,char**a){/* sdf out R cx cling steps seed bend */
 float R=atof(a[3]),cx=atof(a[4]),cling=atof(a[5]);int steps=atoi(a[6]);srand(atoi(a[7]));float bend=atof(a[8]),top=atof(a[9]);
 S=malloc(4*NX*NY*NZ);FILE*f=fopen(a[1],"rb");fread(S,4,NX*NY*NZ,f);fclose(f);
 float L=2*R/(N-1),T=.012f;
 for(int j=0;j<N;j++)for(int i=0;i<N;i++){int k=j*N+i;float x=(i-(N-1)/2)*L,y=(j-(N-1)/2)*L;on[k]=x*x+y*y<=R*R;p[k][0]=x+cx;p[k][1]=y;p[k][2]=top+.03f+.01f*(rand()/(float)RAND_MAX);for(int c=0;c<3;c++)q[k][c]=p[k][c];}
 if(n>10){f=fopen(a[10],"rb");fread(p,4,3*N*N,f);fclose(f);for(int k=0;k<N*N;k++)for(int c=0;c<3;c++)q[k][c]=p[k][c];}
 float dt=.008f;
 for(int s=0;s<steps;s++){float damp=s>steps*.8?.95f:.992f;float cl=s>steps*.35?cling:0;
  for(int k=0;k<N*N;k++)if(on[k]){float ac[3]={0,0,-9.8f*.5f};
   if(cl>0){float e=.01f,x=p[k][0],y=p[k][1],z=p[k][2],d=sd(x,y,z);if(d<.2f&&d>T){float g[3]={sd(x+e,y,z)-sd(x-e,y,z),sd(x,y+e,z)-sd(x,y-e,z),sd(x,y,z+e)-sd(x,y,z-e)};float m=sqrtf(g[0]*g[0]+g[1]*g[1]+g[2]*g[2])+1e-6f;for(int c=0;c<3;c++)ac[c]-=cl*g[c]/m;}}
   for(int c=0;c<3;c++){float v=(p[k][c]-q[k][c])*damp;if(v>.02f)v=.02f;if(v<-.02f)v=-.02f;q[k][c]=p[k][c];p[k][c]+=v+ac[c]*dt*dt;}}
  for(int it=0;it<24;it++){
   for(int jj=0;jj<N;jj++)for(int ii=0;ii<N;ii++){int j=it&1?N-1-jj:jj,i=it&2?N-1-ii:ii;int k=j*N+i;
    if(i+1<N)con(k,k+1,L,1);if(j+1<N)con(k,k+N,L,1);
    if(i+1<N&&j+1<N){con(k,k+N+1,L*1.41421f,.35f);con(k+1,k+N,L*1.41421f,.35f);}
    if(bend>0&&i+3<N)con(k,k+3,3*L,bend);if(bend>0&&j+3<N)con(k,k+3*N,3*L,bend);}
   if(it%4==3)for(int k=0;k<N*N;k++)if(on[k]){float x=p[k][0],y=p[k][1],z=p[k][2],d=sd(x,y,z);
    if(d<T){float e=.008f;float g[3]={sd(x+e,y,z)-sd(x-e,y,z),sd(x,y+e,z)-sd(x,y-e,z),sd(x,y,z+e)-sd(x,y,z-e)};float m=sqrtf(g[0]*g[0]+g[1]*g[1]+g[2]*g[2])+1e-6f;
     float w=T-d;if(w>.02f)w=.02f;for(int c=0;c<3;c++)p[k][c]+=w*g[c]/m;for(int c=0;c<3;c++)q[k][c]+=.35f*(p[k][c]-q[k][c]);}
    if(p[k][2]<.006f){p[k][2]=.006f;q[k][0]+=.5f*(p[k][0]-q[k][0]);q[k][1]+=.5f*(p[k][1]-q[k][1]);}}
  }}
 f=fopen(a[2],"wb");fwrite(p,4,3*N*N,f);fwrite(on,1,N*N,f);fclose(f);}
