using SkiaSharp;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using Diorama.Rendering.Shaders;
namespace Diorama.Rendering;
public sealed class Backdrop635:IDisposable{
    Shader? shader;
    int texture,w,h;
    string loaded="";
    public static SKBitmap Decode(string path){
        using var codec=SKCodec.Create(path)??throw new InvalidDataException("Choose a valid PNG, JPEG or WebP image.");
        var info=codec.Info;
        if(info.Width<1||info.Height<1||info.Width>8192||info.Height>8192||(long)info.Width*info.Height>32000000)throw new InvalidDataException("Choose a background up to 32 megapixels and 8192 pixels per side.");
        return SKBitmap.Decode(codec,new SKImageInfo(info.Width,info.Height,SKColorType.Rgba8888,SKAlphaType.Unpremul))??throw new InvalidDataException("Cannot decode this image.");
    }
    public void Draw(string path,int width,int height,Avalonia.Media.Color bg){
        if(width<=0||height<=0)return;
        if(loaded!=path){
            loaded=path;Release();
            if(path.Length==0)return;
            try{
                using var image=Decode(path);
                w=image.Width;h=image.Height;
                shader??=new Shader("outlineShader.vert","backdrop635.frag");
                texture=GL.GenTexture();
                GL.ActiveTexture(TextureUnit.Texture0);GL.BindTexture(TextureTarget.Texture2D,texture);
                GL.TexImage2D(TextureTarget.Texture2D,0,PixelInternalFormat.Rgba8,w,h,0,PixelFormat.Rgba,PixelType.UnsignedByte,image.GetPixels());
                GL.TexParameter(TextureTarget.Texture2D,TextureParameterName.TextureMinFilter,(int)TextureMinFilter.Linear);
                GL.TexParameter(TextureTarget.Texture2D,TextureParameterName.TextureMagFilter,(int)TextureMagFilter.Linear);
                GL.TexParameter(TextureTarget.Texture2D,TextureParameterName.TextureWrapS,(int)TextureWrapMode.ClampToEdge);
                GL.TexParameter(TextureTarget.Texture2D,TextureParameterName.TextureWrapT,(int)TextureWrapMode.ClampToEdge);
            }catch(Exception e){Release();Console.WriteLine("Background image: "+e.Message);return;}
        }
        if(texture==0||shader==null)return;
        float ratio=((float)width/height)/((float)w/h);
        shader.SetVector2("crop",new Vector2(Math.Min(1,ratio),Math.Min(1,1/ratio)));
        shader.SetVector3("baseColour",new Vector3(bg.R,bg.G,bg.B)/255f);
        shader.SetInt("image635",0);
        GL.ActiveTexture(TextureUnit.Texture0);GL.BindTexture(TextureTarget.Texture2D,texture);
        bool culling=GL.IsEnabled(EnableCap.CullFace);
        GL.Disable(EnableCap.CullFace);GL.Disable(EnableCap.DepthTest);GL.DepthMask(false);
        MeshFactory.GetFullscreenQuad().Draw();
        GL.BindTexture(TextureTarget.Texture2D,0);
        GL.DepthMask(true);GL.Enable(EnableCap.DepthTest);if(culling)GL.Enable(EnableCap.CullFace);
    }
    void Release(){if(texture!=0)GL.DeleteTexture(texture);texture=0;}
    public void Dispose(){Release();shader?.Dispose();shader=null;loaded="";}
}
