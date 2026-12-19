#version 420 core

layout (location = 0) in vec3 aPosition;

uniform mat4 model;
uniform mat4 view;
uniform mat4 projection;

layout(location=9) in vec4 ids633;
layout(location=10) in vec4 weights633;
uniform bool playing633;
uniform mat4 bones633[64];
void main()
{
    mat4 posed633=model;
    if(playing633){
        mat4 skin=mat4(0.0);
        float total=0.0;
        for(int i=0;i<4;i++){
            int joint=int(ids633[i]);
            if(joint>=0 && joint<64 && weights633[i]>0.0){
                skin+=weights633[i]*bones633[joint];
                total+=weights633[i];
            }
        }
        if(total>0.0) posed633=model*(skin/total);
    }
    gl_Position = vec4(aPosition, 1.0) * posed633 * view * projection;
}