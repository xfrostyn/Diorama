#version 420 core
uniform sampler2D silhouettes;
uniform int selected;
out vec4 FragColor;
int at(ivec2 pos){
    if(any(lessThan(pos,ivec2(0)))||any(greaterThanEqual(pos,textureSize(silhouettes,0))))return 0;
    ivec3 v=ivec3(round(texelFetch(silhouettes,pos,0).rgb*255.));
    return v.x+(v.y<<8)+(v.z<<16);
}
void main(){
    ivec2 p=ivec2(gl_FragCoord.xy);
    int id=at(p);
    bool edge=false;
    for(int y=-2;y<=2;++y)for(int x=-2;x<=2;++x){
        if(x*x+y*y>5)continue;
        int other=at(p+ivec2(x,y));
        if(other!=0&&other!=id&&(id==0||id>other))edge=true;
    }
    if(!edge)discard;
    FragColor=vec4(.04,1.,.23,1.);
}
