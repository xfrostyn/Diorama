#version 420 core
uniform vec4 point626;
out vec4 FragColor;
void main(){
 float r=length(gl_FragCoord.xy-point626.xy)/point626.w;
 if(r>1.)discard;
 gl_FragDepth=point626.z;
 FragColor=vec4(vec3(1.,.84,.55)*(.68*exp(-6.*r)+.14*exp(-4.*r*r)),0.);
}
