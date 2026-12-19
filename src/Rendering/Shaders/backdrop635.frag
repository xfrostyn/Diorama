#version 420 core
in vec2 uv;
out vec4 colour;
uniform sampler2D image635;
uniform vec2 crop;
uniform vec3 baseColour;
void main(){
    vec2 pos=(vec2(uv.x,1.0-uv.y)-0.5)*crop+0.5;
    vec4 tex=texture(image635,pos);
    colour=vec4(mix(baseColour,tex.rgb,tex.a),1.0);
}
