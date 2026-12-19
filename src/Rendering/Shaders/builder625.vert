#version 420 core
layout(location=0) in vec3 aPosition;
layout(location=1) in vec3 aColour;
layout(location=2) in vec2 aUV;
out vec2 texCoord;
uniform mat4 projection;
uniform mat4 view;
out vec3 cameraPoint;
out vec3 tint;
void main(){
    vec4 p=vec4(aPosition,1.0)*view;
    cameraPoint=p.xyz;
    tint=aColour;texCoord=aUV;
    gl_Position=p*projection;
}
