using System.Buffers.Binary;
using System.Numerics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;

namespace Diorama;

public partial class MainWindow
{
    public void Embed634(Dno623 data){
        session633?.Hide();
        var wrap=new DockPanel();
        var close=new Button{Content="Close DNO   ×    "+data.Name,Margin=new Thickness(8,4)};
        close.Click+=(_,_)=>Clear634();
        DockPanel.SetDock(close,Dock.Top);wrap.Children.Add(close);
        wrap.Children.Add(CollisionWindow623.Build634(data));
        Scene634.IsVisible=false;Collision634.Content=wrap;Collision634.IsVisible=true;
    }
    async void OpenDno623(object? sender,Avalonia.Interactivity.RoutedEventArgs e){
        var files=await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions{
            Title="Open DNO collision",AllowMultiple=false,FileTypeFilter=[new FilePickerFileType("DNO collision"){Patterns=["*.DNO"]}]});
        if(files.FirstOrDefault()?.TryGetLocalPath() is string path)LoadLocal623(path,true);
    }
    int load634;
    void Clear634(){
        load634++;Collision634.Content=null;Collision634.IsVisible=false;Scene634.IsVisible=true;
    }
    async void LoadLocal623(string path,bool separate=false){
        if(!separate)Clear634();
        int request=load634;
        if(Path.GetExtension(path).Equals(".giz",StringComparison.OrdinalIgnoreCase)){await Start625(path);return;}
        if(!Path.GetExtension(path).Equals(".dno",StringComparison.OrdinalIgnoreCase)){MainViewport.LoadScene(path);return;}
        try{
            var data=await Task.Run(()=>Dno623.Read(path));
            if(!IsVisible)return;
            if(separate)new CollisionWindow623(data).Show(this);
            else if(request==load634)Embed634(data);
        }catch(Exception ex){sceneController.ShowMessageDialog("Could not open DNO",[ex.Message]);}
    }
}

public record Dno623(string Name,string[] Names,Dno623.Shape[] Shapes)
{
    public record Shape(Vector3[] Points,int[] Faces,int Materials,int Offset);
    public static Dno623 Read(string path){
        using var file=File.OpenRead(path);
        if(file.Length<25||file.Length>256*1024*1024)throw new InvalidDataException("DNO size is outside the supported range.");
        var data=new byte[(int)file.Length];file.ReadExactly(data);
        int I(int i)=>BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(i,4));
        int H(int i)=>BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(i,2));
        float F(int i)=>BitConverter.Int32BitsToSingle(I(i));
        if(!data.AsSpan(4,11).SequenceEqual("SERIALISED\0"u8)||I(0)!=data.Length-4)
            throw new InvalidDataException("Invalid or incomplete SERIALISED DNO.");
        if(I(15)!=20)throw new InvalidDataException($"DNO version {I(15)} is unsupported. This viewer reads version 20.");
        var names=new string[H(19)];
        int p=25;
        for(int k=0;k<names.Length;k++){
            if(p>data.Length-4)throw new InvalidDataException("Truncated name table.");
            int len=I(p);p+=4;
            if(len<0||len>data.Length-p||len>100000)throw new InvalidDataException("Invalid DNO name.");
            names[k]=System.Text.Encoding.UTF8.GetString(data,p,len).TrimEnd('\0');p+=len;
        }
        var shapes=new List<Shape>();
        // Records can be unaligned. Check the binary tree size, leaf ranges and every face index.
        for(;p<=data.Length-20;p++){
            if(data[p]!=0||data[p+1]!=0)continue;
            int n=I(p),nodes=I(p+4),faces=I(p+8),leaves=I(p+12),materials=I(p+16);
            if(n<3||leaves<1||nodes!=2L*leaves-1||faces<leaves||materials is <1 or >256)continue;
            long end=p+20L+12L*n+15L*faces+32L*leaves+11L*nodes+5L*materials;
            if(end>data.Length)continue;
            int fp=p+20+n*12,lp=fp+10*faces;
            int total=0;
            for(int j=0;j<leaves;j++){
                int a=lp+32*j,count=I(a+12);
                if(I(a+28)!=total||count<1||count>faces-total)throw new InvalidDataException($"Invalid collision leaf at byte {a}.");
                total+=count;
            }
            if(total!=faces)throw new InvalidDataException("Collision face counts disagree.");
            var v=new Vector3[n];
            for(int j=0;j<n;j++){
                int a=p+20+j*12;
                v[j]=new(F(a),F(a+4),F(a+8));
                if(!float.IsFinite(v[j].LengthSquared()))throw new InvalidDataException("Invalid DNO coordinates.");
            }
            var ix=new int[faces*4];
            for(int j=0;j<ix.Length;j++){
                ix[j]=H(fp+j/4*10+(j%4)*2);
                if(ix[j]>=n)throw new InvalidDataException($"Face {j/4} points outside its vertex list.");
            }
            shapes.Add(new(v,ix,materials,p));
            p=(int)end-1;
        }
        return new(Path.GetFileName(path),names,shapes.ToArray());
    }
}

public class CollisionWindow623:Window
{
    public CollisionWindow623(Dno623 data){
        Title="Diorama  •  "+data.Name+"  •  Collision viewer (read-only)";
        Width=1040;Height=720;MinWidth=670;MinHeight=400;
        Content=Build634(data);
    }
    public static Control Build634(Dno623 data){
        var root=new DockPanel();
        var bar=new StackPanel{Orientation=Orientation.Horizontal,Spacing=12,Margin=new Thickness(12,8)};
        DockPanel.SetDock(bar,Dock.Top);root.Children.Add(bar);
        var footer=new TextBlock{Margin=new Thickness(14,8),TextWrapping=TextWrapping.Wrap};
        DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        if(data.Shapes.Length==0){
            bar.Children.Add(new TextBlock{Text="DNO v20   /   No supported collision mesh found"});
            root.Children.Add(new ScrollViewer{Content=new TextBlock{Margin=new Thickness(16),Text=string.Join("\n",data.Names)}});
            footer.Text=$"{data.Names.Length} resource names. This file may contain only metadata or a different shape type.";
            return root;
        }
        var view=new CollisionView623();
        var pick=new ComboBox{Width=180,ItemsSource=new[]{"All shapes"}.Concat(data.Shapes.Select((s,i)=>$"Shape {i+1}  ·  {s.Faces.Length/4:N0} faces")).ToArray()};
        var mode=new ComboBox{Width=145,ItemsSource=new[]{"Solid + edges","Solid","Wireframe"},SelectedIndex=0};
        var fit=new Button{Content="Fit view"};
        var top=new Button{Content="Top"};
        var front=new Button{Content="Front"};
        foreach(var c in new Control[]{pick,mode,fit,top,front})bar.Children.Add(c);
        root.Children.Add(view);
        pick.SelectionChanged+=(_,_)=>{
            var shapes=pick.SelectedIndex<=0?data.Shapes:new[]{data.Shapes[pick.SelectedIndex-1]};
            view.Set(shapes);
            footer.Text=$"{shapes.Length:N0} shapes    {shapes.Sum(s=>s.Points.Length):N0} vertices    {shapes.Sum(s=>s.Faces.Length/4):N0} faces     •     Drag to orbit    Right-drag to pan    Scroll to zoom";
        };
        mode.SelectionChanged+=(_,_)=>{view.Mode=mode.SelectedIndex;view.InvalidateVisual();};
        fit.Click+=(_,_)=>view.Fit();
        top.Click+=(_,_)=>view.Fit(0,MathF.PI/2);
        front.Click+=(_,_)=>view.Fit(0,0);
        pick.SelectedIndex=0;return root;
    }
}

public class CollisionView623:Control
{
    Dno623.Shape[] shapes=[];
    Vector3 centre;
    float radius=1,yaw,pitch,zoom;
    Point last;
    double panX,panY;
    bool orbit;
    public int Mode;
    WriteableBitmap? bitmap;
    int[] pixels=[];
    float[] depth=[];
    public CollisionView623(){
        ClipToBounds=true;
        PointerPressed+=(_,e)=>{
            last=e.GetPosition(this);orbit=e.GetCurrentPoint(this).Properties.IsLeftButtonPressed;
            e.Pointer.Capture(this);
        };
        PointerReleased+=(_,e)=>e.Pointer.Capture(null);
        PointerMoved+=(_,e)=>{
            if(e.Pointer.Captured!=this)return;
            var pos=e.GetPosition(this);var delta=pos-last;last=pos;
            if(orbit){yaw+=(float)delta.X*.009f;pitch=Math.Clamp(pitch+(float)delta.Y*.009f,-1.571f,1.571f);}
            else{panX+=delta.X;panY+=delta.Y;}
            InvalidateVisual();
        };
        PointerWheelChanged+=(_,e)=>{
            float old=zoom;zoom=Math.Clamp(zoom*MathF.Pow(1.17f,(float)e.Delta.Y),.05f,1000);
            var pos=e.GetPosition(this);
            panX+=(pos.X-Bounds.Width/2-panX)*(1-zoom/old);
            panY+=(pos.Y-Bounds.Height/2-panY)*(1-zoom/old);
            InvalidateVisual();e.Handled=true;
        };
        DetachedFromVisualTree+=(_,_)=>{bitmap?.Dispose();bitmap=null;};
    }
    public void Set(Dno623.Shape[] items){
        shapes=items;
        Vector3 lo=new(float.PositiveInfinity),hi=new(float.NegativeInfinity);
        foreach(var s in items)foreach(var v in s.Points){lo=Vector3.Min(lo,v);hi=Vector3.Max(hi,v);}
        centre=(lo+hi)*.5f;radius=Math.Max(.00001f,(hi-lo).Length()*.5f);Fit();
    }
    public void Fit(float y=-.57f,float p=.46f){
        yaw=y;pitch=p;zoom=1;panX=panY=0;InvalidateVisual();
    }
    public override void Render(DrawingContext context){
        if(Bounds.Width<1||Bounds.Height<1||shapes.Length==0)return;
        double factor=Math.Min(1,1800/Math.Max(Bounds.Width,Bounds.Height));
        int w=Math.Max(1,(int)(Bounds.Width*factor)),h=Math.Max(1,(int)(Bounds.Height*factor));
        if(bitmap==null||bitmap.PixelSize!=new PixelSize(w,h)){
            bitmap?.Dispose();bitmap=new WriteableBitmap(new PixelSize(w,h),new Avalonia.Vector(96,96),PixelFormat.Bgra8888,AlphaFormat.Opaque);
        }
        var rgb=Draw(w,h,(float)(panX*factor),(float)(panY*factor));
        using(var fb=bitmap.Lock())
            for(int y=0;y<h;y++)Marshal.Copy(rgb,y*w,fb.Address+y*fb.RowBytes,w);
        context.DrawImage(bitmap,new Rect(Bounds.Size));
    }
    public int[] Draw(int w,int h,float dx=0,float dy=0){
        if(pixels.Length!=w*h){pixels=new int[w*h];depth=new float[w*h];}
        Array.Fill(pixels,unchecked((int)0xff151927));Array.Fill(depth,float.NegativeInfinity);
        var matrix=Matrix4x4.CreateRotationY(yaw)*Matrix4x4.CreateRotationX(pitch);
        float scale=Math.Min(w,h)*.46f*zoom/radius;
        int[] palette=[0x53bde6,0xf0af52,0x6ad4ab,0xb498f4,0xf77c82,0x8eb2ff];
        for(int k=0;k<shapes.Length;k++){
            var s=shapes[k];var v=new Vector3[s.Points.Length];
            for(int j=0;j<v.Length;j++){
                var p=Vector3.Transform(s.Points[j]-centre,matrix)*scale;
                v[j]=new(w*.5f+dx+p.X,h*.5f+dy-p.Y,p.Z);
            }
            int color=palette[k%palette.Length];
            for(int i=0;i<s.Faces.Length;i+=4){
                var a=v[s.Faces[i]];var b=v[s.Faces[i+1]];var c=v[s.Faces[i+2]];var d=v[s.Faces[i+3]];
                if(Mode!=2){Fill(a,b,c,color);if(c!=d)Fill(a,c,d,color);}
                if(Mode!=1){Line(a,b,color);Line(b,c,color);if(c!=d)Line(c,d,color);Line(d,a,color);}
            }
        }
        return pixels;
        void Fill(Vector3 a,Vector3 b,Vector3 c,int color){
            var u=b-a;var v=c-a;var n=Vector3.Cross(u,v);
            if(Math.Abs(n.Z)<.0001f)return;
            float light=.38f+.62f*Math.Abs(Vector3.Dot(Vector3.Normalize(n),new Vector3(-.32f,-.64f,.69f)));
            int rgb=unchecked((int)0xff000000)|((int)((color>>16)*light)<<16)|((int)(((color>>8)&255)*light)<<8)|(int)((color&255)*light);
            var low=Vector3.Min(a,Vector3.Min(b,c));var high=Vector3.Max(a,Vector3.Max(b,c));
            int x0=Math.Max(0,(int)MathF.Ceiling(low.X)),x1=Math.Min(w-1,(int)high.X);
            if(x0>x1)return;
            for(int y=Math.Max(0,(int)MathF.Ceiling(low.Y));y<=Math.Min(h-1,(int)high.Y);y++)
            for(int x=x0;x<=x1;x++){
                float r=((x-a.X)*v.Y-(y-a.Y)*v.X)/n.Z,t=((y-a.Y)*u.X-(x-a.X)*u.Y)/n.Z;
                if(r<0||t<0||r+t>1)continue;
                float z=a.Z+u.Z*r+v.Z*t;int idx=y*w+x;
                if(z>depth[idx]){depth[idx]=z;pixels[idx]=rgb;}
            }
        }
        void Line(Vector3 a,Vector3 b,int color){
            var d=b-a;float start=0,end=1;
            bool Clip(float pos,float delta,float length){
                if(delta==0)return pos>=0&&pos<length;
                float l=-pos/delta,r=(length-1-pos)/delta;
                start=Math.Max(start,Math.Min(l,r));end=Math.Min(end,Math.Max(l,r));return start<=end;
            }
            if(!Clip(a.X,d.X,w)||!Clip(a.Y,d.Y,h))return;
            int count=Math.Max(1,(int)MathF.Ceiling((end-start)*Math.Max(Math.Abs(d.X),Math.Abs(d.Y))));
            for(int j=0;j<=count;j++){
                var v=a+d*(start+(end-start)*j/count);
                int x=(int)MathF.Round(v.X),y=(int)MathF.Round(v.Y);
                if((uint)x>=w||(uint)y>=h)continue;
                int i=y*w+x;
                if(v.Z+.7f>=depth[i]){depth[i]=v.Z+.7f;pixels[i]=unchecked((int)0xff000000)|(Mode==2?color:0x172f46);}
            }
        }
    }
}
