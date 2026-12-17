using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;

// 이미지 생성으로 복원한 바탕을 원본 좌표에서 분리한다. 게임 코드는 참조하지 않는다.
public static class MyeongsikParts
{
    public static int[] Bounds(string file,int x,int y,int w,int h,int threshold) {
        using(Bitmap b=new Bitmap(file)) {
            int l=w,t=h,r=-1,bt=-1;
            for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                Color c=b.GetPixel(x+i,y+j);
                bool inside=threshold==0?c.A>16:(c.A>16&&c.R+c.G+c.B<threshold);
                if(inside){l=Math.Min(l,i);r=Math.Max(r,i);t=Math.Min(t,j);bt=Math.Max(bt,j);}
            }
            return new int[]{l+x,t+y,r+x,bt+y};
        }
    }
    static Bitmap source, clean, palette;
    static string output;
    public static Bitmap Crop(Bitmap b, int x,int y,int w,int h) { return b.Clone(new Rectangle(x,y,w,h), PixelFormat.Format32bppArgb); }
    static void Save(Bitmap b,string name) { b.Save(Path.Combine(output,name+".png"),ImageFormat.Png); }
    static int Clamp(double n) { return (int)Math.Max(0,Math.Min(255,n)); }
    static Bitmap Cut(int x,int y,int w,int h, int threshold)
    {
        Bitmap b=Crop(clean,x,y,w,h);
        // 각 줄에서 외곽선의 양 끝을 찾는다. 글자 제거본의 닫힌 외곽선 안쪽만 남긴다.
        for(int j=0;j<h;j++) {
            int left=w,right=-1;
            for(int i=0;i<w;i++) { Color c=b.GetPixel(i,j); if(c.R+c.G+c.B<threshold) {left=Math.Min(left,i);right=i;} }
            for(int i=0;i<w;i++) if(i<left || i>right) b.SetPixel(i,j,Color.Transparent);
        }
        return b;
    }
    static GraphicsPath Round(float x,float y,float w,float h,float r)
    {
        GraphicsPath p=new GraphicsPath(); float d=r*2;
        p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
        p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
    }
    static Bitmap MaskRound(Bitmap b,float inset,float radius)
    {
        Bitmap m=new Bitmap(b.Width,b.Height,PixelFormat.Format32bppArgb);
        using(Graphics g=Graphics.FromImage(m)) {g.SmoothingMode=SmoothingMode.AntiAlias;using(GraphicsPath p=Round(inset,inset,b.Width-2*inset,b.Height-2*inset,radius))g.FillPath(Brushes.White,p);}
        for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++) {Color c=b.GetPixel(x,y);b.SetPixel(x,y,Color.FromArgb(m.GetPixel(x,y).A,c.R,c.G,c.B));}
        m.Dispose();return b;
    }
    static void Icon(string name,int x,int y,int w,int h)
    {
        Bitmap symbol=new Bitmap(w,h,PixelFormat.Format32bppArgb);
        bool[,] keep=new bool[w,h];
        for(int j=0;j<h;j++)for(int i=0;i<w;i++) {
            Color a=source.GetPixel(x+i,y+j), b=clean.GetPixel(x+i,y+j);
            int delta=Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B);
            keep[i,j]=delta>85;
        }
        // 작은 복원 잡음을 제외하고 본 기호 덩어리만 보존한다.
        bool[,] seen=new bool[w,h];
        for(int j=0;j<h;j++)for(int i=0;i<w;i++) if(keep[i,j]&&!seen[i,j]) {
            var q=new System.Collections.Generic.List<Point>(); q.Add(new Point(i,j));seen[i,j]=true;
            for(int k=0;k<q.Count;k++)for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++) {
                int xx=q[k].X+dx,yy=q[k].Y+dy;
                if(xx>=0&&yy>=0&&xx<w&&yy<h&&keep[xx,yy]&&!seen[xx,yy]) {seen[xx,yy]=true;q.Add(new Point(xx,yy));}
            }
            if(q.Count>=12)foreach(Point p in q)symbol.SetPixel(p.X,p.Y,source.GetPixel(x+p.X,y+p.Y));
        }
        // 별 내부와 태극의 어두운 반쪽도 기호의 일부이므로 함께 남긴다.
        if(name=="icon-star") {
            for(int j=0;j<h;j++){int l=w,r=-1;for(int i=0;i<w;i++)if(symbol.GetPixel(i,j).A>0){l=Math.Min(l,i);r=i;}for(int i=l;i<=r;i++)symbol.SetPixel(i,j,source.GetPixel(x+i,y+j));}
        }
        if(name=="icon-taegeuk") {
            using(Graphics g=Graphics.FromImage(symbol)){g.Clear(Color.Transparent);}
            for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                double dx=(i-19.5)/17.5,dy=(j-18.5)/17.5;
                double edge=(1-Math.Sqrt(dx*dx+dy*dy))*17.5;
                if(edge>0){Color c=source.GetPixel(x+i,y+j);symbol.SetPixel(i,j,Color.FromArgb(Clamp(edge*255),c.R,c.G,c.B));}
            }
        }
        // 원본 기호의 금빛과 짙은 윤곽을 유지하고 128 캔버스 가운데 배치한다.
        int sl=w,st=h,sr=0,sb=0;
        for(int j=0;j<h;j++)for(int i=0;i<w;i++)if(symbol.GetPixel(i,j).A>16){sl=Math.Min(sl,i);st=Math.Min(st,j);sr=Math.Max(sr,i);sb=Math.Max(sb,j);}
        Bitmap result=new Bitmap(128,128,PixelFormat.Format32bppArgb);
        int sw=sr-sl+1,sh=sb-st+1;float scale=104f/Math.Max(sw,sh);int dw=(int)Math.Round(sw*scale),dh=(int)Math.Round(sh*scale);
        using(Graphics g=Graphics.FromImage(result)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(symbol,new Rectangle((128-dw)/2,(128-dh)/2,dw,dh),new Rectangle(sl,st,sw,sh),GraphicsUnit.Pixel);}
        Save(result,name);symbol.Dispose();result.Dispose();
    }
    public static void Build(string work,string destination)
    {
        output=destination;Directory.CreateDirectory(output);
        source=new Bitmap(Path.Combine(work,"원본-명식판-요소간격정리.png"));
        clean=new Bitmap(Path.Combine(work,"중간-명식판-문자제거.png"));
        palette=new Bitmap(Path.Combine(work,"중간-오행10칸-문자제거.png"));
        using(Bitmap blank=new Bitmap(Path.Combine(work,"중간-두루마리-빈바탕.png"))) {
            // 축·술·종이 외곽은 원본 픽셀과 알파를 그대로 보존한다.
            for(int y=0;y<819;y++)for(int x=0;x<1621;x++)if(x<190||x>1465||y<78||y>755) {
                if(x>1590&&y>320)blank.SetPixel(x,y,Color.Transparent);
                else blank.SetPixel(x,y,source.GetPixel(x,y));
            }
            using(Bitmap b=Crop(blank,37,7,1584,801))Save(b,"board");
        }
        using(Bitmap b=Cut(264,94,212,69,350))Save(b,"pillar-label");
        using(Bitmap b=Cut(286,167,166,55,320))Save(b,"pill-yang");
        using(Bitmap b=Cut(563,167,167,55,320))Save(b,"pill-yin");
        using(Bitmap b=Cut(286,673,170,63,330))Save(b,"button-wood");
        using(Bitmap b=Cut(1351,209,109,74,330))Save(b,"button-wood-square");
        using(Bitmap b=MaskRound(Crop(clean,1326,125,135,61),2,28))Save(b,"label-myeongsik");
        using(Bitmap b=MaskRound(Crop(clean,292,394,152,46),1,22))Save(b,"badge-resonance");
        using(Bitmap b=MaskRound(Crop(clean,282,611,175,49),1,24)) {
            for(int x=0;x<b.Width;x++)b.SetPixel(x,b.Height-1,Color.Transparent);
            Save(b,"badge-tier");
        }
        using(Bitmap b=Crop(clean,1624,189,273,93))Save(b,"tag-free");
        using(Bitmap b=Crop(clean,1605,291,292,292)) {
            Save(b,"summon");
            for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++){Color c=b.GetPixel(x,y);int v=Clamp(c.R*.299+c.G*.587+c.B*.114);b.SetPixel(x,y,Color.FromArgb(c.A,v,v,v));}
            Save(b,"summon-off");
        }
        // 비교표의 색면을 가져오되 테두리와 가로세로 비율은 조립 시안의 칸을 사용한다.
        string[] elements={"wood","fire","earth","metal","water"};
        for(int row=0;row<2;row++)for(int col=0;col<5;col++) {
            Bitmap tile=MaskRound(Crop(clean,505,233,281,151),1,32);
            using(Bitmap mask=new Bitmap(281,151,PixelFormat.Format32bppArgb)) {
                using(Graphics g=Graphics.FromImage(mask)){g.SmoothingMode=SmoothingMode.AntiAlias;using(GraphicsPath p=Round(11,11,259,127,23))g.FillPath(Brushes.White,p);}
                for(int y=0;y<151;y++)for(int x=0;x<281;x++) {
                    double a=mask.GetPixel(x,y).A/255.0;if(a==0)continue;
                    int sx=151+col*298+(int)((x-11)/259.0*270),sy=239+row*315+(int)((y-11)/127.0*268);
                    Color pc=palette.GetPixel(sx,sy),old=tile.GetPixel(x,y);
                    tile.SetPixel(x,y,Color.FromArgb(old.A,Clamp(pc.R*a+old.R*(1-a)),Clamp(pc.G*a+old.G*(1-a)),Clamp(pc.B*a+old.B*(1-a))));
                }
            }
            Save(tile,"tile-"+elements[col]+"-"+(row==0?"yang":"yin"));tile.Dispose();
        }
        // 공명 테두리는 원본 첫 칸에서 색면을 뺀 별도 겹침 그림이다.
        using(Bitmap glow=MaskRound(Crop(clean,222,231,285,155),3,32)) {
            using(Bitmap inner=new Bitmap(285,155,PixelFormat.Format32bppArgb)) {
                using(Graphics g=Graphics.FromImage(inner)){g.SmoothingMode=SmoothingMode.AntiAlias;using(GraphicsPath p=Round(14,14,258,125,23))g.FillPath(Brushes.White,p);}
                for(int y=0;y<155;y++)for(int x=0;x<285;x++){Color c=glow.GetPixel(x,y);glow.SetPixel(x,y,Color.FromArgb(c.A*(255-inner.GetPixel(x,y).A)/255,c.R,c.G,c.B));}
            }
            Save(glow,"tile-glow");
        }
        Icon("icon-reroll",1381,220,49,49);
        Icon("icon-swap",1380,320,52,52);
        Icon("icon-column",336,684,67,42);
        Icon("icon-star",1719,350,68,65);
        Icon("icon-taegeuk",605,175,40,40);
        source.Dispose();clean.Dispose();palette.Dispose();
    }
    public static void Compose(string target,string background,string[] files,int[] rects)
    {
        using(Bitmap b=new Bitmap(background)){
            using(Graphics g=Graphics.FromImage(b))for(int i=0;i<files.Length;i++)using(Bitmap part=new Bitmap(files[i]))g.DrawImageUnscaled(part,rects[i*2],rects[i*2+1]);
            b.Save(target,ImageFormat.Png);
        }
    }
    public static void Overlay(string target,string assembled,string original)
    {
        using(Bitmap b=new Bitmap(assembled))using(Bitmap o=new Bitmap(original))using(Graphics g=Graphics.FromImage(b))using(ImageAttributes a=new ImageAttributes()) {
            ColorMatrix m=new ColorMatrix();m.Matrix33=.5f;a.SetColorMatrix(m);g.DrawImage(o,new Rectangle(0,0,o.Width,o.Height),0,0,o.Width,o.Height,GraphicsUnit.Pixel,a);b.Save(target,ImageFormat.Png);
        }
    }
}
