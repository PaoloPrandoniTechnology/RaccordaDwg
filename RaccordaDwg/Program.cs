using Point = System.Drawing.Point;
using Color = System.Drawing.Color;

using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using CSMath;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--selftest") return SelfTest();

        ApplicationConfiguration.Initialize();
        Application.Run(BuildForm());
        return 0;
    }

    static Form BuildForm()
    {
        var form = new Form
        {
            Text = "Raccorda DWG", FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false,
            StartPosition = FormStartPosition.CenterScreen, ClientSize = new Size(480, 190), Font = new Font("Segoe UI", 9.5f),
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath),
        };
        var lblFile = new Label { Text = "Disegno DWG:", Location = new Point(16, 22), AutoSize = true };
        var txtFile = new TextBox { Location = new Point(120, 18), Width = 250, ReadOnly = true };
        var btnBrowse = new Button { Text = "Sfoglia…", Location = new Point(380, 16), Width = 84 };
        var lblR = new Label { Text = "Raggio:", Location = new Point(16, 62), AutoSize = true };
        var numR = new NumericUpDown { Location = new Point(120, 58), Width = 100, DecimalPlaces = 3, Minimum = 0.001m, Maximum = 1000000m, Value = 1m, Increment = 0.5m };
        var btnGo = new Button { Text = "Raccorda e salva…", Location = new Point(120, 100), Width = 180, Height = 34, Enabled = false };
        var lblStatus = new Label { Location = new Point(16, 148), Size = new Size(450, 36), ForeColor = Color.DimGray, Text = "Scegli un disegno DWG." };
        form.Controls.AddRange(new Control[] { lblFile, txtFile, btnBrowse, lblR, numR, btnGo, lblStatus });
        form.AcceptButton = btnGo;

        btnBrowse.Click += (_, _) =>
        {
            using var open = new OpenFileDialog { Title = "Scegli il disegno DWG", Filter = "Disegni DWG (*.dwg)|*.dwg" };
            if (open.ShowDialog(form) != DialogResult.OK) return;
            txtFile.Text = open.FileName;
            btnGo.Enabled = true;
            lblStatus.Text = "Imposta il raggio e premi \"Raccorda e salva…\".";
        };

        btnGo.Click += (_, _) =>
        {
            string src = txtFile.Text;
            using var save = new SaveFileDialog
            {
                Title = "Salva il disegno raccordato", Filter = "Disegni DWG (*.dwg)|*.dwg",
                InitialDirectory = Path.GetDirectoryName(src),
                FileName = Path.GetFileNameWithoutExtension(src) + "_raccordato.dwg",
            };
            if (save.ShowDialog(form) != DialogResult.OK) return;
            form.UseWaitCursor = true; lblStatus.Text = "Elaborazione in corso…"; form.Refresh();
            try
            {
                CadDocument doc = DwgReader.Read(src);
                var (done, skipped) = Fillet.Apply(doc, (double)numR.Value);
                DwgWriter.Write(save.FileName, doc);
                lblStatus.ForeColor = Color.DarkGreen;
                lblStatus.Text = $"Salvato {Path.GetFileName(save.FileName)}\nVertici raccordati: {done} — saltati: {skipped} (segmento troppo corto o rette allineate)";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.DarkRed; lblStatus.Text = "Errore.";
                MessageBox.Show(form, "Errore: " + ex.Message, "Raccorda DWG", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { form.UseWaitCursor = false; }
        };
        return form;
    }

    // Builds a test DWG, fillets it, saves, reads it back and checks the result.
    static int SelfTest()
    {
        var doc = new CadDocument();
        // square made of 4 separate lines 10x10 -> 4 fillets
        XYZ[] sq = { new(0, 0, 0), new(10, 0, 0), new(10, 10, 0), new(0, 10, 0) };
        for (int i = 0; i < 4; i++) doc.Entities.Add(new Line { StartPoint = sq[i], EndPoint = sq[(i + 1) % 4] });
        // open L polyline -> 1 fillet; closed triangle -> 3 fillets
        var pl = new LwPolyline(); foreach (var p in new[] { new XY(20, 0), new XY(30, 0), new XY(30, 10) }) pl.Vertices.Add(new LwPolyline.Vertex(p)); doc.Entities.Add(pl);
        var tri = new LwPolyline { IsClosed = true }; foreach (var p in new[] { new XY(40, 0), new XY(60, 0), new XY(50, 15) }) tri.Vertices.Add(new LwPolyline.Vertex(p)); doc.Entities.Add(tri);
        // collinear lines -> skipped; too short segment -> skipped
        doc.Entities.Add(new Line { StartPoint = new(0, 20, 0), EndPoint = new(5, 20, 0) });
        doc.Entities.Add(new Line { StartPoint = new(5, 20, 0), EndPoint = new(10, 20, 0) });
        doc.Entities.Add(new Line { StartPoint = new(0, 30, 0), EndPoint = new(0.5, 30, 0) });
        doc.Entities.Add(new Line { StartPoint = new(0.5, 30, 0), EndPoint = new(0.5, 40, 0) });

        string tmp = Path.Combine(Path.GetTempPath(), "raccorda_selftest.dwg");
        var (done, skipped) = Fillet.Apply(doc, 2);
        DwgWriter.Write(tmp, doc);
        var back = DwgReader.Read(tmp);
        var arcs = back.Entities.OfType<Arc>().ToList();
        var lines = back.Entities.OfType<Line>().ToList();
        var pls = back.Entities.OfType<LwPolyline>().ToList();

        bool ok = done == 8 && skipped == 2 && arcs.Count == 4
            && arcs.All(a => Math.Abs(a.Radius - 2) < 1e-9)
            && lines.Any(l => Math.Abs(l.StartPoint.X - 2) < 1e-9 && Math.Abs(l.EndPoint.X - 8) < 1e-9 && Math.Abs(l.StartPoint.Y) < 1e-9)
            && pls.Any(p => p.Vertices.Count == 4) && pls.Any(p => p.Vertices.Count == 6)
            && arcs.Any(a => Math.Abs(a.Center.X - 8) < 1e-9 && Math.Abs(a.Center.Y - 2) < 1e-9);
        Console.WriteLine($"done={done} skipped={skipped} arcs={arcs.Count} -> {(ok ? "OK" : "FAIL")}");
        foreach (var a in arcs) Console.WriteLine($"  arc c=({a.Center.X:0.###},{a.Center.Y:0.###}) {a.StartAngle * 180 / Math.PI:0.#}->{a.EndAngle * 180 / Math.PI:0.#}");
        foreach (var p in pls) Console.WriteLine("  pl " + string.Join(" ", p.Vertices.Select(v => $"({v.Location.X:0.###},{v.Location.Y:0.###} b{v.Bulge:0.###})")));
        return ok ? 0 : 1;
    }
}

static class Fillet
{
    const double Eps = 1e-9;

    // Corner at p, legs toward a and b. Returns tangent points, arc center, sweep and turn sign (+1 = left turn going a->p->b).
    static bool Corner(XY p, XY a, XY b, double r, double maxA, double maxB,
        out double t, out XY t1, out XY t2, out XY c, out double sweep, out int turn)
    {
        t = 0; t1 = t2 = c = default; sweep = 0; turn = 0;
        XY u1 = a - p, u2 = b - p;
        double l1 = Len(u1), l2 = Len(u2);
        if (l1 < Eps || l2 < Eps) return false;
        u1 /= l1; u2 /= l2;
        double theta = Math.Acos(Math.Clamp(u1.X * u2.X + u1.Y * u2.Y, -1, 1));
        if (theta < 1e-6 || Math.PI - theta < 1e-6) return false; // collinear legs
        t = r / Math.Tan(theta / 2);
        if (t > maxA + Eps || t > maxB + Eps) return false;
        t1 = p + u1 * t; t2 = p + u2 * t;
        XY bis = (u1 + u2); bis /= Len(bis);
        c = p + bis * (r / Math.Sin(theta / 2));
        sweep = Math.PI - theta;
        XY din = p - a; // travel direction into the corner
        turn = din.X * u2.Y - din.Y * u2.X > 0 ? 1 : -1;
        return true;
    }

    static XY Xy(XYZ v) => new(v.X, v.Y);
    static double Len(XY v) => Math.Sqrt(v.X * v.X + v.Y * v.Y);

    public static (int done, int skipped) Apply(CadDocument doc, double r)
    {
        int done = 0, skipped = 0;

        // --- LINE: corners where exactly two line endpoints meet
        var lines = doc.Entities.OfType<Line>().ToList();
        // shortcut: endpoints matched by rounding to 1e-6, points straddling a grid cell are missed; upgrade to spatial search if needed
        string Key(XYZ v) => $"{Math.Round(v.X, 6)};{Math.Round(v.Y, 6)}";
        var nodes = new Dictionary<string, List<(Line l, bool start)>>();
        foreach (var l in lines)
            foreach (var (pt, s) in new[] { (l.StartPoint, true), (l.EndPoint, false) })
            {
                if (!nodes.TryGetValue(Key(pt), out var list)) nodes[Key(pt)] = list = new();
                list.Add((l, s));
            }

        var trim = lines.ToDictionary(l => l, l => new double[2]); // [0]=trim at start, [1]=trim at end
        var newPts = new Dictionary<Line, XYZ[]>();
        foreach (var l in lines) newPts[l] = new[] { l.StartPoint, l.EndPoint };

        foreach (var n in nodes.Values)
        {
            if (n.Count != 2 || n[0].l == n[1].l) continue;
            var (la, sa) = n[0]; var (lb, sb) = n[1];
            XYZ p3 = sa ? la.StartPoint : la.EndPoint;
            XY p = Xy(p3), a = Xy(sa ? la.EndPoint : la.StartPoint), b = Xy(sb ? lb.EndPoint : lb.StartPoint);
            double lenA = Len(a - p), lenB = Len(b - p);
            double maxA = lenA - trim[la][sa ? 1 : 0], maxB = lenB - trim[lb][sb ? 1 : 0];
            if (!Corner(p, a, b, r, maxA, maxB, out double t, out XY t1, out XY t2, out XY c, out double sweep, out int turn)) { skipped++; continue; }

            trim[la][sa ? 0 : 1] = t; trim[lb][sb ? 0 : 1] = t;
            newPts[la][sa ? 0 : 1] = new XYZ(t1.X, t1.Y, p3.Z);
            newPts[lb][sb ? 0 : 1] = new XYZ(t2.X, t2.Y, p3.Z);

            double a1 = Math.Atan2(t1.Y - c.Y, t1.X - c.X), a2 = Math.Atan2(t2.Y - c.Y, t2.X - c.X);
            // arcs run counter-clockwise: left turn goes t1->t2, right turn t2->t1
            var arc = new Arc { Center = new XYZ(c.X, c.Y, p3.Z), Radius = r, StartAngle = turn > 0 ? a1 : a2, EndAngle = turn > 0 ? a2 : a1 };
            arc.Layer = la.Layer; arc.Color = la.Color; arc.LineType = la.LineType; arc.LineWeight = la.LineWeight;
            doc.Entities.Add(arc);
            done++;
        }
        foreach (var l in lines) { l.StartPoint = newPts[l][0]; l.EndPoint = newPts[l][1]; }

        // --- LWPOLYLINE: every vertex between two straight segments
        foreach (var pl in doc.Entities.OfType<LwPolyline>().ToList())
        {
            var v = pl.Vertices.ToList();
            int n = v.Count;
            if (n < 3) continue;
            int segs = pl.IsClosed ? n : n - 1;
            var used = new double[segs];
            var outV = new List<LwPolyline.Vertex>();
            for (int i = 0; i < n; i++)
            {
                bool interior = pl.IsClosed || (i > 0 && i < n - 1);
                int prev = (i - 1 + n) % n, next = (i + 1) % n, segIn = prev, segOut = i;
                if (!interior || v[prev].Bulge != 0 || v[i].Bulge != 0) { outV.Add(v[i]); continue; }

                XY p = v[i].Location, a = v[prev].Location, b = v[next].Location;
                double maxA = Len(a - p) - used[segIn], maxB = Len(b - p) - used[segOut];
                if (!Corner(p, a, b, r, maxA, maxB, out double t, out XY t1, out XY t2, out _, out double sweep, out int turn)) { skipped++; outV.Add(v[i]); continue; }

                used[segIn] += t; used[segOut] += t;
                outV.Add(new LwPolyline.Vertex(t1) { Bulge = turn * Math.Tan(sweep / 4), StartWidth = v[i].StartWidth, EndWidth = v[i].StartWidth });
                outV.Add(new LwPolyline.Vertex(t2) { Bulge = 0, StartWidth = v[i].StartWidth, EndWidth = v[i].EndWidth });
                done++;
            }
            pl.Vertices.Clear();
            foreach (var x in outV) pl.Vertices.Add(x);
        }
        return (done, skipped);
    }
}
