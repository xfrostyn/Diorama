#version 420 core
uniform vec4 Color;
uniform int maskID;
uniform bool useRGB;
in vec3 cameraPoint;
in vec3 tint;
in vec2 texCoord;
uniform sampler2D image626;
uniform bool textured626;
out vec4 FragColor;
void main(){
    vec4 tex=textured626?texture(image626,texCoord):vec4(1.);
    if(tex.a<=.004)discard;
    if(maskID!=0){
        FragColor=vec4(float(maskID & 255),float((maskID>>8)&255),float((maskID>>16)&255),255.)/255.;
        return;
    }
    vec3 normal=normalize(cross(dFdx(cameraPoint),dFdy(cameraPoint)));
    if(normal.z<0)normal=-normal;
    float light=.48+.59*max(dot(normal,normalize(vec3(-.45,.8,.52))),0.);
    vec3 base=useRGB?tint:Color.rgb;
    base=mix(base*tex.rgb,vec3(1.,.65,.12),Color.a);
    FragColor=vec4(base*light+vec3(.09)*pow(1.-abs(normal.z),3.),tex.a);
}
