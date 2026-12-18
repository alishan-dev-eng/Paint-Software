using Final_Semester_project.Models;
namespace Final_Semester_project.Managers;

public sealed class LayerInfo
{
    public string Name {get;set;}="Layer 1";
    public bool Visible {get;set;}=true;
    public bool Locked {get;set;}
}
public sealed class LayerManager
{
    public List<LayerInfo> Layers {get;}=new(){new LayerInfo()};
    public int ActiveLayer {get;set;}
    public void Add(){Layers.Add(new LayerInfo{Name=$"Layer {Layers.Count+1}"});ActiveLayer=Layers.Count-1;}
    public void Delete(){if(Layers.Count<=1)return;Layers.RemoveAt(ActiveLayer);ActiveLayer=Math.Clamp(ActiveLayer,0,Layers.Count-1);}
    public void ApplyVisibility(List<Shape> shapes){foreach(var s in shapes)s.Visible=s.Layer>=0&&s.Layer<Layers.Count&&Layers[s.Layer].Visible;}
}