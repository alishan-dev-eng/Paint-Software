# Final_Semester_project — Graphics Editor

C# Windows Forms desktop project for CSC-313: HCI & Computer Graphics. Target framework: `.NET 8.0-windows`.

## Run on Windows
1. Extract the ZIP.
2. Open `Final_Semester_project.csproj` in Visual Studio 2022 or later.
3. Install the **.NET desktop development** workload and .NET 8 SDK if prompted.
4. Build the solution, then press F5.

## Implemented in this source
- Multi-page workspace using tabs. Each page has its own canvas, shapes, layers, zoom, undo/redo stack and save path.
- Per-page Save / Don't Save / Cancel confirmation when closing a changed page; exit checks every open page.
- Editable native `.gef` project format (JSON data with page name, layers, shape geometry and style). Image bytes are embedded so imported images can be restored.
- Independent layers per page: add, delete, show/hide, lock/unlock and active layer selection.
- Double-buffered canvas with centralized paint handling to reduce flicker; animation operates on the selected shape only.
- Line, triangle, rectangle, rounded rectangle, square, circle, ellipse, regular polygon, quadrilateral; line/circle/ellipse raster algorithms are included in `Algorithms/DrawingAlgorithms.cs`.
- Border/fill colors, width, solid/dotted/dashed/dash-dot borders, solid/pattern/linear/radial fill.
- Select, region select, move, resize, rotate, copy, paste, duplicate, delete, undo/redo.
- Zoom levels, fit-to-content zoom, grid, snap-to-grid and symmetry mode.
- Translation, rotation, scaling and simple horizontal path animation; pause/resume/stop.
- Image import; PNG, JPEG, TIFF and BMP export.
- Keyboard shortcuts, status bar, delete confirmation and user guide.

## Important verification note
This workspace does not contain the Windows .NET SDK or a C# compiler, so a Windows Forms build/runtime test could not be run here. Open the project in Visual Studio on Windows and build it before submission. Please report any compiler error verbatim and I can correct it.

## Remaining rubric work / known limitations
- The Polygon tool currently creates a regular polygon template; interactive vertex placement/editing is not yet included.
- Shape presets are offered through polygon/shape tools, but a separate reusable Shape Library panel is not yet included.
- Custom brush presets are not yet included.
- DDA, Bresenham line, midpoint circle and midpoint ellipse algorithms are present; the current line/circle/ellipse renderers use Bresenham or midpoint algorithms, not a selectable algorithm switch for every primitive.
- Path animation is a simple reversing horizontal path, not a user-drawn path editor.
- Selection and resizing use axis-aligned bounds; rotated-shape hit testing and multi-object group dragging need further refinement.
- Import supports raster images; PDF/SVG import is not included.
- The assignment asks for SRS, design diagrams, user manual, final report and presentation as separate deliverables; these are not part of this source-code ZIP.
