using System.Drawing.Drawing2D;
using Final_Semester_project.Algorithms;

namespace Final_Semester_project.Models;

public abstract class Shape
{
    public Guid ID { get; set; } = Guid.NewGuid();
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
    public Color BorderColor { get; set; } = Color.FromArgb(32,32,32);
    public Color FillColor { get; set; } = Color.LightBlue;
    public float BorderWidth { get; set; } = 2;
    public DashStyle BorderStyle { get; set; } = DashStyle.Solid;
    public float RotationAngle { get; set; }
    public bool Filled { get; set; } = true;
    public string FillMode { get; set; } = "Solid";
    public string Pattern { get; set; } = "Horizontal";
    public bool Visible { get; set; } = true;
    public bool Locked { get; set; }
    public int Layer { get; set; }

    protected Shape(float x,float y,float w,float h) { X=x;Y=y;Width=w;Height=h; }
    public RectangleF Bounds => new(X,Y,Width,Height);
    public PointF Center => new(X+Width/2,Y+Height/2);
    public abstract string Type { get; }
    public abstract void DrawGeometry(Graphics g, Pen pen, Brush brush);
    public virtual void Draw(Graphics g,bool selected=false)
    {
        if(!Visible) return;
        GraphicsState state=g.Save();
        g.TranslateTransform(Center.X,Center.Y);
        g.RotateTransform(RotationAngle);
        g.TranslateTransform(-Center.X,-Center.Y);
        using var pen=new Pen(BorderColor,Math.Max(1,BorderWidth)){DashStyle=BorderStyle};
        using Brush brush=CreateBrush();
        DrawGeometry(g,pen,brush);
        g.Restore(state);
        if(selected)
        {
            using var p=new Pen(Color.DodgerBlue,1){DashStyle=DashStyle.Dash};
            g.DrawRectangle(p,X-4,Y-4,Width+8,Height+8);
            using var b=new SolidBrush(Color.White);
            g.FillRectangle(b,X+Width-4,Y+Height-4,8,8);
            g.DrawRectangle(Pens.DodgerBlue,X+Width-4,Y+Height-4,8,8);
        }
    }
    private Brush CreateBrush()
    {
        if(FillMode=="LinearGradient") return new LinearGradientBrush(Bounds,FillColor,ControlPaint.Dark(FillColor),LinearGradientMode.ForwardDiagonal);
        if(FillMode=="RadialGradient") return new PathGradientBrush(new[]{new PointF(X+Width/2,Y),new PointF(X+Width,Y+Height/2),new PointF(X+Width/2,Y+Height),new PointF(X,Y+Height/2)}){CenterColor=FillColor,SurroundColors=new[]{ControlPaint.Dark(FillColor),ControlPaint.Dark(FillColor),ControlPaint.Dark(FillColor),ControlPaint.Dark(FillColor)}};
        if(FillMode=="Pattern")
        {
            var style=Pattern switch {"Vertical"=>HatchStyle.Vertical,"Cross"=>HatchStyle.Cross,"Diagonal"=>HatchStyle.ForwardDiagonal,"Zig-Zag"=>HatchStyle.ZigZag,"Hatch"=>HatchStyle.DiagonalCross,_=>HatchStyle.Horizontal};
            return new HatchBrush(style,FillColor,Color.White);
        }
        return new SolidBrush(FillColor);
    }
    public virtual void Move(float dx,float dy){if(Locked)return;X+=dx;Y+=dy;}
    public virtual void Resize(float w,float h){if(Locked)return;Width=Math.Max(4,w);Height=Math.Max(4,h);}
    public virtual void Rotate(float degrees){if(!Locked)RotationAngle=(RotationAngle+degrees)%360;}
    public virtual bool HitTest(PointF p)
    {
        var r=Bounds;r.Inflate(7,7);
        return r.Contains(p);
    }
    public virtual ShapeData ToData()=>new(){Type=Type,X=X,Y=Y,Width=Width,Height=Height,RotationAngle=RotationAngle,
        BorderColor=ColorTranslator.ToHtml(BorderColor),FillColor=ColorTranslator.ToHtml(FillColor),BorderWidth=BorderWidth,
        BorderStyle=BorderStyle.ToString(),FillMode=FillMode,Pattern=Pattern,Filled=Filled,Visible=Visible,Locked=Locked,Layer=Layer};
    public static Shape FromData(ShapeData d)
    {
        Shape s=d.Type switch
        {
            "Line"=>new LineShape(d.X,d.Y,d.Width,d.Height),
            "Triangle"=>new TriangleShape(d.X,d.Y,d.Width,d.Height),
            "Square"=>new SquareShape(d.X,d.Y,d.Width,d.Height),
            "Circle"=>new CircleShape(d.X,d.Y,d.Width,d.Height),
            "Ellipse"=>new EllipseShape(d.X,d.Y,d.Width,d.Height),
            "Polygon"=>new PolygonShape(d.X,d.Y,d.Width,d.Height,d.Vertices),
            "Quadrilateral"=>new QuadrilateralShape(d.X,d.Y,d.Width,d.Height),
            "RoundedRectangle"=>new RoundedRectangleShape(d.X,d.Y,d.Width,d.Height),
            "Image"=>CreateImageShape(d),
            _=>new RectangleShape(d.X,d.Y,d.Width,d.Height)
        };
        s.ID=Guid.NewGuid();s.RotationAngle=d.RotationAngle;s.BorderColor=ColorTranslator.FromHtml(d.BorderColor);
        s.FillColor=ColorTranslator.FromHtml(d.FillColor);s.BorderWidth=d.BorderWidth;
        if(Enum.TryParse(d.BorderStyle,out DashStyle ds))s.BorderStyle=ds;
        s.FillMode=d.FillMode;s.Pattern=d.Pattern;s.Filled=d.Filled;s.Visible=d.Visible;s.Locked=d.Locked;s.Layer=d.Layer;
        return s;
    }
    private static Shape CreateImageShape(ShapeData d)
    {
        if (string.IsNullOrWhiteSpace(d.EmbeddedImageBase64)) return new RectangleShape(d.X, d.Y, d.Width, d.Height);
        var bytes = Convert.FromBase64String(d.EmbeddedImageBase64);
        using var ms = new MemoryStream(bytes);
        using var img = Image.FromStream(ms);
        return new ImageShape(d.X, d.Y, d.Width, d.Height, img);
    }
    protected void DrawPolygonOrFill(Graphics g,Pen p,Brush b,PointF[] points)
    {
        if(Filled)g.FillPolygon(b,points);
        g.DrawPolygon(p,points);
    }
}