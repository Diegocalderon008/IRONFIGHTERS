#include <stdio.h>
#include <stdlib.h>
#include <math.h>
#include <string.h>
typedef struct{float x,y,z;}v3;
static v3 sub(v3 a,v3 b){return (v3){a.x-b.x,a.y-b.y,a.z-b.z};}
static float dot(v3 a,v3 b){return a.x*b.x+a.y*b.y+a.z*b.z;}
static v3 cross(v3 a,v3 b){return (v3){a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x};}
static v3 nrm(v3 a){float l=sqrtf(dot(a,a))+1e-9f;return (v3){a.x/l,a.y/l,a.z/l};}
int main(int argc,char**argv){
  /* in: nv nf W H  eye(3) target(3) fov ; V[nv*3] N[nv*3] C[nv*4] (rgb, metal) E[nv] (emis) F[nf*3] */
  FILE*f=fopen(argv[1],"rb"); int nv,nf,W,H; float eye[3],tg[3],fov;
  fread(&nv,4,1,f);fread(&nf,4,1,f);fread(&W,4,1,f);fread(&H,4,1,f);fread(eye,4,3,f);fread(tg,4,3,f);fread(&fov,4,1,f);
  float*V=malloc(nv*12),*N=malloc(nv*12),*C=malloc(nv*16),*E=malloc(nv*4); int*F=malloc(nf*12);
  fread(V,4,nv*3,f);fread(N,4,nv*3,f);fread(C,4,nv*4,f);fread(E,4,nv,f);fread(F,4,nf*3,f);
  float*UV=malloc(nv*8),*TX=malloc(nv*4); int TW=0,TH=0; float*TEX=0;
  if(fread(UV,4,nv*2,f)==(size_t)nv*2){fread(TX,4,nv,f);fread(&TW,4,1,f);fread(&TH,4,1,f);TEX=malloc((size_t)TW*TH*12);fread(TEX,4,(size_t)TW*TH*3,f);} else {for(int i=0;i<nv;i++)TX[i]=0;}
  fclose(f);
  v3 e={eye[0],eye[1],eye[2]},t={tg[0],tg[1],tg[2]};
  v3 fw=nrm(sub(t,e)),rt=nrm(cross(fw,(v3){0,1,0})),up=cross(rt,fw);
  float fl=0.5f*H/tanf(fov*0.5f*3.14159f/180.f);
  float*sx=malloc(nv*4),*sy=malloc(nv*4),*sz=malloc(nv*4);
  for(int i=0;i<nv;i++){v3 p=sub((v3){V[3*i],V[3*i+1],V[3*i+2]},e);float z=dot(p,fw);sz[i]=z;sx[i]=W*0.5f+fl*dot(p,rt)/z;sy[i]=H*0.5f-fl*dot(p,up)/z;}
  float*zb=malloc(W*H*4);float*img=calloc(W*H*3,4);
  for(int i=0;i<W*H;i++){zb[i]=1e9f;}
  for(int y=0;y<H;y++)for(int x=0;x<W;x++){float g=0.16f+0.10f*(float)y/H;img[3*(y*W+x)]=g*0.9f;img[3*(y*W+x)+1]=g*0.95f;img[3*(y*W+x)+2]=g*1.05f;}
  v3 L1=nrm((v3){-0.5f,0.8f,0.6f}),L2=nrm((v3){0.7f,0.3f,0.4f}),L3=nrm((v3){0.2f,0.5f,-0.9f});
  for(int k=0;k<nf;k++){
    int a=F[3*k],b=F[3*k+1],c=F[3*k+2]; if(sz[a]<0.05f||sz[b]<0.05f||sz[c]<0.05f)continue;
    float x0=sx[a],y0=sy[a],x1=sx[b],y1=sy[b],x2=sx[c],y2=sy[c];
    float area=(x1-x0)*(y2-y0)-(x2-x0)*(y1-y0); if(fabsf(area)<1e-9f)continue;
    int minx=(int)fmaxf(0,floorf(fminf(x0,fminf(x1,x2)))),maxx=(int)fminf(W-1,ceilf(fmaxf(x0,fmaxf(x1,x2))));
    int miny=(int)fmaxf(0,floorf(fminf(y0,fminf(y1,y2)))),maxy=(int)fminf(H-1,ceilf(fmaxf(y0,fmaxf(y1,y2))));
    for(int y=miny;y<=maxy;y++)for(int x=minx;x<=maxx;x++){
      float px=x+0.5f,py=y+0.5f;
      float w0=((x1-px)*(y2-py)-(x2-px)*(y1-py))/area,w1=((x2-px)*(y0-py)-(x0-px)*(y2-py))/area,w2=1-w0-w1;
      if(w0<0||w1<0||w2<0)continue;
      float iz=w0/sz[a]+w1/sz[b]+w2/sz[c]; float z=1.f/iz; int id=y*W+x; if(z>=zb[id])continue; zb[id]=z;
      float q0=w0/sz[a]*z,q1=w1/sz[b]*z,q2=w2/sz[c]*z;
      v3 n=nrm((v3){q0*N[3*a]+q1*N[3*b]+q2*N[3*c],q0*N[3*a+1]+q1*N[3*b+1]+q2*N[3*c+1],q0*N[3*a+2]+q1*N[3*b+2]+q2*N[3*c+2]});
      v3 P={q0*V[3*a]+q1*V[3*b]+q2*V[3*c],q0*V[3*a+1]+q1*V[3*b+1]+q2*V[3*c+1],q0*V[3*a+2]+q1*V[3*b+2]+q2*V[3*c+2]};
      v3 vd=nrm(sub(e,P)); if(dot(n,vd)<0){n=(v3){-n.x,-n.y,-n.z};}
      float r=q0*C[4*a]+q1*C[4*b]+q2*C[4*c],g=q0*C[4*a+1]+q1*C[4*b+1]+q2*C[4*c+1],bl=q0*C[4*a+2]+q1*C[4*b+2]+q2*C[4*c+2],met=q0*C[4*a+3]+q1*C[4*b+3]+q2*C[4*c+3];
      float em=q0*E[a]+q1*E[b]+q2*E[c];
      if(TEX && TX[a]>0.5f){float u=q0*UV[2*a]+q1*UV[2*b]+q2*UV[2*c],vv=q0*UV[2*a+1]+q1*UV[2*b+1]+q2*UV[2*c+1];
        u=u-floorf(u);vv=vv-floorf(vv);int tx=(int)(u*TW)%TW,ty=(int)((1-vv)*TH)%TH;float*px=TEX+3*((size_t)ty*TW+tx);r=px[0];g=px[1];bl=px[2];}
      float d1=fmaxf(0,dot(n,L1)),d2=fmaxf(0,dot(n,L2)),d3=fmaxf(0,dot(n,L3));
      v3 h1=nrm((v3){L1.x+vd.x,L1.y+vd.y,L1.z+vd.z}),h3=nrm((v3){L3.x+vd.x,L3.y+vd.y,L3.z+vd.z});
      float sp=powf(fmaxf(0,dot(n,h1)),20+60*met)*(0.25f+1.1f*met)+powf(fmaxf(0,dot(n,h3)),30)*0.5f*met;
      float rim=powf(1-fmaxf(0,dot(n,vd)),3)*0.35f;
      float amb=0.18f+0.08f*n.y;
      float dif=(d1*1.0f+d2*0.35f+d3*0.45f)*(1-0.55f*met)+amb;
      float ref=met*(0.25f+0.35f*(0.5f+0.5f*n.y));
      float cr=r*(dif+ref)+sp+rim*0.6f, cg=g*(dif+ref)+sp+rim*0.65f, cb=bl*(dif+ref)+sp+rim*0.8f;
      if(em>0){cr=r*(0.6f+em)+0.2f*em;cg=g*(0.6f+em)+0.2f*em;cb=bl*(0.6f+em)+0.2f*em;}
      img[3*id]=cr;img[3*id+1]=cg;img[3*id+2]=cb;
    }
  }
  /* contorno sutil por discontinuidad de profundidad */
  unsigned char*out=malloc(W*H*3);
  for(int y=0;y<H;y++)for(int x=0;x<W;x++){int id=y*W+x;float k=1;
    if(x>0&&y>0&&x<W-1&&y<H-1&&zb[id]<1e8f){float dz=fabsf(zb[id]-zb[id-1])+fabsf(zb[id]-zb[id+1])+fabsf(zb[id]-zb[id-W])+fabsf(zb[id]-zb[id+W]);if(dz>0.06f*zb[id]*0.1f)k=0.55f;}
    for(int ch=0;ch<3;ch++){float v=img[3*id+ch]*k;v=v/(1+v*0.35f);v=powf(fmaxf(v,0),1/1.6f);out[3*id+ch]=(unsigned char)fminf(255,v*255);}}
  FILE*o=fopen(argv[2],"wb");fprintf(o,"P6\n%d %d\n255\n",W,H);fwrite(out,1,W*H*3,o);fclose(o);return 0;}
