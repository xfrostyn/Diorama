using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using Diorama.Rendering.Shaders;
namespace Diorama.Rendering;
public partial class Builder625 {
    int axis627=-1;
    Vector2 pixels627;
    float span627;
    Shader? arrows627;
    static Vector3 Unit627(int n)=>n==0?Vector3.UnitX:n==1?Vector3.UnitY:Vector3.UnitZ;
    static Vector2 Screen627(Vector3 p,Matrix4 vp,int w,int h){
        var c=new Vector4(p,1)*vp;
        if(c.W<=.001f)return new(float.NaN);
        return new((1+c.X/c.W)*w*.5f,(1-c.Y/c.W)*h*.5f);
    }
    static float Span627(Vector3 p,Matrix4 vp,Camera cam,int h)=>
        (new Vector4(p,1)*vp).W*168f/(h*cam.Projection.M22);
    int Hit627(Mark[] marks,Matrix4 vp,Camera cam,int w,int h,int x,int y){
        axis627=-1;
        int i=Array.FindIndex(marks,m=>m.Selected);
        if(i<0)return -1;
        var p=marks[i].Pos;
        span627=Span627(p,vp,cam,h);
        var a=Screen627(p,vp,w,h);
        var offset=new Vector2(x,y)-a;
        float best=12;
        for(int k=0;k<3;k++){
            var v=Screen627(p+Unit627(k)*span627,vp,w,h)-a;
            if(!(v.Length>=16))continue;
            float f=Vector2.Dot(offset,v)/v.LengthSquared;
            if(f<.12f)continue;
            float d=(offset-Math.Clamp(f,0,1)*v).Length;
            if(d<best){axis627=k;pixels627=v;best=d;}
        }
        return axis627<0?-1:i;
    }
    void Draw627(Mark[] marks,Camera cam,int w,int h){
        var m=Array.Find(marks,x=>x.Selected);
        if(m==null)return;
        var vp=Scene*cam.GetViewMatrix()*cam.Projection;
        var a=Screen627(m.Pos,vp,w,h);if(!float.IsFinite(a.X))return;
        float size=Span627(m.Pos,vp,cam,h);
        arrows627??=new Shader("editortransform.vert","editortransform.frag");
        arrows627.SetMatrix4("view",Matrix4.Identity);arrows627.SetMatrix4("projection",Matrix4.Identity);
        GL.Disable(EnableCap.DepthTest);GL.DepthMask(false);GL.BindVertexArray(vao);
        GL.DisableVertexAttribArray(1);GL.DisableVertexAttribArray(2);
        GL.BindBuffer(BufferTarget.ArrayBuffer,vbo);
        Vector3 Clip(Vector2 v)=>new(2*v.X/w-1,1-2*v.Y/h,0);
        for(int k=0;k<3;k++){
            var b=Screen627(m.Pos+Unit627(k)*size,vp,w,h);
            if(!((b-a).Length>=16))continue;
            var u=(b-a).Normalized();var side=new Vector2(-u.Y,u.X);
            void Arrow(float r,Vector4 color){
                var s=side*(2+r);var t=side*(7+r);var c=b-u*13;
                Vector3[] verts=[Clip(a-s),Clip(a+s),Clip(c+s),Clip(c+s),Clip(c-s),Clip(a-s),Clip(c-t),Clip(c+t),Clip(b+u*r)];
                if(Mode627!=EditorTransformMode.Move){
                    var cap=new List<Vector3>{Clip(a-s),Clip(a+s),Clip(c+s),Clip(c+s),Clip(c-s),Clip(a-s)};
                    int n=Mode627==EditorTransformMode.Scale?4:22;
                    Vector2 Pt(int j){
                        float angle=(j+.5f)*MathF.Tau/n;
                        return b-u*5+(u*MathF.Cos(angle)+side*MathF.Sin(angle))*((n==4?10:8)+r);
                    }
                    for(int j=0;j<n;j++)cap.AddRange([Clip(b-u*5),Clip(Pt(j)),Clip(Pt(j+1))]);
                    verts=cap.ToArray();
                }
                arrows627.SetVector4("Color",color);
                GL.BufferData(BufferTarget.ArrayBuffer,verts.Length*12,verts,BufferUsageHint.StreamDraw);
                GL.DrawArrays(PrimitiveType.Triangles,0,verts.Length);
            }
            Arrow(1.5f,new(.04f,.04f,.06f,1));
            Arrow(0,k==0?new(1,.2f,.2f,1):k==1?new(.28f,1,.25f,1):new(.2f,.55f,1,1));
        }
    }
}
