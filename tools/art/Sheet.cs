using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.Linq; using System.Runtime.InteropServices;
public static class Sheet
{
    static int[] Load(string path, out int w, out int h)
    {
        using (var src = new Bitmap(path)) { w = src.Width; h = src.Height;
            var bmp = src.Clone(new Rectangle(0, 0, w, h), PixelFormat.Format32bppArgb);
            var d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var px = new int[w * h]; Marshal.Copy(d.Scan0, px, 0, px.Length); bmp.UnlockBits(d); bmp.Dispose(); return px; }
    }
    static bool On(int p) { return ((p >> 24) & 255) > 40; }
    // 시트 전체의 가로줄 투영: 내용 있는 띠들
    public static string Bands(string path)
    {
        int w, h; var px = Load(path, out w, out h);
        var list = new List<string>(); int start = -1;
        for (int y = 0; y < h; y++) { int c = 0; for (int x = 0; x < w; x++) if (On(px[y * w + x])) c++;
            if (c > 2 && start < 0) start = y; else if (c <= 2 && start >= 0) { list.Add(start + "-" + (y - 1)); start = -1; } }
        if (start >= 0) list.Add(start + "-" + (h - 1));
        return list.Count + "개: " + string.Join(", ", list);
    }
    // 띠 하나 안의 세로 투영: 내용 있는 칸 구간들
    public static string Columns(string path, int y0, int y1)
    {
        int w, h; var px = Load(path, out w, out h);
        var list = new List<string>(); int start = -1;
        for (int x = 0; x < w; x++) { int c = 0; for (int y = y0; y <= y1; y++) if (On(px[y * w + x])) c++;
            if (c > 0 && start < 0) start = x; else if (c == 0 && start >= 0) { if (x - start > 6) list.Add(start + "-" + (x - 1)); start = -1; } }
        if (start >= 0) list.Add(start + "-" + (w - 1));
        return list.Count + "개: " + string.Join(", ", list);
    }
}
public static class Repack
{
    // 줄마다 실제 바닥선(bottoms[r])을 기준으로 잘라, 264×112 칸에 바닥 y=baseY, 가로로 shiftX만큼 옮겨 다시 놓는다.
    public static string Run(string src, string dst, int[] bottoms, int cols, int cellW, int cellH, int above, int below, int baseY, int shiftX, int frames)
    {
        using (var input = new Bitmap(src))
        using (var output = new Bitmap(cols * cellW, bottoms.Length * cellH, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(output))
        {
            g.Clear(Color.Transparent);
            g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
            int n = 0;
            for (int r = 0; r < bottoms.Length; r++)
                for (int c = 0; c < cols; c++)
                {
                    if (r * cols + c >= frames) continue;
                    var from = new Rectangle(c * cellW, bottoms[r] - above, cellW, above + below);
                    from.Intersect(new Rectangle(0, 0, input.Width, input.Height));
                    int dy = r * cellH + baseY - above + (from.Y - (bottoms[r] - above));
                    var to = new Rectangle(c * cellW + shiftX, dy, from.Width, from.Height);
                    var cell = new Rectangle(c * cellW, r * cellH, cellW, cellH);
                    var clip = Rectangle.Intersect(to, cell);
                    if (clip.Width <= 0 || clip.Height <= 0) continue;
                    var srcClip = new Rectangle(from.X + (clip.X - to.X), from.Y + (clip.Y - to.Y), clip.Width, clip.Height);
                    g.DrawImage(input, clip, srcClip, GraphicsUnit.Pixel);
                    n++;
                }
            output.Save(dst, ImageFormat.Png);
            return "칸 " + n + "개, " + output.Width + "x" + output.Height;
        }
    }
}
