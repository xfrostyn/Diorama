#version 420 core

layout (location = 0) in vec3 aPosition;
layout (location = 1) in vec3 aNormal;
layout (location = 2) in vec4 aColor;
layout (location = 3) in vec3 aTangent;
layout (location = 4) in vec4 aColor2;
layout (location = 5) in vec4 aUv1;
layout (location = 6) in vec4 aDiffuse;
layout (location = 7) in vec4 aUv2;
layout (location = 12) in vec3 lightDirSet;

out vec3 FragPos;
out vec3 Normal;
out vec3 outTangent;
out vec3 outBitangent;
out vec4 outColor;
out vec4 outColor2;
out vec4 outDiffuse;
out vec3 outLightDir;
out vec2 uvSets[4];

uniform mat4 model;
uniform mat4 view;
uniform mat4 projection;

uniform int diffuse0_uvset;
uniform int diffuse1_uvset;
uniform int diffuse2_uvset;

uniform bool bitangent_flip;

vec3 ResolveNormalised(vec3 normalised)
{
    vec3 resolved = normalised * 2 - 1;
    return normalize(resolved * mat3(model));
}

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

    vec4 worldPos = vec4(aPosition, 1.0) * posed633;
    FragPos = worldPos.xyz;

    mat3 basis = mat3(posed633);
    mat3 normalMatrix = abs(determinant(basis)) > 1e-9 ? transpose(inverse(basis)) : mat3(1.0);
    Normal = normalize((aNormal * 2.0 - 1.0) * normalMatrix);
    outTangent = ResolveNormalised(aTangent);
    outTangent = normalize(outTangent - Normal * dot(Normal, outTangent)); // correction for imperfections
    outBitangent = normalize(cross(Normal, outTangent));
    if (bitangent_flip)
        outBitangent = -outBitangent;

    uvSets[0] = aUv1.xy;
    uvSets[1] = aUv1.zw;
    uvSets[2] = aUv2.xy;
    uvSets[3] = aUv2.zw;

    outColor = aColor;
    outColor2 = aColor2;
    outDiffuse = aDiffuse;
    outLightDir = ResolveNormalised(lightDirSet);
}