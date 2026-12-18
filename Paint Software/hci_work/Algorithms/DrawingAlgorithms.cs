namespace Final_Semester_project.Algorithms;

public static class DrawingAlgorithms
{
    public static List<Point> DdaLine(Point a,Point b)
    {
        var result=new List<Point>();int dx=b.X-a.X,dy=b.Y-a.Y,steps=Math.Max(Math.Abs(dx),Math.Abs(dy));
        if(steps==0){result.Add(a);return result;}float x=a.X,y=a.Y,xi=dx/(float)steps,yi=dy/(float)steps;
        for(int i=0;i<=steps;i++){result.Add(new((int)Math.Round(x),(int)Math.Round(y)));x+=xi;y+=yi;}return result;
    }
    public static List<Point> BresenhamLine(Point a,Point b)
    {
        var pts=new List<Point>();int dx=Math.Abs(b.X-a.X),sx=a.X<b.X?1:-1,dy=-Math.Abs(b.Y-a.Y),sy=a.Y<b.Y?1:-1,err=dx+dy;
        while(true){pts.Add(a);if(a==b)break;int e2=2*err;if(e2>=dy){err+=dy;a.X+=sx;}if(e2<=dx){err+=dx;a.Y+=sy;}}return pts;
    }
    public static List<Point> MidpointCircle(Point c,int r)
    {
        var pts=new List<Point>();int x=0,y=r,d=1-r;
        while(x<=y){pts.AddRange(new[]{new Point(c.X+x,c.Y+y),new Point(c.X-x,c.Y+y),new Point(c.X+x,c.Y-y),new Point(c.X-x,c.Y-y),new Point(c.X+y,c.Y+x),new Point(c.X-y,c.Y+x),new Point(c.X+y,c.Y-x),new Point(c.X-y,c.Y-x)});
            if(d<0)d+=2*x+3;else{d+=2*(x-y)+5;y--;}x++;}return pts.Distinct().ToList();
    }
    public static List<Point> MidpointEllipse(Point c,int rx,int ry)
    {
        var pts=new List<Point>();double x=0,y=ry,rx2=rx*rx,ry2=ry*ry,dx=2*ry2*x,dy=2*rx2*y,p1=ry2-rx2*ry+.25*rx2;
        while(dx<dy){Add4(pts,c,(int)x,(int)y);if(p1<0){x++;dx+=2*ry2;p1+=dx+ry2;}else{x++;y--;dx+=2*ry2;dy-=2*rx2;p1+=dx-dy+ry2;}}
        double p2=ry2*(x+.5)*(x+.5)+rx2*(y-1)*(y-1)-rx2*ry2;
        while(y>=0){Add4(pts,c,(int)x,(int)y);if(p2>0){y--;dy-=2*rx2;p2+=rx2-dy;}else{y--;x++;dx+=2*ry2;dy-=2*rx2;p2+=dx-dy+rx2;}}return pts.Distinct().ToList();
    }
    private static void Add4(List<Point> p,Point c,int x,int y){p.Add(new(c.X+x,c.Y+y));p.Add(new(c.X-x,c.Y+y));p.Add(new(c.X+x,c.Y-y));p.Add(new(c.X-x,c.Y-y));}
}