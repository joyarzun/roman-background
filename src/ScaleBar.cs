using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Roman {
    // Projected lengths in the plane of M42. The JPEG's AVM CD matrix gives
    // 0.11 arcsec per native pixel, and AVM Distance gives 1,500 light-years.
    struct ScaleBar {
        public const double LightYearsPerPixel=1500 * .11 * Math.PI / (180 * 3600);
        public readonly double LightYears, Pixels, Opacity;

        public ScaleBar(Camera camera,double dpi) {
            double perScreenPixel=LightYearsPerPixel/camera.Scale;
            double limit=Math.Min(208*dpi,camera.Width*.20)*perScreenPixel;
            double decade=Math.Pow(10,Math.Floor(Math.Log10(limit)));
            // Use familiar 1, 2, 5 intervals so only the line moves between steps.
            LightYears=decade*(limit>=5*decade ? 5 : limit>=2*decade ? 2 : 1);
            Pixels=LightYears/perScreenPixel;
            Opacity=.84*Hover.Ease(camera.Progress/.065);
        }

        public string Label {
            get {
                return "\u2248 "+LightYears.ToString("0.###",CultureInfo.InvariantCulture)
                    +(LightYears==1 ? " light-year" : " light-years");
            }
        }
    }

    sealed class SkyOverlay {
        public bool ShowRuler=true,ShowCaption=true;
        public const string PhotoName="Orion Nebula";
        public const string Credit="from NASA\u2019s Nancy Grace Roman Space Telescope";
        public double BottomInset, RightInset;
        static readonly Typeface Face=new Typeface(new FontFamily("Segoe UI"),
            FontStyles.Normal,FontWeights.Medium,FontStretches.Normal);
        static readonly Brush Shade=new SolidColorBrush(Color.FromArgb(135,9,12,20));
        static readonly Brush Ink=new SolidColorBrush(Color.FromRgb(248,249,252));
        double lastValue,lastDpi;
        Label title,credit,measurement;

        // Cache text layout during zoom. A thin dark outline keeps it legible over stars.
        sealed class Label {
            readonly FormattedText text,shadow;
            readonly double shift;
            public double Width { get { return text.Width; } }
            public double Height { get { return text.Height; } }
            public Label(string value,double size,double dpi) {
                text=Format(value,size*dpi,Ink);
                shadow=Format(value,size*dpi,Shade);
                shift=Math.Max(1,Math.Round(.65*dpi));
            }
            static FormattedText Format(string value,double size,Brush brush) {
                return new FormattedText(value,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                    Face,size,brush,1.0);
            }
            public void Draw(DrawingContext d,double right,double bottom) {
                double x=Math.Round(right-Width),y=Math.Round(bottom-Height);
                d.DrawText(shadow,new Point(x-shift,y));
                d.DrawText(shadow,new Point(x+shift,y));
                d.DrawText(shadow,new Point(x,y-shift));
                d.DrawText(shadow,new Point(x,y+shift));
                d.DrawText(text,new Point(x,y));
            }
        }

        // All drawing coordinates are physical pixels, as in Camera.
        public void Draw(DrawingContext d,Camera camera,double dpi) {
            if(dpi!=lastDpi) {
                title=new Label(PhotoName,16,dpi);
                credit=new Label(Credit,11.5,dpi);
                lastDpi=dpi; lastValue=0;
            }
            double right=Math.Round(camera.Width-RightInset-30*dpi);
            double y=Math.Round(camera.Height-BottomInset-28*dpi);
            if(ShowCaption) {
                d.PushOpacity(.86);
                title.Draw(d,right,y-credit.Height);
                d.Pop();
                d.PushOpacity(.72);
                credit.Draw(d,right,y);
                d.Pop();
                // Leave room for the longest ruler so the caption never shifts.
                double space=Math.Max(title.Width,credit.Width)+32*dpi;
                if(right-space>=238*dpi) right-=Math.Round(space);
                else y-=Math.Round(title.Height+credit.Height+16*dpi);
            }
            if(!ShowRuler || camera.Progress<=0) return;
            var bar=new ScaleBar(camera,dpi);
            if(bar.LightYears!=lastValue) {
                measurement=new Label(bar.Label,13,dpi);
                lastValue=bar.LightYears;
            }
            double length=Math.Round(bar.Pixels), line=Math.Max(1,Math.Round(dpi));
            double x=right-length;

            d.PushOpacity(bar.Opacity);
            // A small dark keyline keeps the markings visible on bright dust.
            for(int pass=0;pass<2;pass++) {
                double pad=pass==0 ? Math.Max(1,Math.Round(.65*dpi)) : 0;
                Brush brush=pass==0 ? Shade : Ink;
                d.DrawRectangle(brush,null,new Rect(x-pad,y-pad,length+line+2*pad,line+2*pad));
                for(int i=0;i<=4;i++) {
                    double tick=Math.Round((i==0 || i==4 ? 8 : i==2 ? 5 : 3)*dpi);
                    double at=x+Math.Round(i*length/4);
                    d.DrawRectangle(brush,null,new Rect(at-pad,y-tick-pad,line+2*pad,tick+line+2*pad));
                }
            }
            measurement.Draw(d,right,y-10*dpi);
            d.Pop();
        }
    }
}
