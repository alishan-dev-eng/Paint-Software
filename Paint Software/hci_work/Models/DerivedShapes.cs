using Final_Semester_project.Algorithms;
namespace Final_Semester_project.Models;

public sealed class LineShape(float x,float y,float w,float h):Shape(x,y,w,h)
{
    public override string Type=>"Line";
    public override void DrawGeometry(Graphics g,Pen pen,Brush brush)
    {
        var a=new Point((int)X,(int)Y);var b=new Point((int)(X+Width),(int)(Y+Height));
        var pts=DrawingAlgorithms.BresenhamLine(a,b);
        using var pixelBrush = new SolidBrush(pen.Color);
        foreach(var pt in pts)g.FillRectangle(pixelBrush,pt.X,pt.Y,Math.Max(1,(int)pen.Width),Math.Max(1,(int)pen.Width));
    }
}
public sealed class TriangleShape(float x,float y,float w,float h):Shape(x,y,w,h)
{
    public override string Type=>"Triangle";
    public override void DrawGeometry(Graphics g,Pen p,Brush b)=>DrawPolygonOrFill(g,p,b,new[]{new PointF(X+Width/2,Y),new PointF(X+Width,Y+Height),new PointF(X,Y+Height)});
}
public sealed class RectangleShape(float x,float y,float w,float h):Shape(x,y,w,h)
{
    public override string Type=>"Rectangle";
    public override void DrawGeometry(Graphics g,Pen p,Brush b){if(Filled)g.FillRectangle(b,Bounds);g.DrawRectangle(p,X,Y,Width,Height);}
}
public sealed class SquareShape(float x,float y,float w,float h):Shape(x,y,Math.Max(w,h),Math.Max(w,h))
{
    public override string Type=>"Square";
    public override void DrawGeometry(Graphics g,Pen p,Brush b){var d=Math.Min(Width,Height);var r=new RectangleF(X,Y,d,d);if(Filled)g.FillRectangle(b,r);g.DrawRectangle(p,r.X,r.Y,r.Width,r.Height);}
}
public sealed class CircleShape(float x,float y,float w,float h):Shape(x,y,Math.Min(w,h),Math.Min(w,h))
{
    public override string Type=>"Circle";
    public override void DrawGeometry(Graphics g,Pen p,Brush b)
    {
        int r=(int)(Math.Min(Width,Height)/2);var pts=DrawingAlgorithms.MidpointCircle(new Point((int)(X+r),(int)(Y+r)),r);
        using var outline = new SolidBrush(p.Color);
        foreach(var pt in pts)g.FillRectangle(outline,pt.X,pt.Y,Math.Max(1,(int)p.Width),Math.Max(1,(int)p.Width));
        if(Filled)g.FillEllipse(b,X,Y,2*r,2*r);
    }
}
public sealed class EllipseShape(float x,float y,float w,float h):Shape(x,y,w,h)
{
    public override string Type=>"Ellipse";
    public override void DrawGeometry(Graphics g,Pen p,Brush b)
    {
        if(Filled)g.FillEllipse(b,Bounds);
        var pts=DrawingAlgorithms.MidpointEllipse(new Point((int)(X+Width/2),(int)(Y+Height/2)),Math.Max(1,(int)(Width/2)),Math.Max(1,(int)(Height/2)));
        using var outline=new SolidBrush(p.Color);
        foreach(var pt in pts)g.FillRectangle(outline,pt.X,pt.Y,Math.Max(1,(int)p.Width),Math.Max(1,(int)p.Width));
    }
}
public sealed class PolygonShape(float x,float y,float w,float h,List<PointF>? vertices=null):Shape(x,y,w,h)
{
    public List<PointF> Vertices {get;set;}=vertices??new();
    public override string Type=>"Polygon";
    private PointF[] GetPoints()=>Vertices.Count>=3?Vertices.ToArray():Enumerable.Range(0,5).Select(i=>new PointF(X+Width/2+(float)Math.Cos(-Math.PI/2+i*2*Math.PI/5)*Width/2,Y+Height/2+(float)Math.Sin(-Math.PI/2+i*2*Math.PI/5)*Height/2)).ToArray();
    public override void DrawGeometry(Graphics g,Pen p,Brush b)=>DrawPolygonOrFill(g,p,b,GetPoints());
    public override ShapeData ToData(){var d=base.ToData();d.Vertices=Vertices;return d;}
}
public sealed class QuadrilateralShape(float x,float y,float w,float h):Shape(x,y,w,h)
{
    public override string Type=>"Quadrilateral";
    public override void DrawGeometry(Graphics g,Pen p,Brush b)=>DrawPolygonOrFill(g,p,b,new[]{new PointF(X+Width*.2f,Y),new PointF(X+Width,Y+Height*.25f),new PointF(X+Width*.8f,Y+Height),new PointF(X,Y+Height*.75f)});
}
public sealed class RoundedRectangleShape(float x, float y, float w, float h) : Shape(x, y, w, h)
{
    public override string Type => "RoundedRectangle";
    public override void DrawGeometry(Graphics g, Pen p, Brush b)
    {
        float radius = Math.Min(18, Math.Min(Width, Height) / 4f);
        using var path = new System.Drawing.Drawing2D.GraphicsPath();
        path.AddArc(X, Y, radius * 2, radius * 2, 180, 90);
        path.AddArc(X + Width - radius * 2, Y, radius * 2, radius * 2, 270, 90);
        path.AddArc(X + Width - radius * 2, Y + Height - radius * 2, radius * 2, radius * 2, 0, 90);
        path.AddArc(X, Y + Height - radius * 2, radius * 2, radius * 2, 90, 90);
        path.CloseFigure();
        if (Filled) g.FillPath(b, path);
        g.DrawPath(p, path);
    }
}
