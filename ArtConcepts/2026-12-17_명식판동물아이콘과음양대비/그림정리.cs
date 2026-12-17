using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Collections.Generic;

// 생성 원본을 자르고 크기만 맞춘다. 게임 코드와 기존 원본은 수정하지 않는다.
public static class AnimalUiAssets
{
    static double Area(Bitmap b) {
        double n=0;for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++){int a=b.GetPixel(x,y).A;if(a>16)n+=a/255.0;}return n;
    }
    public static string[] NormalizeUniform(string[] inputs,string[] outputs) {
        Rectangle[] boxes=new Rectangle[inputs.Length];double[] areas=new double[inputs.Length];double target=Double.MaxValue;
        for(int i=0;i<inputs.Length;i++)using(Bitmap b=new Bitmap(inputs[i])){
            boxes[i]=Bounds(b,16);areas[i]=Area(b);
            double scale=400.0/Math.Max(boxes[i].Width,boxes[i].Height);
            target=Math.Min(target,areas[i]*scale*scale);
        }
        List<string> report=new List<string>();double min=Double.MaxValue,max=0;
        for(int i=0;i<inputs.Length;i++)using(Bitmap src=new Bitmap(inputs[i]))using(Bitmap b=new Bitmap(412,412,PixelFormat.Format32bppArgb)) {
            double scale=Math.Sqrt(target/areas[i]);int w=(int)Math.Round(boxes[i].Width*scale),h=(int)Math.Round(boxes[i].Height*scale);
            using(Graphics g=Graphics.FromImage(b)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.DrawImage(src,new Rectangle((412-w)/2,406-h,w,h),boxes[i],GraphicsUnit.Pixel);}
            b.Save(outputs[i],ImageFormat.Png);double area=Area(b);min=Math.Min(min,area);max=Math.Max(max,area);Rectangle actual=Bounds(b,16);
            if(Math.Abs(actual.Bottom-406)>1 || Math.Abs(actual.Left+actual.Width/2.0-206)>1)throw new Exception("기준점 오차: "+outputs[i]);
            report.Add(Path.GetFileName(outputs[i])+": RGBA 412×412, 실제 범위 "+actual+", 알파 가중 면적 "+Math.Round(area)+"px, 발끝 "+(actual.Bottom-1));
        }
        double spread=(max/min-1)*100;if(spread>1)throw new Exception("동물 면적 차이 초과: "+spread);
        report.Add("12마리 실제 면적 최대 차이 "+Math.Round(spread,3)+"%, 동일 바닥선 y=405, 비율 유지, 긴 변 최대 400px");return report.ToArray();
    }
    public static Rectangle Bounds(Bitmap b,int threshold) {
        int l=b.Width,t=b.Height,r=-1,bt=-1;
        for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++)if(b.GetPixel(x,y).A>threshold){l=Math.Min(l,x);t=Math.Min(t,y);r=Math.Max(r,x);bt=Math.Max(bt,y);}
        if(r<l)throw new Exception("투명 그림에 동물이 없음");return new Rectangle(l,t,r-l+1,bt-t+1);
    }
    public static string Normalize(string input,string output) {
        using(Bitmap src=new Bitmap(input)) {
            Rectangle box=Bounds(src,16);
            double s=400.0/Math.Max(box.Width,box.Height);int w=(int)Math.Round(box.Width*s),h=(int)Math.Round(box.Height*s);
            using(Bitmap result=new Bitmap(412,412,PixelFormat.Format32bppArgb)) {
                using(Graphics g=Graphics.FromImage(result)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.DrawImage(src,new Rectangle((412-w)/2,406-h,w,h),box,GraphicsUnit.Pixel);}
                result.Save(output,ImageFormat.Png);
                Rectangle actual=Bounds(result,16);
                if(actual.Left<5||actual.Top<5||actual.Right>407||actual.Bottom>407)throw new Exception("여백 확인 필요: "+output);
                return Path.GetFileName(output)+": RGBA 412×412, 원본 범위 "+box+", 최종 범위 "+actual;
            }
        }
    }
    static GraphicsPath Round(float x,float y,float w,float h,float r) {
        GraphicsPath p=new GraphicsPath();float d=r*2;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
    }
    static int Byte(double d){return (int)Math.Max(0,Math.Min(255,d));}
    public static void Tiles(string palettePath,string beforeDir,string outputDir) {
        string[] elements={"wood","fire","earth","metal","water"};
        using(Bitmap palette=new Bitmap(palettePath))for(int row=0;row<2;row++)for(int col=0;col<5;col++) {
            string name="tile-"+elements[col]+"-"+(row==0?"yang":"yin")+".png";
            using(Bitmap b=new Bitmap(Path.Combine(beforeDir,name)))using(Bitmap mask=new Bitmap(281,151,PixelFormat.Format32bppArgb)) {
                using(Graphics g=Graphics.FromImage(mask)){g.SmoothingMode=SmoothingMode.AntiAlias;using(GraphicsPath p=Round(11,11,259,127,23))g.FillPath(Brushes.White,p);}
                for(int y=0;y<151;y++)for(int x=0;x<281;x++){
                    double a=mask.GetPixel(x,y).A/255.0;if(a==0)continue;
                    // 비교표의 색면만 가져오고 테두리와 모든 알파는 이전 파일 그대로 둔다.
                    int px=151+col*298+(int)((x-11)/259.0*270),py=239+row*315+(int)((y-11)/127.0*268);
                    int sx=(int)Math.Round(px*palette.Width/1670.0),sy=(int)Math.Round(py*palette.Height/941.0);
                    Color c=palette.GetPixel(sx,sy),o=b.GetPixel(x,y);
                    b.SetPixel(x,y,Color.FromArgb(o.A,Byte(c.R*a+o.R*(1-a)),Byte(c.G*a+o.G*(1-a)),Byte(c.B*a+o.B*(1-a))));
                }
                b.Save(Path.Combine(outputDir,name),ImageFormat.Png);
            }
        }
    }
    public static void Pill(string edited,string original,string output) {
        using(Bitmap src=new Bitmap(edited))using(Bitmap old=new Bitmap(original))using(Bitmap resized=new Bitmap(old.Width,old.Height,PixelFormat.Format32bppArgb))using(Bitmap mask=new Bitmap(old.Width,old.Height,PixelFormat.Format32bppArgb)) {
            using(Graphics g=Graphics.FromImage(resized)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(src,new Rectangle(0,0,old.Width,old.Height));}
            using(Graphics g=Graphics.FromImage(mask)){g.SmoothingMode=SmoothingMode.AntiAlias;using(GraphicsPath p=Round(5,5,old.Width-10,old.Height-10,22))g.FillPath(Brushes.White,p);}
            for(int y=0;y<old.Height;y++)for(int x=0;x<old.Width;x++){Color c=resized.GetPixel(x,y),o=old.GetPixel(x,y);double a=mask.GetPixel(x,y).A/255.0;resized.SetPixel(x,y,Color.FromArgb(o.A,Byte(c.R*a+o.R*(1-a)),Byte(c.G*a+o.G*(1-a)),Byte(c.B*a+o.B*(1-a))));}
            resized.Save(output,ImageFormat.Png);
        }
    }
    public static string Compare(string previous,string current) {
        using(Bitmap a=new Bitmap(previous))using(Bitmap b=new Bitmap(current)) {
            if(a.Size!=b.Size)throw new Exception("크기 변경: "+current);
            int delta=0;for(int y=0;y<a.Height;y++)for(int x=0;x<a.Width;x++)if(a.GetPixel(x,y).A!=b.GetPixel(x,y).A)delta++;
            if(delta!=0)throw new Exception("알파 외곽 변경: "+current);
            return Path.GetFileName(current)+": 크기·알파 완전 일치, 외곽 이동 0px";
        }
    }
    public static double Luminance(string file) {
        using(Bitmap b=new Bitmap(file)) {
            double sum=0;int n=0;
            for(int y=b.Height/3;y<b.Height*2/3;y++)for(int x=b.Width/3;x<b.Width*2/3;x++) {
                Color c=b.GetPixel(x,y);double[] v={c.R/255.0,c.G/255.0,c.B/255.0};
                for(int k=0;k<3;k++)v[k]=v[k]<=.04045?v[k]/12.92:Math.Pow((v[k]+.055)/1.055,2.4);
                sum+=.2126*v[0]+.7152*v[1]+.0722*v[2];n++;
            }return sum/n;
        }
    }
}
