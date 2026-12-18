using System.Drawing.Drawing2D;
using System.Text.Json;
using Final_Semester_project.Models;
using Final_Semester_project.Algorithms;
using Final_Semester_project.Managers;

namespace Final_Semester_project;

public sealed class MainForm : Form
{
    private readonly TabControl pages = new() { Dock = DockStyle.Fill, HotTrack = true };
    private readonly ToolStripStatusLabel statusText = new("Ready");
    private readonly ToolStripStatusLabel statusCoords = new("X: 0  Y: 0");
    private readonly ToolStripStatusLabel statusZoom = new("100%");
    private readonly ToolStripStatusLabel statusCount = new("Objects: 0");
    private readonly System.Windows.Forms.Timer animationTimer = new() { Interval = 30 };
    private string activeTool = "Select";
    private Color borderColor = Color.FromArgb(35, 45, 60), fillColor = Color.LightBlue;
    private float borderWidth = 2;
    private string borderStyle = "Solid", fillMode = "Solid", pattern = "Horizontal";
    private readonly List<ShapeData> clipboard = new();
    private bool closing;

    private sealed class PageDocument
    {
        public string Name = "Page";
        public string FilePath = "";
        public bool Dirty;
        public readonly List<Shape> Shapes = new();
        public readonly List<LayerInfo> Layers = new() { new LayerInfo() };
        public int ActiveLayer;
        public readonly Stack<List<ShapeData>> Undo = new();
        public readonly Stack<List<ShapeData>> Redo = new();
        public Shape? Selected;
        public readonly List<Shape> SelectedMany = new();
        public float Zoom = 1;
        public bool Grid, Snap, Symmetry;
        public bool Drawing, Moving, Resizing, RegionSelecting, Rotating;
        public float RotationStartPointerAngle, RotationInitialAngle;
        public Point Start, Last;
        public Rectangle Region;
        public string Animation = "";
        public float AnimationStep;
        public int PathDirection = 1;
        public CanvasPanel Canvas = null!;
        public ListBox LayerList = null!;
        public TabPage Tab = null!;
    }

    private sealed class CanvasPanel : Panel
    {
        public CanvasPanel() { DoubleBuffered = true; ResizeRedraw = true; BackColor = Color.White; }
    }

    private PageDocument Current => (PageDocument)pages.SelectedTab!.Tag!;

    public MainForm()
    {
        Text = "Graphics Editor | CSC-313 HCI & Computer Graphics";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1050, 680);
        StartPosition = FormStartPosition.CenterScreen;
        BuildInterface();
        CreatePage(false);
        animationTimer.Tick += AnimationTick;
        FormClosing += MainFormClosing;
        pages.SelectedIndexChanged += (_, _) => { StopAnimation(); RefreshPageUi(); };
    }

    private void BuildInterface()
    {
        var menu = new MenuStrip();
        var file = new ToolStripMenuItem("&File");
        file.DropDownItems.Add("New Page", null, (_, _) => CreatePage(true));
        file.DropDownItems.Add("Open Project...", null, (_, _) => OpenProject());
        file.DropDownItems.Add("Save", null, (_, _) => SaveProject(false));
        file.DropDownItems.Add("Save As...", null, (_, _) => SaveProject(true));
        file.DropDownItems.Add("Save as Paint Image (PNG)...", null, (_, _) => ExportImage("PNG"));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add("Import Image...", null, (_, _) => ImportImage());
        var export = new ToolStripMenuItem("More Export Formats");
        foreach (var ext in new[] { "PNG", "JPEG", "TIFF", "BMP" }) export.DropDownItems.Add(ext, null, (_, _) => ExportImage(ext));
        file.DropDownItems.Add(export);
        file.DropDownItems.Add("Close Page", null, (_, _) => CloseCurrentPage());
        file.DropDownItems.Add("Exit", null, (_, _) => Close());

        var edit = new ToolStripMenuItem("&Edit");
        edit.DropDownItems.Add("Undo", null, (_, _) => Undo());
        edit.DropDownItems.Add("Redo", null, (_, _) => Redo());
        edit.DropDownItems.Add("Copy", null, (_, _) => Copy());
        edit.DropDownItems.Add("Paste", null, (_, _) => Paste());
        edit.DropDownItems.Add("Duplicate", null, (_, _) => Duplicate());
        edit.DropDownItems.Add("Delete", null, (_, _) => DeleteSelected());
        edit.DropDownItems.Add("Clear Current Page", null, (_, _) => ClearCurrentPage());
        edit.DropDownItems.Add("Clear All Pages", null, (_, _) => ClearAllPages());
        edit.DropDownItems.Add("Select All", null, (_, _) => SelectAll());

        var view = new ToolStripMenuItem("&View");
        view.DropDownItems.Add("Zoom In", null, (_, _) => SetZoom(Current.Zoom * 1.25f));
        view.DropDownItems.Add("Zoom Out", null, (_, _) => SetZoom(Current.Zoom / 1.25f));
        view.DropDownItems.Add("25%", null, (_, _) => SetZoom(.25f));
        view.DropDownItems.Add("50%", null, (_, _) => SetZoom(.5f));
        view.DropDownItems.Add("75%", null, (_, _) => SetZoom(.75f));
        view.DropDownItems.Add("100%", null, (_, _) => SetZoom(1));
        view.DropDownItems.Add("150%", null, (_, _) => SetZoom(1.5f));
        view.DropDownItems.Add("200%", null, (_, _) => SetZoom(2));
        view.DropDownItems.Add("400%", null, (_, _) => SetZoom(4));
        view.DropDownItems.Add("Fit to Window", null, (_, _) => FitToWindow());
        view.DropDownItems.Add("Toggle Grid", null, (_, _) => { Current.Grid = !Current.Grid; Current.Canvas.Invalidate(); });
        view.DropDownItems.Add("Snap to Grid", null, (_, _) => { Current.Snap = !Current.Snap; SetStatus("Snap " + (Current.Snap ? "On" : "Off")); });

        var draw = new ToolStripMenuItem("&Draw");
        foreach (var shape in new[] { "Line", "Triangle", "Rectangle", "Rounded Rectangle", "Square", "Circle", "Ellipse", "Pentagon", "Hexagon", "Octagon", "Polygon", "Parallelogram", "Rhombus", "Trapezium" })
            draw.DropDownItems.Add(shape, null, (_, _) => SelectTool(shape));
        var animation = new ToolStripMenuItem("&Animation");
        animation.DropDownItems.Add("Translation", null, (_, _) => StartAnimation("move"));
        animation.DropDownItems.Add("Rotation", null, (_, _) => StartAnimation("rotate"));
        animation.DropDownItems.Add("Scaling", null, (_, _) => StartAnimation("scale"));
        animation.DropDownItems.Add("Path", null, (_, _) => StartAnimation("path"));
        animation.DropDownItems.Add("Pause / Resume", null, (_, _) => { if (animationTimer.Enabled) animationTimer.Stop(); else if (Current.Animation != "") animationTimer.Start(); });
        animation.DropDownItems.Add("Stop", null, (_, _) => StopAnimation());
        var help = new ToolStripMenuItem("&Help");
        help.DropDownItems.Add("User Guide", null, (_, _) => ShowGuide());
        help.DropDownItems.Add("About", null, (_, _) => MessageBox.Show("Graphics Editor\nCSC-313 HCI & Computer Graphics\nC# Windows Forms / .NET 8", "About"));
        menu.Items.AddRange(new ToolStripItem[] { file, edit, draw, view, animation, help });
        MainMenuStrip = menu;

        var tools = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
        foreach (var t in new[] { "Select", "Region", "Line", "Triangle", "Rectangle", "Rounded Rectangle", "Square", "Circle", "Ellipse", "Polygon", "Quadrilateral" })
            tools.Items.Add(new ToolStripButton(t, null, (_, _) => SelectTool(t)) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        tools.Items.Add(new ToolStripSeparator());
        tools.Items.Add(new ToolStripButton("Border Color", null, (_, _) => ChooseColor(true)) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        tools.Items.Add(new ToolStripButton("Fill Color", null, (_, _) => ChooseColor(false)) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        var widths = new ToolStripComboBox { Width = 55, DropDownStyle = ComboBoxStyle.DropDownList };
        widths.Items.AddRange(new object[] { "1", "2", "3", "4", "6", "8", "10" }); widths.SelectedItem = "2";
        widths.SelectedIndexChanged += (_, _) => float.TryParse(widths.Text, out borderWidth);
        tools.Items.Add(new ToolStripLabel("Width")); tools.Items.Add(widths);
        var dashes = new ToolStripComboBox { Width = 85, DropDownStyle = ComboBoxStyle.DropDownList };
        dashes.Items.AddRange(new object[] { "Solid", "Dotted", "Dashed", "DashDot" }); dashes.SelectedIndex = 0;
        dashes.SelectedIndexChanged += (_, _) => borderStyle = dashes.Text; tools.Items.Add(dashes);
        var fills = new ToolStripComboBox { Width = 115, DropDownStyle = ComboBoxStyle.DropDownList };
        fills.Items.AddRange(new object[] { "Solid", "Pattern", "LinearGradient", "RadialGradient" }); fills.SelectedIndex = 0;
        fills.SelectedIndexChanged += (_, _) => fillMode = fills.Text; tools.Items.Add(new ToolStripLabel("Fill")); tools.Items.Add(fills);
        var patterns = new ToolStripComboBox { Width = 95, DropDownStyle = ComboBoxStyle.DropDownList };
        patterns.Items.AddRange(new object[] { "Horizontal", "Vertical", "Cross", "Diagonal", "Zig-Zag", "Hatch" }); patterns.SelectedIndex = 0;
        patterns.SelectedIndexChanged += (_, _) => pattern = patterns.Text; tools.Items.Add(patterns);
        tools.Items.Add(new ToolStripSeparator());
        tools.Items.Add(new ToolStripButton("Rotate 45°", null, (_, _) => RotateSelected(45)) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        tools.Items.Add(new ToolStripButton("Grid", null, (_, _) => { Current.Grid = !Current.Grid; Current.Canvas.Invalidate(); }) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        tools.Items.Add(new ToolStripButton("Snap", null, (_, _) => Current.Snap = !Current.Snap) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        tools.Items.Add(new ToolStripButton("Symmetry", null, (_, _) => { Current.Symmetry = !Current.Symmetry; Current.Canvas.Invalidate(); }) { DisplayStyle = ToolStripItemDisplayStyle.Text });

        var status = new StatusStrip();
        status.Items.Add(statusText); status.Items.Add(new ToolStripStatusLabel { Spring = true });
        status.Items.Add(statusCoords); status.Items.Add(statusZoom); status.Items.Add(statusCount);
        Controls.Add(pages); Controls.Add(tools); Controls.Add(menu); Controls.Add(status);
        MainMenuStrip = menu;
        KeyPreview = true; KeyDown += Keyboard;
    }

    private void CreatePage(bool askName)
    {
        string name = "Page " + (pages.TabCount + 1);
        if (askName)
        {
            using var prompt = new TextPromptForm("New Page", "Page name:", name);
            if (prompt.ShowDialog(this) != DialogResult.OK) return;
            name = string.IsNullOrWhiteSpace(prompt.Value) ? name : prompt.Value.Trim();
        }
        var doc = new PageDocument { Name = name };
        doc.Canvas = new CanvasPanel { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(6) };
        doc.LayerList = new ListBox { Dock = DockStyle.Left, Width = 155, IntegralHeight = false };
        var side = new Panel { Dock = DockStyle.Left, Width = 160, Padding = new Padding(5), BackColor = Color.FromArgb(242, 245, 249) };
        side.Controls.Add(doc.LayerList);
        var layerButtons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 68, FlowDirection = FlowDirection.LeftToRight };
        var add = new Button { Text = "+ Layer", Width = 70 };
        var del = new Button { Text = "− Layer", Width = 70 };
        var visible = new Button { Text = "Show/Hide", Width = 145 };
        var locked = new Button { Text = "Lock/Unlock", Width = 145 };
        add.Click += (_, _) => AddLayer(doc); del.Click += (_, _) => DeleteLayer(doc);
        visible.Click += (_, _) => ToggleLayerVisibility(doc); locked.Click += (_, _) => ToggleLayerLock(doc);
        layerButtons.Controls.AddRange(new Control[] { add, del, visible, locked }); side.Controls.Add(layerButtons); side.Controls.SetChildIndex(layerButtons, 0);
        var work = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8), BackColor = Color.FromArgb(225, 230, 237) };
        work.Controls.Add(doc.Canvas); work.Controls.Add(side);
        doc.Tab = new TabPage(name) { Tag = doc, Padding = new Padding(3) }; doc.Tab.Controls.Add(work);
        doc.Canvas.Paint += (_, e) => PaintCanvas(doc, e.Graphics);
        doc.Canvas.MouseDown += (_, e) => CanvasMouseDown(doc, e);
        doc.Canvas.MouseMove += (_, e) => CanvasMouseMove(doc, e);
        doc.Canvas.MouseUp += (_, e) => CanvasMouseUp(doc, e);
        doc.LayerList.SelectedIndexChanged += (_, _) => { if (doc.LayerList.SelectedIndex >= 0) { doc.ActiveLayer = doc.LayerList.SelectedIndex; SetStatus("Active " + doc.Layers[doc.ActiveLayer].Name); } };
        pages.TabPages.Add(doc.Tab); pages.SelectedTab = doc.Tab;
        RefreshLayers(doc); RefreshPageUi(); SetStatus(name + " created");
    }

    private void PaintCanvas(PageDocument d, Graphics g)
    {
        g.Clear(Color.White); g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(d.Zoom, d.Zoom);
        if (d.Grid) DrawGrid(g, d.Canvas);
        foreach (var shape in d.Shapes.OrderBy(s => s.Layer))
            if (shape.Layer >= 0 && shape.Layer < d.Layers.Count && d.Layers[shape.Layer].Visible)
            {
                bool selected = shape == d.Selected || d.SelectedMany.Contains(shape);
                shape.Draw(g, selected);
                if (selected && d.SelectedMany.Count <= 1) DrawRotationHandle(g, shape);
            }
        if (d.Drawing) { using var p = new Pen(Color.Gray) { DashStyle = DashStyle.Dash }; var r = MakeRect(d.Start, d.Last); g.DrawRectangle(p, r); }
        if (d.RegionSelecting) { using var p = new Pen(Color.DodgerBlue) { DashStyle = DashStyle.Dash }; g.DrawRectangle(p, d.Region); }
        if (d.Symmetry) { using var p = new Pen(Color.LightGray) { DashStyle = DashStyle.Dot }; g.DrawLine(p, d.Canvas.Width / (2 * d.Zoom), 0, d.Canvas.Width / (2 * d.Zoom), d.Canvas.Height / d.Zoom); }
    }
    private static PointF RotationHandlePoint(Shape shape)
    {
        float cx = shape.Center.X, cy = shape.Center.Y;
        float x = shape.X + shape.Width, y = shape.Y;
        double a = shape.RotationAngle * Math.PI / 180.0;
        float dx = x - cx, dy = y - cy;
        float rx = (float)(dx * Math.Cos(a) - dy * Math.Sin(a));
        float ry = (float)(dx * Math.Sin(a) + dy * Math.Cos(a));
        float vx = rx, vy = ry;
        float length = Math.Max(1, (float)Math.Sqrt(vx * vx + vy * vy));
        return new PointF(cx + rx + vx / length * 24, cy + ry + vy / length * 24);
    }

    private static void DrawRotationHandle(Graphics g, Shape shape)
    {
        PointF corner = RotatePoint(new PointF(shape.X + shape.Width, shape.Y), shape.Center, shape.RotationAngle);
        PointF handle = RotationHandlePoint(shape);
        using var line = new Pen(Color.DodgerBlue, 1.5f);
        g.DrawLine(line, corner, handle);
        using var fill = new SolidBrush(Color.White);
        g.FillEllipse(fill, handle.X - 6, handle.Y - 6, 12, 12);
        g.DrawEllipse(line, handle.X - 6, handle.Y - 6, 12, 12);
        using var dot = new SolidBrush(Color.DodgerBlue);
        g.FillEllipse(dot, handle.X - 2, handle.Y - 2, 4, 4);
    }

    private static PointF RotatePoint(PointF point, PointF center, float degrees)
    {
        double a = degrees * Math.PI / 180.0;
        float dx = point.X - center.X, dy = point.Y - center.Y;
        return new PointF(center.X + (float)(dx * Math.Cos(a) - dy * Math.Sin(a)),
                          center.Y + (float)(dx * Math.Sin(a) + dy * Math.Cos(a)));
    }

    private static void DrawGrid(Graphics g, Control canvas)
    {
        using var p = new Pen(Color.FromArgb(232, 235, 239));
        for (int x = 0; x < canvas.Width; x += 20) g.DrawLine(p, x, 0, x, canvas.Height);
        for (int y = 0; y < canvas.Height; y += 20) g.DrawLine(p, 0, y, canvas.Width, y);
    }
    private static Rectangle MakeRect(Point a, Point b) => new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
    private Point ToCanvas(PageDocument d, Point p) => new((int)(p.X / d.Zoom), (int)(p.Y / d.Zoom));
    private static Point SnapPoint(PageDocument d, Point p) => d.Snap ? new Point((int)Math.Round(p.X / 20d) * 20, (int)Math.Round(p.Y / 20d) * 20) : p;

    private void CanvasMouseDown(PageDocument d, MouseEventArgs e)
    {
        var rawPoint = ToCanvas(d, e.Location);
        var p = SnapPoint(d, rawPoint); d.Start = d.Last = p;
        if (activeTool == "Region") { d.RegionSelecting = true; d.Region = new Rectangle(p, Size.Empty); return; }
        if (activeTool == "Select")
        {
            if (d.Selected != null && d.SelectedMany.Count <= 1 && !d.Selected.Locked &&
                Distance(rawPoint, RotationHandlePoint(d.Selected)) <= 11)
            {
                d.Rotating = true;
                d.RotationInitialAngle = d.Selected.RotationAngle;
                d.RotationStartPointerAngle = PointerAngle(d.Selected.Center, rawPoint);
                SaveUndo(d);
                d.Canvas.Invalidate();
                return;
            }

            d.Selected = d.Shapes.AsEnumerable().Reverse().FirstOrDefault(s => s.Visible && s.Layer < d.Layers.Count && d.Layers[s.Layer].Visible && s.HitTest(p));
            d.SelectedMany.Clear();
            if (d.Selected != null)
            {
                d.SelectedMany.Add(d.Selected);
                d.Resizing = Math.Abs(p.X - (d.Selected.X + d.Selected.Width)) < 12 && Math.Abs(p.Y - (d.Selected.Y + d.Selected.Height)) < 12;
                d.Moving = !d.Resizing;
            }
            d.Canvas.Invalidate(); return;
        }
        d.Drawing = true;
    }
    private void CanvasMouseMove(PageDocument d, MouseEventArgs e)
    {
        var p = SnapPoint(d, ToCanvas(d, e.Location)); statusCoords.Text = $"X: {p.X}  Y: {p.Y}";
        if (d.Rotating && d.Selected != null && e.Button == MouseButtons.Left)
        {
            float current = PointerAngle(d.Selected.Center, ToCanvas(d, e.Location));
            d.Selected.RotationAngle = NormalizeAngle(d.RotationInitialAngle + current - d.RotationStartPointerAngle);
            MarkDirty(d); d.Canvas.Invalidate();
        }
        else if (d.Drawing) { d.Last = p; d.Canvas.Invalidate(); }
        else if (d.RegionSelecting) { d.Region = MakeRect(d.Start, p); d.Canvas.Invalidate(); }
        else if (d.Selected != null && e.Button == MouseButtons.Left && (d.Moving || d.Resizing) && !d.Layers[d.Selected.Layer].Locked)
        {
            if (d.Moving) d.Selected.Move(p.X - d.Last.X, p.Y - d.Last.Y);
            if (d.Resizing) d.Selected.Resize(p.X - d.Selected.X, p.Y - d.Selected.Y);
            d.Last = p; MarkDirty(d); d.Canvas.Invalidate();
        }
        statusCount.Text = "Objects: " + d.Shapes.Count;
    }
    private void CanvasMouseUp(PageDocument d, MouseEventArgs e)
    {
        var p = SnapPoint(d, ToCanvas(d, e.Location));
        if (d.RegionSelecting) { d.RegionSelecting = false; d.SelectedMany.Clear(); d.SelectedMany.AddRange(d.Shapes.Where(s => d.Region.IntersectsWith(Rectangle.Round(s.Bounds)))); d.Selected = d.SelectedMany.FirstOrDefault(); d.Canvas.Invalidate(); return; }
        if (d.Drawing)
        {
            d.Drawing = false; var r = MakeRect(d.Start, p);
            if (r.Width > 2 || r.Height > 2)
            {
                SaveUndo(d);
                Shape shape = activeTool switch
                {
                    "Line" => new LineShape(r.X, r.Y, r.Width, r.Height),
                    "Triangle" => new TriangleShape(r.X, r.Y, r.Width, r.Height),
                    "Square" => new SquareShape(r.X, r.Y, r.Width, r.Height),
                    "Circle" => new CircleShape(r.X, r.Y, r.Width, r.Height),
                    "Ellipse" => new EllipseShape(r.X, r.Y, r.Width, r.Height),
                    "Pentagon" => new PolygonShape(r.X, r.Y, r.Width, r.Height, RegularVertices(r, 5)),
                    "Hexagon" => new PolygonShape(r.X, r.Y, r.Width, r.Height, RegularVertices(r, 6)),
                    "Octagon" => new PolygonShape(r.X, r.Y, r.Width, r.Height, RegularVertices(r, 8)),
                    "Polygon" => new PolygonShape(r.X, r.Y, r.Width, r.Height, RegularVertices(r, 5)),
                    "Parallelogram" or "Rhombus" or "Trapezium" or "Quadrilateral" => new QuadrilateralShape(r.X, r.Y, r.Width, r.Height),
                    "Rounded Rectangle" => new RoundedRectangleShape(r.X, r.Y, r.Width, r.Height),
                    _ => new RectangleShape(r.X, r.Y, r.Width, r.Height)
                };
                shape.BorderColor = borderColor; shape.FillColor = fillColor; shape.BorderWidth = borderWidth;
                shape.BorderStyle = ParseDash(borderStyle); shape.FillMode = fillMode; shape.Pattern = pattern;
                shape.Filled = activeTool != "Line"; shape.Layer = d.ActiveLayer; d.Shapes.Add(shape); d.Selected = shape;
                d.SelectedMany.Clear(); d.SelectedMany.Add(shape);
                if (d.Symmetry) { var mirror = Shape.FromData(shape.ToData()); mirror.X = d.Canvas.Width / d.Zoom - shape.X - shape.Width; d.Shapes.Add(mirror); }
                MarkDirty(d);
            }
        }
        d.Moving = d.Resizing = d.Rotating = false; d.Canvas.Invalidate(); RefreshPageUi();
    }
    private static float PointerAngle(PointF center, PointF point) =>
        (float)(Math.Atan2(point.Y - center.Y, point.X - center.X) * 180.0 / Math.PI);
    private static float NormalizeAngle(float angle) => (angle % 360 + 360) % 360;
    private static float Distance(PointF a, PointF b)
    {
        float dx = a.X - b.X, dy = a.Y - b.Y;
        return (float)Math.Sqrt(dx * dx + dy * dy);
    }

    private static List<PointF> RegularVertices(Rectangle r, int n) => Enumerable.Range(0, n).Select(i => new PointF(r.X + r.Width / 2f + (float)Math.Cos(-Math.PI / 2 + i * 2 * Math.PI / n) * r.Width / 2f, r.Y + r.Height / 2f + (float)Math.Sin(-Math.PI / 2 + i * 2 * Math.PI / n) * r.Height / 2f)).ToList();
    private static DashStyle ParseDash(string s) => s switch { "Dotted" => DashStyle.Dot, "Dashed" => DashStyle.Dash, "DashDot" => DashStyle.DashDot, _ => DashStyle.Solid };

    private void AddLayer(PageDocument d) { d.Layers.Add(new LayerInfo { Name = "Layer " + (d.Layers.Count + 1) }); d.ActiveLayer = d.Layers.Count - 1; RefreshLayers(d); MarkDirty(d); }
    private void DeleteLayer(PageDocument d)
    {
        if (d.Layers.Count <= 1) { MessageBox.Show("At least one layer is required."); return; }
        int index = d.ActiveLayer; if (MessageBox.Show("Delete this layer and its objects?", "Delete Layer", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        d.Shapes.RemoveAll(s => s.Layer == index); foreach (var s in d.Shapes) if (s.Layer > index) s.Layer--;
        d.Layers.RemoveAt(index); d.ActiveLayer = Math.Clamp(index, 0, d.Layers.Count - 1); MarkDirty(d); RefreshLayers(d);
    }
    private void ToggleLayerVisibility(PageDocument d) { if (d.ActiveLayer < 0) return; d.Layers[d.ActiveLayer].Visible = !d.Layers[d.ActiveLayer].Visible; MarkDirty(d); RefreshLayers(d); d.Canvas.Invalidate(); }
    private void ToggleLayerLock(PageDocument d) { d.Layers[d.ActiveLayer].Locked = !d.Layers[d.ActiveLayer].Locked; MarkDirty(d); RefreshLayers(d); }
    private void RefreshLayers(PageDocument d)
    {
        d.LayerList.Items.Clear(); for (int i = 0; i < d.Layers.Count; i++) { var l = d.Layers[i]; d.LayerList.Items.Add($"{(l.Visible ? "◉" : "○")} {(l.Locked ? "🔒" : "🔓")} {l.Name}"); }
        d.LayerList.SelectedIndex = Math.Clamp(d.ActiveLayer, 0, d.Layers.Count - 1);
    }
    private void RefreshPageUi()
    {
        if (pages.SelectedTab?.Tag is not PageDocument d) return;
        statusZoom.Text = $"{d.Zoom * 100:0}%"; statusCount.Text = "Objects: " + d.Shapes.Count;
        statusText.Text = d.Dirty ? d.Name + " • Unsaved changes" : d.Name;
        RefreshLayers(d); d.Canvas.Invalidate();
    }

    private List<ShapeData> Snapshot(PageDocument d) => d.Shapes.Select(s => s.ToData()).ToList();
    private void SaveUndo(PageDocument d) { d.Undo.Push(Snapshot(d)); d.Redo.Clear(); }
    private void Restore(PageDocument d, List<ShapeData> data) { d.Shapes.Clear(); d.Shapes.AddRange(data.Select(Shape.FromData)); d.Selected = null; d.SelectedMany.Clear(); d.Canvas.Invalidate(); }
    private void Undo() { var d = Current; if (d.Undo.Count == 0) return; d.Redo.Push(Snapshot(d)); Restore(d, d.Undo.Pop()); MarkDirty(d); }
    private void Redo() { var d = Current; if (d.Redo.Count == 0) return; d.Undo.Push(Snapshot(d)); Restore(d, d.Redo.Pop()); MarkDirty(d); }
    private void MarkDirty(PageDocument d) { d.Dirty = true; if (d.Tab != null) d.Tab.Text = d.Name + " *"; }
    private List<Shape> SelectedObjects(PageDocument d) => d.SelectedMany.Count > 0 ? d.SelectedMany.ToList() : d.Selected == null ? new List<Shape>() : new List<Shape> { d.Selected };
    private void DeleteSelected() { var d = Current; var list = SelectedObjects(d); if (list.Count == 0) return; if (MessageBox.Show($"Delete {list.Count} selected object(s)?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return; SaveUndo(d); foreach (var s in list) d.Shapes.Remove(s); d.Selected = null; d.SelectedMany.Clear(); MarkDirty(d); d.Canvas.Invalidate(); RefreshPageUi(); }
    private void Copy() { clipboard.Clear(); clipboard.AddRange(SelectedObjects(Current).Select(s => s.ToData())); SetStatus("Copied " + clipboard.Count + " object(s)"); }
    private void Paste() { var d = Current; if (clipboard.Count == 0) return; SaveUndo(d); d.SelectedMany.Clear(); foreach (var data in clipboard) { var s = Shape.FromData(data); s.Move(20, 20); s.Layer = d.ActiveLayer; d.Shapes.Add(s); d.SelectedMany.Add(s); } d.Selected = d.SelectedMany.FirstOrDefault(); MarkDirty(d); d.Canvas.Invalidate(); }
    private void Duplicate() { Copy(); Paste(); }
    private void SelectAll() { var d = Current; d.SelectedMany.Clear(); d.SelectedMany.AddRange(d.Shapes.Where(s => s.Visible)); d.Selected = d.SelectedMany.FirstOrDefault(); d.Canvas.Invalidate(); }
    private void RotateSelected(float angle) { var d = Current; var list = SelectedObjects(d); if (list.Count == 0) return; SaveUndo(d); foreach (var s in list) s.Rotate(angle); MarkDirty(d); d.Canvas.Invalidate(); }
    private void ChooseColor(bool border) { using var dialog = new ColorDialog { FullOpen = true, Color = border ? borderColor : fillColor }; if (dialog.ShowDialog() != DialogResult.OK) return; if (border) borderColor = dialog.Color; else fillColor = dialog.Color; var d = Current; var list = SelectedObjects(d); if (list.Count > 0) { SaveUndo(d); foreach (var s in list) { if (border) s.BorderColor = dialog.Color; else s.FillColor = dialog.Color; } MarkDirty(d); } d.Canvas.Invalidate(); }
    private void SetZoom(float zoom) { var d = Current; d.Zoom = Math.Clamp(zoom, .25f, 4f); d.Canvas.Invalidate(); RefreshPageUi(); }
    private void FitToWindow() { var d = Current; if (d.Shapes.Count == 0) { SetZoom(1); return; } var bounds = d.Shapes.Select(s => s.Bounds).Aggregate(RectangleF.Union); d.Zoom = Math.Clamp(Math.Min((d.Canvas.ClientSize.Width - 40) / Math.Max(1, bounds.Width), (d.Canvas.ClientSize.Height - 40) / Math.Max(1, bounds.Height)), .25f, 4f); d.Canvas.Invalidate(); RefreshPageUi(); }
    private void ClearCurrentPage() { var d = Current; if (d.Shapes.Count == 0) return; if (MessageBox.Show("Clear all objects on this page?", "Clear Page", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return; SaveUndo(d); d.Shapes.Clear(); d.Selected = null; d.SelectedMany.Clear(); MarkDirty(d); d.Canvas.Invalidate(); RefreshPageUi(); }
    private void ClearAllPages() { if (MessageBox.Show("Clear every object on every page? This affects all open pages.", "Clear All Pages", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return; foreach (TabPage tab in pages.TabPages) { var d = (PageDocument)tab.Tag!; SaveUndo(d); d.Shapes.Clear(); d.Selected = null; d.SelectedMany.Clear(); MarkDirty(d); d.Canvas.Invalidate(); } RefreshPageUi(); }

    private sealed class ProjectFile { public int Version { get; set; } = 1; public string PageName { get; set; } = "Page"; public List<ShapeData> Shapes { get; set; } = new(); public List<LayerInfo> Layers { get; set; } = new(); }
    private void SaveProject(bool saveAs)
    {
        var d = Current; if (saveAs || string.IsNullOrWhiteSpace(d.FilePath)) { using var dialog = new SaveFileDialog { Filter = "Graphics Editor Project (*.gef)|*.gef", FileName = d.Name + ".gef" }; if (dialog.ShowDialog() != DialogResult.OK) return; d.FilePath = dialog.FileName; }
        try
        {
            var project = new ProjectFile { PageName = d.Name, Shapes = Snapshot(d), Layers = d.Layers };
            var json = JsonSerializer.Serialize(project, new JsonSerializerOptions { WriteIndented = true });
            var temp = d.FilePath + ".tmp";
            File.WriteAllText(temp, json);
            File.Move(temp, d.FilePath, true);

            // Keep the editable GEF project and create a Paint-compatible PNG beside it.
            string pngPath = Path.ChangeExtension(d.FilePath, ".png");
            using (var bmp = new Bitmap(Math.Max(1, d.Canvas.ClientSize.Width), Math.Max(1, d.Canvas.ClientSize.Height)))
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(d.Zoom, d.Zoom);
                foreach (var shape in d.Shapes)
                    if (shape.Visible && shape.Layer >= 0 && shape.Layer < d.Layers.Count && d.Layers[shape.Layer].Visible)
                        shape.Draw(g);
                bmp.Save(pngPath, System.Drawing.Imaging.ImageFormat.Png);
            }

            d.Dirty = false;
            d.Tab.Text = d.Name;
            SetStatus("Saved " + Path.GetFileName(d.FilePath) + " and " + Path.GetFileName(pngPath));
            RefreshPageUi();
        }
        catch (Exception ex) { MessageBox.Show("Save failed: " + ex.Message, "Save", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
    private void OpenProject()
    {
        using var dialog = new OpenFileDialog { Filter = "Graphics Editor Project (*.gef)|*.gef|JSON files (*.json)|*.json" }; if (dialog.ShowDialog() != DialogResult.OK) return;
        try { var p = JsonSerializer.Deserialize<ProjectFile>(File.ReadAllText(dialog.FileName)); if (p == null) throw new InvalidDataException("The project file is empty or invalid."); CreatePage(false); var d = Current; d.Name = string.IsNullOrWhiteSpace(p.PageName) ? Path.GetFileNameWithoutExtension(dialog.FileName) : p.PageName; d.Tab.Text = d.Name; d.FilePath = dialog.FileName; d.Layers.Clear(); d.Layers.AddRange(p.Layers.Count > 0 ? p.Layers : new List<LayerInfo> { new() }); d.Shapes.AddRange(p.Shapes.Select(Shape.FromData)); d.ActiveLayer = 0; d.Dirty = false; RefreshPageUi(); SetStatus("Opened " + Path.GetFileName(dialog.FileName)); }
        catch (Exception ex) { MessageBox.Show("Open failed: " + ex.Message, "Open", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
    private bool SaveChangesBeforeClose(PageDocument d)
    {
        if (!d.Dirty) return true;
        var answer = MessageBox.Show($"Save changes to '{d.Name}' before closing?", "Unsaved Changes", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
        if (answer == DialogResult.Cancel) return false;
        if (answer == DialogResult.No) return true;
        var previous = pages.SelectedTab; pages.SelectedTab = d.Tab; SaveProject(false); bool saved = !d.Dirty; if (previous != null && pages.TabPages.Contains(previous)) pages.SelectedTab = previous; return saved;
    }
    private void CloseCurrentPage() { var d = Current; if (!SaveChangesBeforeClose(d)) return; pages.TabPages.Remove(d.Tab); if (pages.TabCount == 0) CreatePage(false); }
    private void MainFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (closing) return;
        foreach (TabPage tab in pages.TabPages) if (!SaveChangesBeforeClose((PageDocument)tab.Tag!)) { e.Cancel = true; return; }
        closing = true; animationTimer.Stop();
    }
    private void ExportImage(string format)
    {
        var d = Current; string ext = format.ToLowerInvariant() switch { "jpeg" => "jpg", _ => format.ToLowerInvariant() };
        using var dialog = new SaveFileDialog { Filter = $"{format} Image (*.{ext})|*.{ext}", FileName = d.Name + "." + ext }; if (dialog.ShowDialog() != DialogResult.OK) return;
        try { using var bmp = new Bitmap(Math.Max(1, d.Canvas.ClientSize.Width), Math.Max(1, d.Canvas.ClientSize.Height)); using (var g = Graphics.FromImage(bmp)) { g.Clear(Color.White); g.SmoothingMode = SmoothingMode.AntiAlias; g.ScaleTransform(d.Zoom, d.Zoom); foreach (var s in d.Shapes) if (s.Layer < d.Layers.Count && d.Layers[s.Layer].Visible) s.Draw(g); } var imageFormat = ext switch { "jpg" => System.Drawing.Imaging.ImageFormat.Jpeg, "tif" => System.Drawing.Imaging.ImageFormat.Tiff, "bmp" => System.Drawing.Imaging.ImageFormat.Bmp, _ => System.Drawing.Imaging.ImageFormat.Png }; bmp.Save(dialog.FileName, imageFormat); SetStatus("Exported " + Path.GetFileName(dialog.FileName)); }
        catch (Exception ex) { MessageBox.Show("Export failed: " + ex.Message); }
    }
    private void ImportImage()
    {
        using var dialog = new OpenFileDialog { Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff" }; if (dialog.ShowDialog() != DialogResult.OK) return;
        try { var d = Current; using var image = Image.FromFile(dialog.FileName); SaveUndo(d); var s = new ImageShape(20, 20, image.Width, image.Height, image) { Layer = d.ActiveLayer }; d.Shapes.Add(s); d.Selected = s; d.SelectedMany.Clear(); d.SelectedMany.Add(s); MarkDirty(d); d.Canvas.Invalidate(); }
        catch (Exception ex) { MessageBox.Show("Image import failed: " + ex.Message); }
    }

    private void StartAnimation(string kind)
    {
        var d = Current; if (d.Selected == null) { MessageBox.Show("Select one object to animate."); return; }
        if (d.Selected.Layer < 0 || d.Selected.Layer >= d.Layers.Count || d.Layers[d.Selected.Layer].Locked) { MessageBox.Show("The selected object's layer is locked or unavailable."); return; }
        StopAnimation(); d.Animation = kind; d.AnimationStep = 0; d.PathDirection = 1; animationTimer.Start(); SetStatus("Animating selected object: " + kind);
    }
    private void AnimationTick(object? sender, EventArgs e)
    {
        if (pages.SelectedTab?.Tag is not PageDocument d || d.Selected == null) { StopAnimation(); return; }
        d.AnimationStep += .04f;
        switch (d.Animation)
        {
            case "move": d.Selected.Move(2, 0); break;
            case "path": d.Selected.Move(2 * d.PathDirection, (float)Math.Sin(d.AnimationStep) * 1.5f); if (d.Selected.X > d.Canvas.Width / d.Zoom - d.Selected.Width || d.Selected.X < 0) d.PathDirection *= -1; break;
            case "rotate": d.Selected.Rotate(3); break;
            case "scale": float factor = 1 + (float)Math.Sin(d.AnimationStep) * .01f; d.Selected.Resize(d.Selected.Width * factor, d.Selected.Height * factor); break;
        }
        MarkDirty(d); d.Canvas.Invalidate();
    }
    private void StopAnimation() { animationTimer.Stop(); if (pages.SelectedTab?.Tag is PageDocument d) d.Animation = ""; }
    private void SelectTool(string tool) { activeTool = tool; SetStatus("Tool: " + tool); }
    private void Keyboard(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.N) CreatePage(true);
        else if (e.Control && e.KeyCode == Keys.S) SaveProject(false);
        else if (e.Control && e.KeyCode == Keys.O) OpenProject();
        else if (e.Control && e.KeyCode == Keys.Z) Undo();
        else if (e.Control && e.KeyCode == Keys.Y) Redo();
        else if (e.Control && e.KeyCode == Keys.C) Copy();
        else if (e.Control && e.KeyCode == Keys.V) Paste();
        else if (e.Control && e.KeyCode == Keys.A) SelectAll();
        else if (e.KeyCode == Keys.Delete) DeleteSelected();
        else if (e.KeyCode == Keys.Escape) { Current.Drawing = Current.RegionSelecting = false; StopAnimation(); Current.Canvas.Invalidate(); }
    }
    private void ShowGuide() => MessageBox.Show("GRAPHICS EDITOR QUICK GUIDE\n\n1. Create pages using File > New Page. Each page has independent objects and layers.\n2. Choose a tool and drag on the canvas to draw.\n3. Select an object to move it; drag its lower-right handle to resize.\n4. Use Border Color, Fill Color, Width, line style and fill mode to style objects.\n5. Add, hide, lock or delete layers in the left panel.\n6. Use Grid and Snap for alignment; Symmetry mirrors new shapes.\n7. Save each page as an editable .GEF project. Open .GEF to continue editing.\n8. Export the current page to PNG, JPEG, TIFF or BMP.\n9. Ctrl+Z/Y Undo/Redo, Ctrl+C/V Copy/Paste, Delete removes selected objects.\n10. Select one object before starting an animation.", "User Guide");
    private void SetStatus(string text) { statusText.Text = text; }
}

internal sealed class TextPromptForm : Form
{
    private readonly TextBox input = new() { Dock = DockStyle.Top };
    public string Value => input.Text;
    public TextPromptForm(string title, string prompt, string initial)
    {
        Text = title; FormBorderStyle = FormBorderStyle.FixedDialog; StartPosition = FormStartPosition.CenterParent; MinimizeBox = false; MaximizeBox = false; ClientSize = new Size(330, 115);
        var label = new Label { Text = prompt, Dock = DockStyle.Top, Height = 25, TextAlign = ContentAlignment.MiddleLeft };
        input.Text = initial;
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = 80, Left = 155, Top = 72 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 80, Left = 240, Top = 72 };
        Controls.AddRange(new Control[] { input, label, ok, cancel }); AcceptButton = ok; CancelButton = cancel;
    }
}
