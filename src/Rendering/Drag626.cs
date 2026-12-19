using OpenTK.Mathematics;
namespace Diorama.Rendering;
public partial class Builder625 {
    public volatile EditorTransformMode Mode627;
    public Action? ModeChanged627;
    public Action<int,Mark>? Edit627;
    public Action<int>? Select626;
    public Action<int,Vector3>? Commit626;
    public bool Moving626=>index>=0;
    int index=-1;
    int startX,startY;
    Matrix4 inverse;
    Vector3 grab;
    float zPlane;
    Mark[] original=[];
    public bool Begin626(Camera camera,int x,int y,int w,int h){
        if(!Show||Marks.Length==0||Select626==null||w<=0||h<=0)return false;
        var vp=Scene*camera.GetViewMatrix()*camera.Projection;
        if(Math.Abs(vp.Determinant)<1e-10f)return false;
        inverse=vp.Inverted();
        var start=Unproject(x,y,w,h,-1);
        var direction=(Unproject(x,y,w,h,1)-start).Normalized();
        float best=float.PositiveInfinity;
        int found=-1;
        var marks=Marks;
        found=Hit627(marks,vp,camera,w,h,x,y);
        if(found<0)for(int j=0;j<marks.Length;j++){
            var m=marks[j];
            var inv=m.Local627.Inverted();
            var origin=Vector3.TransformPosition(start-m.Pos,inv);
            var dir=Vector3.TransformPosition(direction,inv);
            var a=m.Model.Length>0?m.Model:Pin;
            for(int k=0;k+2<a.Length;k+=3){
                var e=a[k+1]-a[k];var f=a[k+2]-a[k];var q=Vector3.Cross(dir,f);
                float det=Vector3.Dot(e,q);if(Math.Abs(det)<1e-10f)continue;
                var r=origin-a[k];float u=Vector3.Dot(r,q)/det;if(u<0||u>1)continue;
                var s=Vector3.Cross(r,e);float v=Vector3.Dot(dir,s)/det;if(v<0||v+u>1)continue;
                float hit=Vector3.Dot(f,s)/det;
                if(hit>=0&&hit<best){found=j;best=hit;}
            }
        }
        if(found<0){
            float limit=81;
            for(int j=0;j<marks.Length;j++){
                var clip=new Vector4(marks[j].Pos,1)*vp;
                if(clip.W<=0)continue;
                var pt=new Vector2((clip.X/clip.W+1)*w*.5f,(1-clip.Y/clip.W)*h*.5f);
                float d=(pt-new Vector2(x,y)).LengthSquared;
                if(d<limit){limit=d;found=j;}
            }
        }
        if(found<0)return false;
        var pos=new Vector4(marks[found].Pos,1)*vp;
        if(pos.W<=0)return false;
        zPlane=pos.Z/pos.W;
        grab=Unproject(x,y,w,h,zPlane);
        Select626(found);
        original=Marks;
        if(found>=original.Length)return false;
        index=found;startX=x;startY=y;return true;
    }
    Vector3 Unproject(int x,int y,int w,int h,float z){
        var p=new Vector4(2f*x/w-1,1-2f*y/h,z,1)*inverse;
        return p.Xyz/p.W;
    }
    public void Move626(int x,int y,int w,int h,bool vertical){
        if(index<0||w<=0||h<=0)return;
        var delta=Unproject(x,y,w,h,zPlane)-grab;
        if(axis627>=0)delta=Unit627(axis627)*(span627*Vector2.Dot(new Vector2(x-startX,y-startY),pixels627)/pixels627.LengthSquared);
        else if(vertical)delta=Vector3.UnitY*((Unproject(startX,y,w,h,zPlane)-grab).Length*Math.Sign(startY-y));
        if(!float.IsFinite(delta.LengthSquared))return;
        var copy=original.ToArray();
        var m=original[index];
        float amount=axis627>=0?Vector2.Dot(new Vector2(x-startX,y-startY),pixels627.Normalized()):x-startX+startY-y;
        if(Mode627==EditorTransformMode.Rotate){
            var r=m.Rotation627+Unit627(axis627<0?1:axis627)*amount*(MathF.PI/180f);
            copy[index]=m with{Rotation627=r,Angle=r.Y};
        }else if(Mode627==EditorTransformMode.Scale){
            float factor=MathF.Exp(amount*.01f);
            var scale=m.Scale627;
            for(int j=0;j<3;j++)if(axis627<0||axis627==j)scale[j]=Math.Clamp(scale[j]*factor,.01f,100f);
            copy[index]=m with{Scale627=scale};
        }else copy[index]=m with{Pos=m.Pos+delta};
        Marks=copy;
    }
    public void End626(bool cancel=false){
        int i=index;if(i<0)return;
        index=-1;
        if(cancel||!Show||i>=Marks.Length){Marks=original;return;}
        if(Marks[i].Pos!=original[i].Pos)Commit626?.Invoke(i,Marks[i].Pos);
        else if(Marks[i].Rotation627!=original[i].Rotation627||Marks[i].Scale627!=original[i].Scale627)Edit627?.Invoke(i,Marks[i]);
        original=[];
    }
}
