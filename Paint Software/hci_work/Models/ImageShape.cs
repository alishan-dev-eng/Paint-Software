namespace Final_Semester_project.Models;
public sealed class ImageShape : Shape
{
    private readonly Image image;
    public ImageShape(float x,float y,float w,float h,Image img):base(x,y,w,h)
    {
        image=(Image)img.Clone();
        Filled=false;
    }
    public override string Type=>"Image";
    public override void DrawGeometry(Graphics g,Pen p,Brush b)=>g.DrawImage(image,Bounds);
    public override ShapeData ToData()
    {
        var d=base.ToData();
        using var ms=new MemoryStream();
        image.Save(ms,System.Drawing.Imaging.ImageFormat.Png);
        d.EmbeddedImageBase64=Convert.ToBase64String(ms.ToArray());
        return d;
    }
}