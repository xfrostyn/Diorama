using System.Runtime.CompilerServices;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using Diorama.Rendering.Shaders;
namespace Diorama.Rendering;
public partial class Builder625 {
    static readonly ConditionalWeakTable<Vector3[],Vector3[]> Colours=new();
    static Vector3 Palette(string key){
        uint hash=0;foreach(var c in key)hash=unchecked(hash*31+c);
        return (hash%6) switch{0=>new(.98f,.37f,.19f),1=>new(.2f,.55f,1),2=>new(1,.72f,.16f),
            3=>new(.72f,.45f,.93f),4=>new(.89f,.18f,.3f),_=>new(.25f,.76f,.72f)};
    }
    public static Vector3[]? RGB(Vector3[] mesh)=>Colours.TryGetValue(mesh,out var rgb)?rgb:null;
    public static readonly Vector3[] Pin=MakePin();
    static Vector3[] MakePin(){
        Vector3[] ring=[new(.061f,0,0),new(0,0,.061f),new(-.061f,0,0),new(0,0,-.061f)];
        var mesh=new List<Vector3>();
        for(int i=0;i<4;i++)mesh.AddRange([ring[i],ring[(i+1)%4],Vector3.UnitY*.094f,ring[i],ring[(i+1)%4],-Vector3.UnitY*.094f]);
        return mesh.ToArray();
    }
    static readonly Vector3[] Stud626=Stud();
    static Vector3[] Stud(){
        var a=new List<Vector3>();
        Vector3 V(int i,float y)=>new(.07f*MathF.Cos(i*MathF.Tau/16),y,.07f*MathF.Sin(i*MathF.Tau/16));
        for(int i=0;i<16;i++){
            var b=V(i,-.03f);var c=V(i+1,-.03f);var d=V(i,.03f);var e=V(i+1,.03f);
            a.AddRange([b,c,d,d,c,e,b,c,-.03f*Vector3.UnitY,d,e,.03f*Vector3.UnitY]);
        }
        return a.ToArray();
    }
    static readonly Vector3[] Burst626=Enumerable.Range(0,7).SelectMany(i=>Pin.Select(p=>Vector3.TransformPosition(p*new Vector3(.6f,2.2f,.6f),Matrix4.CreateRotationZ(i*1.04f)*Matrix4.CreateRotationX(i*.7f)))).ToArray();
    static readonly Vector3[] Object626=Pin.Select(v=>v*1.6f).ToArray();
    public static Vector3[] Proxy626(string kind,string key)=>kind=="Pickup"?Stud626:
        kind=="Blowup"||key.StartsWith("VFX",StringComparison.OrdinalIgnoreCase)?Burst626:Object626;
    public static Vector3 Tint626(string kind,string key)=>kind=="Pickup"?key.FirstOrDefault() switch{
        'r'=>new(1,.07f,.06f),'s'=>new(.82f,.88f,1),'g'=>new(1,.69f,.05f),_=>new(.35f,.42f,1)}:Palette(key);
    Shader? shader,edge;
    readonly Dictionary<Diorama.Core.Filetypes.TEXTURES.NuTexture,RenderTexture?> uploaded=new();
    int vao,vbo,cbo,uvbo,mask,depthBuffer,fbo,width,height;
    void Resize(int w,int h){
        if(width==w&&height==h)return;
        if(fbo==0){fbo=GL.GenFramebuffer();depthBuffer=GL.GenRenderbuffer();mask=GL.GenTexture();}
        GL.BindFramebuffer(FramebufferTarget.Framebuffer,fbo);
        GL.BindTexture(TextureTarget.Texture2D,mask);
        GL.TexImage2D(TextureTarget.Texture2D,0,PixelInternalFormat.Rgba8,w,h,0,PixelFormat.Rgba,PixelType.UnsignedByte,IntPtr.Zero);
        GL.TexParameter(TextureTarget.Texture2D,TextureParameterName.TextureMinFilter,(int)TextureMinFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D,TextureParameterName.TextureMagFilter,(int)TextureMagFilter.Nearest);
        GL.FramebufferTexture2D(FramebufferTarget.Framebuffer,FramebufferAttachment.ColorAttachment0,TextureTarget.Texture2D,mask,0);
        GL.BindRenderbuffer(RenderbufferTarget.Renderbuffer,depthBuffer);
        GL.RenderbufferStorage(RenderbufferTarget.Renderbuffer,RenderbufferStorage.DepthComponent24,w,h);
        GL.FramebufferRenderbuffer(FramebufferTarget.Framebuffer,FramebufferAttachment.DepthAttachment,RenderbufferTarget.Renderbuffer,depthBuffer);
        if(GL.CheckFramebufferStatus(FramebufferTarget.Framebuffer)!=FramebufferErrorCode.FramebufferComplete)return;
        width=w;height=h;
    }
    public void Draw(Camera cam){
        var marks=Marks;var ghost=Ghost;
        if(!Show||marks.Length==0&&ghost==null)return;
        if(shader==null){
            shader=new Shader("builder625.vert","builder625.frag");
            edge=new Shader("outlineShader.vert","gizEdge626.frag");
            vao=GL.GenVertexArray();vbo=GL.GenBuffer();cbo=GL.GenBuffer();uvbo=GL.GenBuffer();
            GL.BindVertexArray(vao);
            for(int i=0;i<2;i++){
                GL.BindBuffer(BufferTarget.ArrayBuffer,i==0?vbo:cbo);
                GL.VertexAttribPointer(i,3,VertexAttribPointerType.Float,false,12,0);
            }
            GL.EnableVertexAttribArray(0);
            GL.BindBuffer(BufferTarget.ArrayBuffer,uvbo);
            GL.VertexAttribPointer(2,2,VertexAttribPointerType.Float,false,8,0);
        }
        int[] rect=new int[4];GL.GetInteger(GetPName.Viewport,rect);
        if(rect[2]<=0||rect[3]<=0)return;
        GL.GetInteger(GetPName.DrawFramebufferBinding,out int destination);
        GL.GetInteger(GetPName.ActiveTexture,out int active);
        GL.ActiveTexture(TextureUnit.Texture0);
        GL.GetInteger(GetPName.TextureBinding2D,out int oldTex);
        bool cull=GL.IsEnabled(EnableCap.CullFace),depth=GL.IsEnabled(EnableCap.DepthTest),blend=GL.IsEnabled(EnableCap.Blend);
        GL.Disable(EnableCap.CullFace);GL.Disable(EnableCap.Blend);
        GL.Enable(EnableCap.DepthTest);GL.DepthMask(true);
        GL.BindVertexArray(vao);
        shader.Use();shader.SetMatrix4("projection",cam.Projection);
        var view=Scene*cam.GetViewMatrix();
        void Pass(bool silhouettes){
            for(int i=0;i<marks.Length+(ghost==null?0:1);i++){
                var m=i==marks.Length?ghost!:marks[i];
                var model=m.Model.Length>0?m.Model:Pin;
                var rgb=silhouettes?null:RGB(model);
                shader.SetMatrix4("view",m.Local627*Matrix4.CreateTranslation(m.Pos)*view);
                shader.SetInt("maskID",silhouettes?i+1:0);
                shader.SetBool("useRGB",rgb!=null);
                shader.SetVector4("Color",new Vector4(m.Fallback,i==marks.Length?.7f:m.Selected?.32f:0f));
                if(rgb!=null){
                    GL.BindBuffer(BufferTarget.ArrayBuffer,cbo);
                    GL.BufferData(BufferTarget.ArrayBuffer,rgb.Length*12,rgb,BufferUsageHint.StreamDraw);
                    GL.EnableVertexAttribArray(1);
                }else GL.DisableVertexAttribArray(1);
                GL.BindBuffer(BufferTarget.ArrayBuffer,vbo);
                GL.BufferData(BufferTarget.ArrayBuffer,model.Length*12,model,BufferUsageHint.StreamDraw);
                if(skins.TryGetValue(model,out var skin)){
                    GL.BindBuffer(BufferTarget.ArrayBuffer,uvbo);GL.EnableVertexAttribArray(2);
                    GL.BufferData(BufferTarget.ArrayBuffer,skin.UV.Length*8,skin.UV,BufferUsageHint.StreamDraw);
                    foreach(var b in skin.Batches){
                        RenderTexture? tex=null;
                        if(b.Image!=null&&!uploaded.TryGetValue(b.Image,out tex)){
                            try{tex=RenderTexture.FromNuTexture(b.Image);}catch(Exception e){Console.WriteLine("Preview: "+e.Message);}
                            uploaded[b.Image]=tex;
                        }
                        shader.SetBool("textured626",tex!=null);tex?.Use();
                        GL.DrawArrays(PrimitiveType.Triangles,b.First,b.Count);
                    }
                }else{
                    GL.DisableVertexAttribArray(2);shader.SetBool("textured626",false);
                    GL.DrawArrays(PrimitiveType.Triangles,0,model.Length);
                }
            }
        }
        // Only the colour pass uses the level's depth buffer.
        GL.Enable(EnableCap.Blend);GL.BlendEquation(BlendEquationMode.FuncAdd);
        GL.BlendFunc(BlendingFactor.SrcAlpha,BlendingFactor.OneMinusSrcAlpha);
        Pass(false);
        GL.Disable(EnableCap.Blend);
        Resize(rect[2],rect[3]);
        if(width==rect[2]&&height==rect[3]){
            GL.BindFramebuffer(FramebufferTarget.Framebuffer,fbo);
            GL.BindTexture(TextureTarget.Texture2D,0);GL.ClearBuffer(ClearBuffer.Color,0,new float[]{0,0,0,0});
            GL.Clear(ClearBufferMask.DepthBufferBit);Pass(true);
            GL.BindFramebuffer(FramebufferTarget.Framebuffer,destination);
            GL.DepthMask(false);GL.Disable(EnableCap.DepthTest);
            edge!.Use();edge.SetInt("silhouettes",0);
            GL.BindTexture(TextureTarget.Texture2D,mask);
            MeshFactory.GetFullscreenQuad().Draw();
        }
        GL.BindFramebuffer(FramebufferTarget.Framebuffer,destination);
        Draw627(marks,cam,rect[2],rect[3]);
        GL.BindTexture(TextureTarget.Texture2D,oldTex);GL.ActiveTexture((TextureUnit)active);
        GL.DepthMask(true);
        if(cull)GL.Enable(EnableCap.CullFace);
        if(blend)GL.Enable(EnableCap.Blend);
        if(depth)GL.Enable(EnableCap.DepthTest);else GL.Disable(EnableCap.DepthTest);
        GL.BindVertexArray(0);
    }
}
