#ifndef GALAXY_SHAPE
#define GALAXY_SHAPE
float _PrevA,_PrevB; // preview sliders, zero in the film
float armAngle(float r){ return -log(max(r,.5)/1.6)*2.35*(1+.8*_PrevA); }
#endif
