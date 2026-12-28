static const char* ger_hlsl[] = {
R"HLSL(#ifndef MI1
#define MI1 .006
#endif
#ifndef MI2
#define MI2 .1
#endif
#ifndef RP
#define RP .3
#endif
#ifndef PV
#define PV 3
#endif
#ifndef PM
#define PM .5
#endif
#ifndef ITS
#define ITS 5
#endif
#ifndef COLS
#define COLS 40
#endif
#ifndef LEVE
#define LEVE 0
#endif
#ifndef CIMG
#define CIMG 0x3f00f
#endif
#ifndef CANDS
#define CANDS 0x3f00f
#endif
#ifndef ASP
#define ASP 1.7777778
#endif
#ifndef PASSOS
#define PASSOS 4
#endif
#ifndef FORA
#define FORA .045
#endif
#ifndef P1
#define P1 .035
#endif
#ifndef P2
#define P2 .10
#endif
#ifndef P3
#define P3 .01
#endif
// Gerador proprio: procura o movimento na imagem em varias escalas e monta o quadro do meio.
cbuffer C:register(b0){ float2 Tam; float2 TamPai; float Ancora; float Primeiro; float Lam; float Fase; float4 z[2]; };
#ifndef TIRA
SamplerState S:register(s0);
Texture2D<float4> A:register(t0); Texture2D<float4> B:register(t1); Texture2D<float2> L:register(t2); Texture2D<float4> Pai:register(t3); Texture2D<float4> FM:register(t4); Texture2D<float4> FA:register(t5); Texture2D<float4> FB:register(t6);
Texture2D<float4> K:register(t7);
RWTexture2D<float2> OL:register(u0); RWTexture2D<float4> OF:register(u1);
#ifndef MOLE
#define MOLE .006
#endif
#ifndef PC
#define PC .004
#endif
// movimento da camera inteira, em fracao da largura, no ponto q (-1..1)
float2 cam(float2 q){ float4 a=K.Load(int3(0,0,0)),b=K.Load(int3(1,0,0)); return float2(a.x+a.y*q.x+a.z*q.y+b.z*q.x*q.x+b.w*q.x*q.y,a.w+b.x*q.x+b.y*q.y+b.z*q.x*q.y+b.w*q.y*q.y); }
float2 camA(float2 u,float an){ float2 v=cam(u*2-1); [unroll]for(int i=0;i<2;i++) v=cam((u+v*float2(1,ASP)*(.5-an))*2-1); return v; }
#ifdef CAMERA
[numthreads(1,1,1)] void main(){ int2 g=int2(TamPai); float x[8]; int i,j,k; for(i=0;i<8;i++)x[i]=0; float sg=1e3;
 [loop]for(int it=0;it<7;it++){ float M[72]; [loop]for(i=0;i<72;i++)M[i]=0; float sw=0,se=0;
  [loop]for(int y=1;y<g.y-1;y+=2)[loop]for(int X=1;X<g.x-1;X+=2){ float4 f=Pai[int2(X,y)]; float2 q=(float2(X,y)+.5)/TamPai*2-1; float2 v=f.xy/Tam.x; 
   float2 e=float2(x[0]+x[1]*q.x+x[2]*q.y+x[6]*q.x*q.x+x[7]*q.x*q.y,x[3]+x[4]*q.x+x[5]*q.y+x[6]*q.x*q.y+x[7]*q.y*q.y)-v; float ee=length(e); float w=(it==0?1:1/(1+pow(ee/sg,4)))/(f.z+.01); sw+=w; se+=w*min(ee,.05);
   float a[9]={1,q.x,q.y,0,0,0,q.x*q.x,q.x*q.y,v.x}; float b[9]={0,0,0,1,q.x,q.y,q.x*q.y,q.y*q.y,v.y}; [loop]for(i=0;i<8;i++)[loop]for(j=0;j<9;j++)M[i*9+j]+=w*(a[i]*a[j]+b[i]*b[j]); }
  [loop]for(i=0;i<8;i++)M[i*10]+=sw*1e-4; sg=max(se/max(sw,1e-6)*1.2,.0006);
  [loop]for(k=0;k<8;k++){ float p=1/M[k*10]; [loop]for(j=k;j<9;j++)M[k*9+j]*=p; [loop]for(i=0;i<8;i++)if(i!=k){ float f=M[i*9+k]; [loop]for(j=k;j<9;j++)M[i*9+j]-=f*M[k*9+j]; } } [loop]for(i=0;i<8;i++)x[i]=M[i*9+8]; }
 OF[uint2(0,0)]=float4(x[0],x[1],x[2],x[3]); OF[uint2(1,0)]=float4(x[4],x[5],x[6],x[7]); }
#endif
#ifdef LUMA
[numthreads(8,8,1)] void main(uint3 I:SV_DispatchThreadID){ float2 u=(I.xy+.5)/Tam; float3 k=float3(.299,.587,.114); float2 e=.25/Tam,s=0; [unroll]for(int i=0;i<4;i++){ float2 w=u+(float2(i&1,i>>1)*2-1)*e; s+=float2(dot(A.SampleLevel(S,w,0).rgb,k),dot(B.SampleLevel(S,w,0).rgb,k)); } OL[I.xy]=s*.25; }
#endif
#ifdef DESCE
[numthreads(8,8,1)] void main(uint3 I:SV_DispatchThreadID){ float2 u=(I.xy+.5)/Tam,e=.5/Tam; OL[I.xy]=.25*(L.SampleLevel(S,u+e,0)+L.SampleLevel(S,u-e,0)+L.SampleLevel(S,u+float2(e.x,-e.y),0)+L.SampleLevel(S,u+float2(-e.x,e.y),0)); }
#endif
#ifdef FLUXO
// v = movimento de A ate B em pixels desta escala. Ancora 0 = grade em A, .5 = no meio, 1 = em B
static float2 iT; static float2 C0;
#define R 3
float custo(float2 v,float2 base){ float s=0; float2 a=(C0-v*Ancora)*iT,b=(C0+v*(1-Ancora))*iT; [unroll]for(int y=-R;y<=R;y+=2)[unroll]for(int x=-R;x<=R;x+=2){ float2 o=float2(x,y)*iT; s+=min(abs(L.SampleLevel(S,a+o,0).x-L.SampleLevel(S,b+o,0).y),.25); }
 float2 fo=step(0,a)*step(a,1)*step(0,b)*step(b,1); s/=16; if(fo.x*fo.y<.5)s=FORA; return s+Lam*min(length(v-base),8)+Lam*.02*length(v); }
[numthreads(8,8,1)] void main(uint3 I:SV_DispatchThreadID){ iT=1/Tam; C0=I.xy*2+1; float2 bv=0,ba=0; float bc=1e9;
 if(Primeiro>.5){ [loop]for(int y=-6;y<=6;y++)[loop]for(int x=-10;x<=10;x++){ float c=custo(float2(x,y),0); if(c<bc){bc=c;bv=float2(x,y);} } }
 else { int2 g=int2(TamPai); int2 p=int2(floor(I.xy*.5)); int2 q=int2(I.xy&1)*2-1; ba=Pai[clamp(p,0,g-1)].xy*2; bv=ba; bc=custo(ba,ba);
  int2 of[8]={int2(q.x,0),int2(0,q.y),q,int2(-q.x,0),int2(0,-q.y),q*2,int2(q.x*2,0),int2(0,q.y*2)};
  [loop]for(int i=0;i<8;i++){ float2 v=Pai[clamp(p+of[i],0,g-1)].xy*2; float c=custo(v,v)+Lam*.5; if(c<bc){bc=c;bv=v;ba=v;} } { float c=custo(0,0)+Lam*.5; if(c<bc){bc=c;bv=0;ba=0;} } if(Fase>.5){ float2 v=camA(C0*iT,Ancora)*Tam.x; float c=custo(v,v)+Lam*.5; if(c<bc){bc=c;bv=v;ba=v;} } }
 float st=1; [loop]for(int k=0;k<PASSOS;k++){ float2 m=bv; [loop]for(int i=0;i<8;i++){ float a=i*.7853982; float2 d=round(float2(cos(a),sin(a))*1.01)*st; float c=custo(m+d,ba); if(c<bc){bc=c;bv=m+d;} } if(all(m==bv)||k>0)st*=.5; }
 OF[I.xy]=float4(bv,bc,0); }
#endif
#ifdef MEDIANA
[numthreads(8,8,1)] void main(uint3 I:SV_DispatchThreadID){ int2 g=int2(Tam); float4 v[9]; int n=0; [unroll]for(int y=-1;y<=1;y++)[unroll]for(int x=-1;x<=1;x++)v[n++]=Pai[clamp(int2(I.xy)+int2(x,y),0,g-1)]; float bm=1e9; float4 r=v[4]; [unroll]for(int i=0;i<9;i++){ float s=0; [unroll]for(int j=0;j<9;j++)s+=length(v[i].xy-v[j].xy)*(1/(v[j].z*20+.2)); if(s<bm){bm=s;r=v[i];} } OF[I.xy]=r; }
#endif
#ifdef MONTA
#ifndef NIT
#define NIT 1.0
#endif
// leitura cubica (Catmull-Rom) em 5 leituras: devolve o detalhe que a leitura comum amacia
float3 fina(Texture2D<float4> T,float2 u){ float2 p=u*Tam,c=floor(p-.5)+.5,f=p-c; float2 w0=f*(-.5+f*(1-.5*f)),w1=1+f*f*(-2.5+1.5*f),w2=f*(.5+f*(2-1.5*f)),w3=f*f*(-.5+.5*f),w=w1+w2; float2 m=(c+w2/w)/Tam,a=(c-1)/Tam,z=(c+2)/Tam;
 float4 s=float4(T.SampleLevel(S,m,0).rgb,1)*(w.x*w.y)+float4(T.SampleLevel(S,float2(m.x,a.y),0).rgb,1)*(w.x*w0.y)+float4(T.SampleLevel(S,float2(a.x,m.y),0).rgb,1)*(w0.x*w.y)+float4(T.SampleLevel(S,float2(z.x,m.y),0).rgb,1)*(w3.x*w.y)+float4(T.SampleLevel(S,float2(m.x,z.y),0).rgb,1)*(w.x*w3.y); return s.rgb/s.w; }
// Tam = quadro inteiro, TamPai = grade de movimento, Fase = momento do quadro novo entre A (0) e B (1)
[numthreads(8,8,1)] void main(uint3 I:SV_DispatchThreadID){ float2 p=I.xy+.5,iT=1/Tam; float esc=Tam.x/TamPai.x*.5; float2 gp=p*TamPai/Tam; int2 g0=int2(floor(gp-.5)); int2 gm=int2(TamPai)-1; float2 Tb=float2(Ancora,Primeiro); int ra=max(1,(int)round(TamPai.x*4/Tam.x)),rb=max(1,(int)round(Tb.x*8/Tam.x)); float esA=Tam.x/Tb.x*.5; int2 ga=int2(floor(p*Tb/Tam-.5)),gma=int2(Tb)-1;
 float bc=1e9; float3 br=0; float2 bv=0; float4 sr=0;
 float3 a0=A.Load(int3(I.xy,0)).rgb; float dz=0,ct=0; [unroll]for(int k0=0;k0<5;k0++){ int2 o=k0==0?int2(0,0):k0==1?int2(1,0):k0==2?int2(-1,0):k0==3?int2(0,1):int2(0,-1); int3 q=int3(clamp(int2(I.xy)+o,0,int2(Tam)-1),0); float3 qa=A.Load(q).rgb; dz=max(dz,dot(abs(qa-B.Load(q).rgb),.3333)); ct=max(ct,dot(abs(qa-a0),.3333)); }
 [loop]for(int i=0;i<21;i++){ if(!(((LEVE?CANDS:CIMG)>>i)&1)) continue; float2 v; if(i<4) v=FM[clamp(g0+int2(i&1,i>>1)*(ra>1?2:1)-(ra>1?1:0)+(ra>1&&i==0?1:0),0,gm)].xy*esc; else if(i<8){ int2 o=int2((i&1)*2-1,((i>>1)&1)*2-1)*3; v=FM[clamp(g0+o*ra,0,gm)].xy*esc; } else if(i<12){ int2 o=int2(i&1,(i>>1)&1)*5-2; v=FA[clamp(ga+o*rb,0,gma)].xy*esA; } else if(i<16){ int2 o=int2(i&1,(i>>1)&1)*5-2; v=FB[clamp(ga+o*rb,0,gma)].xy*esA; } else if(i==16) v=0; else if(i==17){ v=cam(p*iT*2-1); [unroll]for(int s=0;s<2;s++) v=cam((p*iT+v*float2(1,ASP)*(.5-Fase))*2-1); v*=Tam.x; } else { float2 d=float2(TamPai)*.5-gp; int2 o=int2(normalize(d+.001)*((i-17)*(i-17)*4)); v=FM[clamp(g0+o*ra,0,gm)].xy*esc; }
  float2 a=(p-v*Fase)*iT,b=(p+v*(1-Fase))*iT; float3 ca=A.SampleLevel(S,a,0).rgb,cb=B.SampleLevel(S,b,0).rgb;
  float ea,eb; if(LEVE){ ea=length(FA[clamp(int2(a*Tam),0,int2(Tam)-1)].xy*esA-v); eb=length(FB[clamp(int2(b*Tam),0,int2(Tam)-1)].xy*esA-v); } else { ea=length(FA.SampleLevel(S,a,0).xy*esA-v); eb=length(FB.SampleLevel(S,b,0).xy*esA-v); } float fa=all(a>0&&a)HLSL",
R"HLSL(<1),fb=all(b>0&&b<1);
  float wa=fa*exp(-ea*ea*.12)+1e-4*fa+1e-6,wb=fb*exp(-eb*eb*.12)+1e-4*fb+1e-6; float df=0; [unroll]for(int k=0;k<4;k++){ float2 o=(float2(k&1,k>>1)*2-1)*1.5*iT; df+=dot(abs(A.SampleLevel(S,a+o,0).rgb-B.SampleLevel(S,b+o,0).rgb),.0833); } df=(df+dot(abs(ca-cb),.333))*.5;
  float amb=min(wa,wb),um=max(wa,wb); float c=df*lerp(.25,1,saturate(amb*1.5))+P2*(1-um)+P1*(1-amb)+(i>=4&&i<16?.004:0)+(i==16?.002:0)+(i>17?P3:0)+(i==17?PC:0);
  { float w=wa*(1-Fase)/(wa*(1-Fase)+wb*Fase); float pe=exp(-c/MOLE)+1e-9; sr+=float4(lerp(cb,ca,w),1)*pe; if(c<bc){bc=c;bv=v;} } } br=sr.rgb/sr.w;
 if(NIT>0&&ct>.012){ float2 a=(p-bv*Fase)*iT,b=(p+bv*(1-Fase))*iT; float3 ca=A.SampleLevel(S,a,0).rgb,cb=B.SampleLevel(S,b,0).rgb; float ig=saturate(1-dot(abs(ca-cb),.3333)*12); float3 d=lerp(fina(A,a)-ca,fina(B,b)-cb,Fase); br=saturate(br+d*NIT*ig); }
 if(length(bv)>1.5){ float fx=smoothstep(.06,.14,ct)*smoothstep(.03,.012,dz); br=lerp(br,a0,fx); }
 if(LEVE){ // painel do jogo: os vizinhos com contraste nao mudaram, embora a cena ande
  float2 vc=FM[I.xy].xy*esc; float vm=max(max(length(vc),length(bv)),max(length(FA[I.xy].xy*esA),length(FB[I.xy].xy*esA))); if(vm>PV){ float mi=0,ma=0; float3 b0=B.Load(int3(I.xy,0)).rgb; [unroll]for(int r=0;r<14;r++){ float an=r*2.399; int2 o=int2(round(float2(cos(an),sin(an))*(1+r*RP))); int3 q=int3(clamp(int2(I.xy)+o,0,int2(Tam)-1),0); float x=dot(A.Load(q).rgb-a0,.3333),y=dot(B.Load(q).rgb-b0,.3333); mi+=x*y>0?min(abs(x),abs(y)):0; ma+=max(abs(x),abs(y)); }
   float f=smoothstep(PM,PM+.2,mi/(ma+.12))*smoothstep(PV,PV*2,vm); br=lerp(br,lerp(a0,b0,Fase),f); } }
 OF[I.xy]=float4(br,1); }
#endif

// ---- com os dados do jogo: G = movimento (x2) e distancia de cada ponto de B. Leva cada ponto ao lugar dele no quadro novo; o mais perto ganha.
Texture2D<float4> G:register(t8); Texture2D<uint> Q:register(t9); Texture2D<float4> GA:register(t10); RWTexture2D<uint> OQ:register(u2);
// numero do ponto: 22 bits chegam ate 1440p, 4K precisa de 23
#define BI (Tam.x*Tam.y>4194303?23u:22u)
#ifdef ESPALHA
[numthreads(8,8,1)] void main(uint3 I:SV_DispatchThreadID){ float4 g; float2 q; uint fl=0; if(Ancora<.5){ g=G[I.xy]; q=I.xy-g.xy*.5*(1-Fase); } else { // pontos de A: seguem o movimento que ja tinham, menos quando B mostra que sairam dali
  g=GA[I.xy]; float2 d=I.xy+g.xy*.5; int2 e=int2(round(d)); if(all(e>=0)&&all(e<int2(Tam))&&G[e].z>g.z*1.06+.05) return; q=I.xy+g.xy*.5*Fase; fl=1u<<BI; }
 float nv=float((1u<<(31-BI))-2); uint pd=(uint)(nv*saturate((16-log2(max(g.z,.01)))/22.7))+1; uint k=(pd<<(BI+1))|fl|(I.y*(uint)Tam.x+I.x); int2 b=int2(floor(q)); float2 f=q-b;
 [unroll]for(int i=0;i<4;i++){ int2 o=int2(i&1,i>>1); float w=(o.x?f.x:1-f.x)*(o.y?f.y:1-f.y); int2 p=b+o; if(w>.12&&all(p>=0)&&all(p<int2(Tam))) InterlockedMax(OQ[p],k); } }
#endif
#ifdef COLHE
// onde nada chegou (fundo que estava escondido) vale o movimento lido na imagem
[numthreads(8,8,1)] void main(uint3 I:SV_DispatchThreadID){ uint k=Q[I.xy]; if(k){ bool da=(k>>BI)&1; k&=(1u<<BI)-1; uint W=(uint)Tam.x; uint2 o=uint2(k%W,k/W); float4 g=da?GA[o]:G[o]; OF[I.xy]=float4(g.xy,g.z,1); } else if(Fase<.001) { OF[I.xy]=float4(GA[I.xy].xyz,0); } else { float2 u=(I.xy+.5)/Tam; float4 f=Pai[int2(u*TamPai)]; OF[I.xy]=float4(f.xy*(Tam.x/TamPai.x),6e4,0); } }
#endif

// ---- so com a profundidade do jogo: D = proximidade (1/distancia, em qualquer escala). A cena parada obedece a UMA camera: 8 numeros do giro e 3 do passo,
// achados pelo movimento visto na imagem. Depois disso o movimento de cada ponto parado sai exato, com a ordem certa de quem esta na frente.
Texture2D<float> D:register(t11); Texture2D<float4> K2:register(t12);
#ifdef PASSO
// Pai = movimento visto (ancorado neste quadro), Ancora 1 = B, 0 = A. Saida: 11 numeros e a escala de D.
// 512 amostras lidas em paralelo; cada fio soma uma casa da conta de minimos quadrados.
groupshared float4 sa[512]; groupshared float2 sb[512]; groupshared float M[144]; groupshared float X[12]; groupshared float sg,md; groupshared float2 so[512];
void linha(float4 s,float d,out float a[12],out float b[12]){ float2 q=s.xy,v=s.zw,r=q+v; float a1[12]={q.x,q.y,1,0,0,0,-r.x*q.x,-r.x*q.y,d,0,-r.x*d,v.x}; float b1[12]={0,0,0,q.x,q.y,1,-r.y*q.x,-r.y*q.y,0,d,-r.y*d,v.y}; a=a1; b=b1; }
[numthreads(32,16,1)] void main(uint3 I:SV_DispatchThreadID,uint n:SV_GroupIndex){ int i,j,k; uint dw,dh; D.GetDimensions(dw,dh); { float2 u=(I.xy+.5)/float2(32,16); int2 c=int2(u*TamPai); u=(float2(c)+.5)/TamPai; float4 f=Pai[c]; sa[n]=float4((u*2-1)*float2(1,1/ASP),f.xy/Tam.x*2*(1-2*Ancora)); sb[n]=float2(D[int2(u*float2(dw,dh))],1/(f.z+.01)); } GroupMemoryBarrierWithGroupSync();
 if(n==0){ float m=0; [loop]for(i=0;i<512;i++)m+=sb[i].x; md=512/max(m,1e-7); sg=1e3; [loop]for(i=0;i<12;i++)X[i]=0; } GroupMemoryBarrierWithGroupSync();
 float a[12],b[12]; float d=min(sb[n].x*md,40); linha(sa[n],d,a,b);
 [loop]for(int it=0;it<ITS;it++){ float ea=-a[11],eb=-b[11]; [unroll]for(k=0;k<11;k++){ ea+=a[k]*X[k]; eb+=b[k]*X[k]; } float ee=length(float2(ea,eb)); float w=(it==0?1:1/(1+pow(ee/sg,4)))*sb[n].y/(1+d*.2); so[n]=float2(w,ee); GroupMemoryBarrierWithGroupSync();
  if(n<144){ uint r=n/12,c=n%12; float s=0; if(r<11&&c>=r){ [loop]for(k=0;k<512;k++){ float a2[12],b2[12]; linha(sa[k],min(sb[k].x*md,40),a2,b2); s+=so[k].x*(a2[r]*a2[c]+b2[r]*b2[c]); } } M[n]=s; } GroupMemoryBarrierWithGroupSync();
  if(n==0){ float N[132]; float sw=0,se=0; [loop]for(k=0;k<512;k++){ sw+=so[k].x; se+=so[k].x*min(so[k].y,.05); } sg=max(se/max(sw,1e-6)*1.2,.0006); [loop]for(i=0;i<11;i++)[loop]for(j=0;j<12;j++)N[i*12+j]=(j>=i?M[i*12+j]:M[j*12+i])+(i==j?sw*1e-6:0);
   [loop]for(k=0;k<11;k++){ float p=1/N[k*13]; [loop]for(j=k;j<12;j++)N[k*12+j]*=p; [loop]for(i=0;i<11;i++)if(i!=k){ float f=N[i*12+k]; [loop]for(j=k;j<12;j++)N[i*12+j]-=f*N[k*12+j]; } } [loop]for(i=0;i<11;i++)X[i]=N[i*12+11]; } GroupMemoryBarrierWithGroupSync(); }
 if(n==0){ OF[uint2(0,0)]=float4(X[0],X[1],X[2],X[3]); OF[uint2(1,0)]=float4(X[4],X[5],X[6],X[7]); OF[uint2(2,0)]=float4(X[8],X[9],X[10],md); } }
#endif
// movimento de A ate B, em pixels, do ponto parado p com proximidade d
float2 passo(float2 p,float d){ float4 a=K2.Load(int3(0,0,0)),b=K2.Load(int3(1,0,0)),c=K2.Load(int3(2,0,0)); d=min(d*c.w,40); float2 q=(p/Tam*2-1)*float2(1,Tam.y/Tam.x); float w=1+b.z*q.x+b.w*q.y+c.z*d; float2 r=(q+float2(a.x*q.x+a.y*q.y+a.z+c.x*d,a.w*q.x+b.x*q.y+b.y+c.y*d))/w; return (r-q)*.5*Tam.x*(1-2*Ancora); }
#ifndef MV1
#define MV1 1.3
#endif
#ifndef MV2
#define MV2 .002
#endif
#ifndef PAR
#define PAR .6
#endif
#ifndef VIZ
#define VIZ .12
#endif
#ifdef MOVEL
// grade: esta regiao anda sozinha? Compara, so entre vizinhos na mesma distancia, o quanto a camera explica a imagem e o quanto o movimento visto explica. Tam = quadro, TamPai = grade
[numthreads(8,8,1)] void main(uint3 I:SV_DispatchThreadID){ float2 u0=(I.xy+.5)/TamPai; float4 f=Pai[I.xy]; float e=Tam.x/TamPai.x*.5; float2 w=f.xy*e; float d0=D[int2(u0*Tam)]; float es=0,ef=0,n=0;
 [loop]for(int y=-3;y<=3;y++)[loop]for(int x=-3;x<=3;x++){ float2 u=u0+float2(x,y)/TamPai; if(any(u<0)||any(u>1)) continue; float d=D[int2(u*Tam)]; if(abs(d-d0)>VIZ*max(d,d0)) continue; float2 s=passo(u*Tam,d); float2 a=u-s*Ancora/Tam,b=u+s*(1-Ancora)/Tam; float2 c=u-w*Ancora/Tam,g=u+w*(1-Ancora)/Tam; bool fs=any(a<0)||any(a>1)||any(b<0)||any(b>1),ff=any(c<0)||any(c>1)||any(g<0)||any(g>1); if(fs||ff) continue;
  es+=min(abs(L.SampleLevel(S,a,0).x-L.SampleLevel(S,b,0).y),.2); ef+=min(abs(L.SampleLevel(S,c,0).x-L.SampleLevel(S,g,0).y),.2); n++; }
 float2 v0=passo(u0*Tam,d0); float m=n<4?0:(es/n>ef/n*MV1+MV2&&length(w-v0)>.75)?1:0; OF[I.xy]=float4(f.xy,d0,m); }
#endif
#ifndef DESC
#define DESC .02
#endif
#ifndef ZER
#define ZER .002
#endif
#ifdef CONFERE
// O jogo pode calar sobre o que se move sozinho. Onde o movimento dele nao explica a imagem e o visto na imagem explica bem melhor, vale o da imagem. Ancora 1 = pontos de B, 0 = de A
float dif(float2 x,float2 v){ float2 a=(x-v*Ancora)/Tam,b=(x+v*(1-Ancora))/Tam; if(any(a<0)||any()HLSL",
R"HLSL(b<0)||any(a>1)||any(b>1)) return 9; float s=0; [unroll]for(int i=0;i<5;i++){ float2 o=(i==0?float2(0,0):(float2(i&1,(i>>1)&1)*2-1)*2.5)/Tam; s+=dot(abs(A.SampleLevel(S,a+o,0).rgb-B.SampleLevel(S,b+o,0).rgb),.0667); } return s; }
[numthreads(8,8,1)] void main(uint3 I:SV_DispatchThreadID){ float2 x=I.xy+.5;
#ifdef PROF
 float pr=D[I.xy]; float4 g=float4(passo(x,pr)*2,min(.1/max(pr,1e-9),6e4),1);
#else
 float4 g=G[I.xy];
#endif
 float2 v=g.xy*.5; float dj=dif(x,v); OF[I.xy]=g;
#ifdef PROF
 { float d=dif(x,0); float3 c0=A.Load(int3(I.xy,0)).rgb-B.Load(int3(I.xy,0)).rgb,c1=A.SampleLevel(S,(x-v*Ancora)/Tam,0).rgb-B.SampleLevel(S,(x+v*(1-Ancora))/Tam,0).rgb; bool fx=dot(abs(c0),.3333)<MI1&&dot(abs(c1),.3333)>MI2&&length(v)>1; if(d<ZER&&d<dj*.12&&length(v)>1){ OF[I.xy]=float4(0,0,.01,1); return; } float e=Tam.x/TamPai.x*.5; int2 c=int2(x/Tam*TamPai); float n=0,m=0,bd=1e9; float2 bw=0; [loop]for(int i=0;i<25;i++){ float4 q=Pai[clamp(c+int2(i%5-2,i/5-2),0,int2(TamPai)-1)]; if(abs(q.z-pr)>VIZ*max(q.z,pr)) continue; n++; m+=q.w; if(q.w>.5){ float k=dif(x,q.xy*e)+length(float2(i%5-2,i/5-2))*.0007; if(k<bd){ bd=k; bw=q.xy*e; } } }
  if(m>n*.4&&m>0) OF[I.xy]=length(bw)<PAR&&length(v)>2?float4(0,0,.01,1):float4(bw*2,g.z,1); else if(fx) OF[I.xy]=float4(0,0,.01,1); return; }
#endif
 if(dj<DESC) return;
 float e=Tam.x/TamPai.x*.5; float bd=dj*.6-.005; { float d=dif(x,0); if(d<ZER&&d<dj*.12){ OF[I.xy]=float4(0,0,g.z,1); return; } } [loop]for(int i=0;i<9;i++){ float2 o=float2(i%3-1,i/3-1)*(i==4?0:1.5); float2 w=v; 
#ifdef JUNTO
 w=Pai.SampleLevel(S,x/Tam+o/TamPai,0).xy*e;
#else
 [unroll]for(int k=0;k<2;k++) w=Pai.SampleLevel(S,(x+w*(.5-Ancora))/Tam+o/TamPai,0).xy*e;
#endif
  float d=dif(x,w); if(d<bd){ bd=d; OF[I.xy]=float4(w*2,g.z,1); } } }
#endif
#ifdef VIRADA
// alguns jogos guardam a profundidade de cabeca para baixo: em que posicao as bordas dela batem com as da imagem?
[numthreads(1,1,1)] void main(){ uint w,h; D.GetDimensions(w,h); float4 s=0; [loop]for(int y=2;y<62;y++)[loop]for(int x=2;x<94;x++){ float2 u=(float2(x,y)+.5)/float2(96,64); float2 e=float2(.004,.007); int2 T=int2(w,h);
  float d0=D[int2((u-e)*T)],d1=D[int2((u+e)*T)],d2=D[int2((u+float2(e.x,-e.y))*T)],d3=D[int2((u+float2(-e.x,e.y))*T)]; float g=max(abs(d0-d1)/(max(d0,d1)+1e-7),abs(d2-d3)/(max(d2,d3)+1e-7)); if(g<.08) continue;
  float2 b=float2(u.x,1-u.y); float n=max(abs(L.SampleLevel(S,u-e,0).y-L.SampleLevel(S,u+e,0).y),abs(L.SampleLevel(S,u+float2(e.x,-e.y),0).y-L.SampleLevel(S,u+float2(-e.x,e.y),0).y)),v=max(abs(L.SampleLevel(S,b-e,0).y-L.SampleLevel(S,b+e,0).y),abs(L.SampleLevel(S,b+float2(e.x,-e.y),0).y-L.SampleLevel(S,b+float2(-e.x,e.y),0).y)); s+=float4(min(n,.2),min(v,.2),1,0); }
 OF[uint2(0,0)]=s; }
#endif
#endif
#ifdef TIRA
// profundidade do jogo (qualquer formato e tamanho) -> proximidade no tamanho do quadro. Primeiro = 1: o jogo guarda 1 no longe
#ifdef MUITAS
Texture2DMS<float> DJ:register(t0);
#else
Texture2D<float> DJ:register(t0);
#endif
RWTexture2D<float> OD:register(u0);
[numthreads(8,8,1)] void main(uint3 I:SV_DispatchThreadID){ if(any(I.xy>=uint2(Tam))) return; int2 p=int2((I.xy+.5)*TamPai/Tam); if(Lam>.5) p.y=int(TamPai.y)-1-p.y;
#ifdef MUITAS
 float d=DJ.Load(p,0);
#else
 float d=DJ.Load(int3(p,0));
#endif
 OD[I.xy]=Primeiro>.5?1-d:d; }
#endif
)HLSL"};
