namespace Final_Semester_project.Models;

public sealed class ShapeData
{
    public string Type { get; set; } = "Rectangle";
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
    public float RotationAngle { get; set; }
    public string BorderColor { get; set; } = "#202020";
    public string FillColor { get; set; } = "#80B9E5";
    public float BorderWidth { get; set; } = 2;
    public string BorderStyle { get; set; } = "Solid";
    public string FillMode { get; set; } = "Solid";
    public string Pattern { get; set; } = "Horizontal";
    public bool Filled { get; set; } = true;
    public bool Visible { get; set; } = true;
    public bool Locked { get; set; }
    public int Layer { get; set; }
    public List<PointF> Vertices { get; set; } = new();
    public string? EmbeddedImageBase64 { get; set; }
}