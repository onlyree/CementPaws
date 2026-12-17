// Adapt the small WPF drawing vocabulary used by the shared cat to Avalonia.
global using Point = Avalonia.Point;
global using Rect = Avalonia.Rect;
global using Vector = Avalonia.Vector;
global using Brush = Avalonia.Media.IBrush;
global using Color = Avalonia.Media.Color;
global using SolidColorBrush = Avalonia.Media.SolidColorBrush;
global using Brushes = Avalonia.Media.Brushes;
global using Geometry = Avalonia.Media.Geometry;
global using CombinedGeometry = Avalonia.Media.CombinedGeometry;
global using GeometryCombineMode = Avalonia.Media.GeometryCombineMode;
global using RectangleGeometry = Avalonia.Media.RectangleGeometry;
global using FlowDirection = Avalonia.Media.FlowDirection;
global using PenLineCap = Avalonia.Media.PenLineCap;
global using PenLineJoin = Avalonia.Media.PenLineJoin;
using System;
using System.Collections.Generic;
using System.Globalization;
using A = Avalonia.Media;
using M = Avalonia.Matrix;

namespace System.Windows.Media {
    static class DrawingExtensions {
        // WPF Freezables are not used by Avalonia.
        public static void Freeze(this object _) {}
    }
    static class ColorConverter {
        public static Color ConvertFromString(string value)=>Color.Parse(value);
    }
    sealed class Pen {
        readonly A.Pen pen;
        public Pen(Brush brush,double width) {pen=new A.Pen(brush,width);}
        public PenLineCap StartLineCap {set=>pen.LineCap=value;}
        public PenLineCap EndLineCap {set=>pen.LineCap=value;}
        public PenLineJoin LineJoin {set=>pen.LineJoin=value;}
        public static implicit operator A.Pen(Pen p)=>p?.pen;
    }
    static class FillRule { public const A.FillRule Nonzero=A.FillRule.NonZero; }
    sealed class EllipseGeometry {
        readonly A.EllipseGeometry ellipse;
        public EllipseGeometry(Point p,double x,double y) {
            ellipse=new A.EllipseGeometry(new Rect(p.X-x,p.Y-y,2*x,2*y));
        }
        public static implicit operator Geometry(EllipseGeometry e)=>e.ellipse;
    }
    sealed class StreamGeometry {
        readonly A.StreamGeometry path=new();
        public A.FillRule FillRule;
        public Builder Open()=>new(path.Open(),FillRule);
        public static implicit operator Geometry(StreamGeometry g)=>g.path;
        public sealed class Builder:IDisposable {
            readonly A.StreamGeometryContext ctx;
            bool started,closed;
            public Builder(A.StreamGeometryContext c,A.FillRule rule){ctx=c;c.SetFillRule(rule);}
            void End(){if(started)ctx.EndFigure(closed);started=false;}
            public void BeginFigure(Point p,bool fill,bool close) {
                End();ctx.BeginFigure(p,fill);started=true;closed=close;
            }
            public void BezierTo(Point a,Point b,Point end,bool stroke,bool smooth)=>ctx.CubicBezierTo(a,b,end);
            public void QuadraticBezierTo(Point a,Point end,bool stroke,bool smooth)=>ctx.QuadraticBezierTo(a,end);
            public void LineTo(Point p,bool stroke,bool smooth)=>ctx.LineTo(p);
            public void Dispose(){End();ctx.Dispose();}
        }
    }
    class GeneralTransform {
        internal virtual M Value {get;}
        public GeneralTransform(M m){Value=m;}
        public Point Transform(Point p)=>Value.Transform(p);
        protected static M Around(M transform,double x,double y)=>
            M.CreateTranslation(-x,-y)*transform*M.CreateTranslation(x,y);
    }
    sealed class TranslateTransform(double x,double y):GeneralTransform(M.CreateTranslation(x,y)) {}
    sealed class ScaleTransform(double sx,double sy,double x=0,double y=0):GeneralTransform(Around(M.CreateScale(sx,sy),x,y)) {}
    sealed class RotateTransform(double angle,double x=0,double y=0):GeneralTransform(Around(M.CreateRotation(angle*Math.PI/180),x,y)) {}
    sealed class SkewTransform(double a,double b,double x,double y):GeneralTransform(Around(M.CreateSkew(a*Math.PI/180,b*Math.PI/180),x,y)) {}
    sealed class TransformGroup {
        public List<GeneralTransform> Children=new();
        public GeneralTransform Inverse {get {
            var m=M.Identity;
            foreach(var child in Children)m*=child.Value;
            return new GeneralTransform(m.Invert());
        }}
    }
    struct Matrix {
        M m;
        public static Matrix Identity=>new(){m=M.Identity};
        public void RotateAt(double a,double x,double y)=>m*=new RotateTransform(a,x,y).Value;
        public void Translate(double x,double y)=>m*=M.CreateTranslation(x,y);
        public void Invert()=>m=m.Invert();
        public Point Transform(Point p)=>m.Transform(p);
    }
    sealed class FontFamily { public FontFamily(string _){} }
    static class FontStyles {public const int Normal=0;}
    static class FontWeights {public const int Bold=700;}
    static class FontStretches {public const int Normal=0;}
    sealed class Typeface {
        public Typeface(FontFamily font,int style,int weight,int stretch){}
    }
    sealed class FormattedText {
        static readonly A.Typeface face=new(A.FontFamily.Default,A.FontStyle.Normal,A.FontWeight.Bold);
        internal readonly A.FormattedText Text;
        public double Width=>Text.Width;
        public double Height=>Text.Height;
        public FormattedText(string text,CultureInfo culture,FlowDirection direction,Typeface type,double size,Brush brush,double dpi) {
            Text=new A.FormattedText(text,culture,direction,face,size,brush);
        }
        public Geometry BuildGeometry(Point p)=>Text.BuildGeometry(p);
    }
    sealed class DrawingGroup {
        internal readonly A.DrawingGroup Group=new();
        public DrawingContext Open()=>new(Group.Open());
    }
    sealed class DrawingContext:IDisposable {
        readonly A.DrawingContext ctx;
        readonly Stack<A.DrawingContext.PushedState> stack=new();
        public DrawingContext(A.DrawingContext context){ctx=context;}
        public void DrawGeometry(Brush b,Pen pen,Geometry geo){if(geo!=null)ctx.DrawGeometry(b,(A.Pen)pen,geo);}
        public void DrawEllipse(Brush b,Pen pen,Point center,double x,double y)=>ctx.DrawEllipse(b,(A.Pen)pen,center,x,y);
        public void DrawRoundedRectangle(Brush b,Pen pen,Rect rect,double x,double y)=>ctx.DrawRectangle(b,(A.Pen)pen,rect,x,y);
        public void DrawLine(Pen p,Point a,Point b)=>ctx.DrawLine((A.Pen)p,a,b);
        public void DrawText(FormattedText ft,Point p)=>ctx.DrawText(ft.Text,p);
        public void DrawDrawing(DrawingGroup group)=>group.Group.Draw(ctx);
        public void PushTransform(GeneralTransform tr)=>stack.Push(ctx.PushTransform(tr.Value));
        public void PushClip(Geometry g)=>stack.Push(ctx.PushGeometryClip(g));
        public void PushOpacity(double opacity)=>stack.Push(ctx.PushOpacity(opacity));
        public void Pop()=>stack.Pop().Dispose();
        public void Dispose()=>ctx.Dispose();
    }
}
