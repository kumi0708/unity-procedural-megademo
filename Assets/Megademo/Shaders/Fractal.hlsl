#ifndef MD_FRACTAL
#define MD_FRACTAL
// An endless Menger lattice seen from inside its largest shaft. The light trails use the same constants, so strands settle on the shaft's walls.
#define TUNNEL_R 7.0
#define LATTICE 44.0
#define CELL_Z (LATTICE/3.)
float _Grow,_FracT;
float3 tunnelBend(float3 p){ p.x+=sin(p.z*.013)*9; p.y+=cos(p.z*.0105)*6; return p; }
float3 tunnelUnbend(float3 p){ p.x-=sin(p.z*.013)*9; p.y-=cos(p.z*.0105)*6; return p; }
// trap: x distance to the nearest lattice edge, y colour, z recursion level. lod = smallest feature worth evaluating (metres).
float fractalMap(float3 w,float lod,out float3 trap)
{
    const float H=LATTICE*.5; float3 p=tunnelUnbend(w)/H; float d=-1e3, s=1; trap=float3(1e3,0,0);
    [loop] for(int m=0;m<6;m++)
    {
        float3 a=frac(p*s*.5)*2-1; s*=3; float3 r=abs(1-3*abs(a)); float da=max(r.x,r.y), db=max(r.y,r.z), dc=max(r.z,r.x); float g=saturate(_Grow*7.5-m); float c=(min(da,min(db,dc))-1)/s-(1-g)*2/s; if(m==0) c=(min(da,min(db,dc))-1)/s;
        if(c>d){ d=c; trap.y=m; trap.z=m+floor(dot(floor(p*s/6),float3(1,3,7))); } if(m<3){ float3 q=abs(r-1); float e=min(max(q.x,q.y),min(max(q.y,q.z),max(q.z,q.x)))*H/s; trap.x=min(trap.x,e+(1-g)*2); }
        if(LATTICE/s<lod) break;
        // every generation turns a little against its parent and breathes with time; the main shaft (level 0) stays clear
        float k=.16*sin(_FracT*.31+m*1.7)*step(1,m); float cs=cos(k), sn=sin(k); p.xz=float2(p.x*cs-p.z*sn,p.x*sn+p.z*cs); if(m>=1) p+=float3(.031,.017,.023)*sin(_FracT*.21+m);
    }
    return d*H*.88;
}
float fractalMap(float3 w,out float3 trap){ return fractalMap(w,0,trap); }
#endif
