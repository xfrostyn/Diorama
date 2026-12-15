#include "xatlas.h"
#include <stdio.h>
#include <stdlib.h>
#ifdef _WIN32
#include <io.h>
#include <fcntl.h>
#endif
using namespace xatlas;
int main(){
#ifdef _WIN32
_setmode(_fileno(stdin),_O_BINARY);_setmode(_fileno(stdout),_O_BINARY);
#endif
SetPrint(nullptr,false);
auto a=Create();
uint32_t count;
if(fread(&count,4,1,stdin)!=1||!count||count>4096)return 1;
for(uint32_t k=0;k<count;k++){
 uint32_t n,m;
 if(fread(&n,4,1,stdin)!=1||fread(&m,4,1,stdin)!=1||!n||!m||n>65536||m>30000000||m%3)return 2;
 float *p=new float[n*3];uint16_t *idx=new uint16_t[m];
 if(fread(p,12,n,stdin)!=n||fread(idx,2,m,stdin)!=m)return 3;
 MeshDecl decl;decl.vertexCount=n;decl.vertexPositionData=p;decl.vertexPositionStride=12;decl.indexData=idx;decl.indexCount=m;
 if(AddMesh(a,decl,count)!=AddMeshError::Success)return 4;
 delete []p;delete []idx;
}
PackOptions pack;pack.padding=4;pack.resolution=2048;
Generate(a,ChartOptions(),pack);
if(a->meshCount!=count||!a->width||!a->height||a->atlasCount!=1)return 5;
float dim=float(a->width>a->height?a->width:a->height)+8;
fwrite(&a->chartCount,4,1,stdout);
for(uint32_t k=0;k<count;k++){
 auto &mesh=a->meshes[k];fwrite(&mesh.vertexCount,4,1,stdout);
 for(uint32_t i=0;i<mesh.vertexCount;i++){
 auto &v=mesh.vertexArray[i];float u=(v.uv[0]+(dim-a->width)*.5f)/dim,w=(v.uv[1]+(dim-a->height)*.5f)/dim;
 fwrite(&v.xref,4,1,stdout);fwrite(&u,4,1,stdout);fwrite(&w,4,1,stdout);}
 fwrite(mesh.indexArray,4,mesh.indexCount,stdout);
}
Destroy(a);return 0;
}
