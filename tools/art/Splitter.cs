using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

// 투명 합본에서 동물 덩어리(연결 성분)를 찾아 18마리를 따로 잘라낸다.
public static class Splitter
{
    public class Blob { public int Id, MinX, MinY, MaxX, MaxY, Area; public double Cx, Cy; public int Row; }

    static int[] Load(string path, out int w, out int h)
    {
        using (var src = new Bitmap(path))
        {
            w = src.Width; h = src.Height;
            var bmp = src.Clone(new Rectangle(0, 0, w, h), PixelFormat.Format32bppArgb);
            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var px = new int[w * h];
            Marshal.Copy(data.Scan0, px, 0, px.Length);
            bmp.UnlockBits(data);
            bmp.Dispose();
            return px;
        }
    }

    // 알파가 alphaMin 넘는 픽셀을 dilate만큼 넓혀 묶은 뒤 성분 번호를 매긴다(원래 픽셀만 넓이에 센다).
    static int[] Label(int[] px, int w, int h, int alphaMin, int dilate, out List<Blob> blobs)
    {
        var solid = new bool[w * h];
        for (int i = 0; i < px.Length; i++) solid[i] = ((px[i] >> 24) & 255) > alphaMin;
        // 가로·세로 분리 팽창
        var tmp = new bool[w * h]; var grown = new bool[w * h];
        for (int y = 0; y < h; y++)
        {
            int last = -100000;
            for (int x = 0; x < w; x++) { if (solid[y * w + x]) last = x; if (x - last <= dilate) tmp[y * w + x] = true; }
            last = 100000;
            for (int x = w - 1; x >= 0; x--) { if (solid[y * w + x]) last = x; if (last - x <= dilate) tmp[y * w + x] = true; }
        }
        for (int x = 0; x < w; x++)
        {
            int last = -100000;
            for (int y = 0; y < h; y++) { if (tmp[y * w + x]) last = y; if (y - last <= dilate) grown[y * w + x] = true; }
            last = 100000;
            for (int y = h - 1; y >= 0; y--) { if (tmp[y * w + x]) last = y; if (last - y <= dilate) grown[y * w + x] = true; }
        }
        var label = new int[w * h];
        blobs = new List<Blob>();
        var stack = new Stack<int>();
        int next = 0;
        for (int start = 0; start < w * h; start++)
        {
            if (!grown[start] || label[start] != 0) continue;
            next++;
            var b = new Blob { Id = next, MinX = w, MinY = h, MaxX = 0, MaxY = 0 };
            double sx = 0, sy = 0;
            label[start] = next; stack.Push(start);
            while (stack.Count > 0)
            {
                int p = stack.Pop(), x = p % w, y = p / w;
                if (solid[p])
                {
                    b.Area++; sx += x; sy += y;
                    if (x < b.MinX) b.MinX = x; if (x > b.MaxX) b.MaxX = x;
                    if (y < b.MinY) b.MinY = y; if (y > b.MaxY) b.MaxY = y;
                }
                if (x > 0 && grown[p - 1] && label[p - 1] == 0) { label[p - 1] = next; stack.Push(p - 1); }
                if (x < w - 1 && grown[p + 1] && label[p + 1] == 0) { label[p + 1] = next; stack.Push(p + 1); }
                if (y > 0 && grown[p - w] && label[p - w] == 0) { label[p - w] = next; stack.Push(p - w); }
                if (y < h - 1 && grown[p + w] && label[p + w] == 0) { label[p + w] = next; stack.Push(p + w); }
            }
            if (b.Area > 0) { b.Cx = sx / b.Area; b.Cy = sy / b.Area; blobs.Add(b); }
        }
        return label;
    }

    public static string Report(string path, int alphaMin, int dilate, int minArea)
    {
        int w, h;
        var px = Load(path, out w, out h);
        List<Blob> blobs;
        Label(px, w, h, alphaMin, dilate, out blobs);
        var big = blobs.Where(b => b.Area >= minArea).OrderByDescending(b => b.Area).ToList();
        var small = blobs.Where(b => b.Area < minArea).ToList();
        return string.Format("{0}x{1} 덩어리 {2}개 (작은 조각 {3}개, 작은 조각 합 {4}px) 넓이 최소 {5} 최대 {6}",
            w, h, big.Count, small.Count, small.Sum(b => b.Area), big.Count > 0 ? big.Min(b => b.Area) : 0, big.Count > 0 ? big.Max(b => b.Area) : 0);
    }

    // 18마리를 행 우선(왼쪽 위부터)으로 잘라 저장한다. 같은 합본의 그림은 모두 같은 캔버스 크기로, 가로 가운데·발끝 아래 맞춤.
    public static string Split(string path, string outDir, string prefix, int alphaMin, int dilate, int minArea, int rows, int maxSide)
    {
        int w, h;
        var px = Load(path, out w, out h);
        List<Blob> blobs;
        var label = Label(px, w, h, alphaMin, dilate, out blobs);
        var big = blobs.Where(b => b.Area >= minArea).ToList();
        if (big.Count != 18) return "실패: 덩어리 " + big.Count + "개";
        // 행 나누기: 세로 중심으로 정렬해 rows줄로 자른다(줄마다 18/rows마리).
        int perRow = 18 / rows;
        var ordered = new List<Blob>();
        var byY = big.OrderBy(b => b.Cy).ToList();
        for (int r = 0; r < rows; r++) ordered.AddRange(byY.Skip(r * perRow).Take(perRow).OrderBy(b => b.Cx));
        // 작은 조각(수염 끝 등)은 가장 가까운 큰 덩어리에 붙인다.
        var owner = new Dictionary<int, int>();
        foreach (var b in big) owner[b.Id] = b.Id;
        foreach (var s in blobs.Where(b => b.Area < minArea))
        {
            var near = big.OrderBy(b => Math.Pow(Math.Max(0, Math.Max(b.MinX - s.Cx, s.Cx - b.MaxX)), 2) + Math.Pow(Math.Max(0, Math.Max(b.MinY - s.Cy, s.Cy - b.MaxY)), 2)).First();
            double gap = Math.Max(Math.Max(0, Math.Max(near.MinX - s.Cx, s.Cx - near.MaxX)), Math.Max(0, Math.Max(near.MinY - s.Cy, s.Cy - near.MaxY)));
            if (gap > 40) continue; // 멀리 떨어진 얼룩은 버린다
            owner[s.Id] = near.Id;
            near.MinX = Math.Min(near.MinX, s.MinX); near.MaxX = Math.Max(near.MaxX, s.MaxX);
            near.MinY = Math.Min(near.MinY, s.MinY); near.MaxY = Math.Max(near.MaxY, s.MaxY);
        }
        const int pad = 6;
        int cw = ordered.Max(b => b.MaxX - b.MinX + 1) + pad * 2, ch = ordered.Max(b => b.MaxY - b.MinY + 1) + pad * 2;
        double scale = Math.Min(1.0, (double)maxSide / Math.Max(cw, ch));
        int ow = (int)Math.Round(cw * scale), oh = (int)Math.Round(ch * scale);
        Directory.CreateDirectory(outDir);
        var lines = new List<string>();
        for (int k = 0; k < ordered.Count; k++)
        {
            var b = ordered[k];
            using (var canvas = new Bitmap(cw, ch, PixelFormat.Format32bppArgb))
            {
                var data = canvas.LockBits(new Rectangle(0, 0, cw, ch), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                var outPx = new int[cw * ch];
                int bw = b.MaxX - b.MinX + 1;
                int ox = (cw - bw) / 2 - b.MinX, oy = ch - pad - 1 - b.MaxY;
                for (int y = b.MinY; y <= b.MaxY; y++)
                    for (int x = b.MinX; x <= b.MaxX; x++)
                    {
                        int p = y * w + x, l = label[p];
                        if (l == 0) continue;
                        int o;
                        if (!owner.TryGetValue(l, out o) || o != b.Id) continue;
                        outPx[(y + oy) * cw + (x + ox)] = px[p];
                    }
                Marshal.Copy(outPx, 0, data.Scan0, outPx.Length);
                canvas.UnlockBits(data);
                string file = Path.Combine(outDir, string.Format("{0}-{1:D2}.png", prefix, k + 1));
                if (scale < 1)
                    using (var small = new Bitmap(ow, oh, PixelFormat.Format32bppArgb))
                    using (var g = Graphics.FromImage(small))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                        g.DrawImage(canvas, 0, 0, ow, oh);
                        small.Save(file, ImageFormat.Png);
                    }
                else canvas.Save(file, ImageFormat.Png);
            }
        }
        return string.Format("완료 {0}장 {1}x{2}", ordered.Count, ow, oh);
    }
}
