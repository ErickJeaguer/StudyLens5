using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Interop;
partial class Study{
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 void TitleTheme(){
 var handle=new WindowInteropHelper(this).Handle;
 if(handle!=IntPtr.Zero){int mode=dark?1:0;DwmSetWindowAttribute(handle,20,ref mode,4);}
 }
 Border Swatch(Brush brush,int height,int width){
 return new Border{Background=brush,Height=height,Width=width,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(3),Margin=M(0,0,0,5)};
 }
 Button ThemeChoice(int n,string title,bool selected,Action pick){
 var b=Btn("",pick);b.Background=selected?soft:bg;b.BorderBrush=selected?accent:line;
 var demo=C(n==0?"FAFAFF":"151621");var text=C(n==0?"29263B":"DDD7FD");
 var col=V(Swatch(primary,9,22),Swatch(muted,4,22),Swatch(muted,4,18));
 var preview=Pair(col,V(Swatch(text,6,49),Swatch(muted,4,40),Swatch(primary,10,32)),0.48,6);
 var panel=Box(preview,demo,n==2?primary:line,9);
 b.Content=V(panel,T((selected?"✓  ":"")+title,14,selected?accent:ink,true));
 b.Padding=new Thickness(8);return b;
 }
 Border Donut(int hits,int size,string caption){
 var graph=new Grid{Width=136,Height=136,Margin=M(0,8,0,15)};
 var ring=new System.Windows.Shapes.Ellipse{Stroke=line,StrokeThickness=11};
 graph.Children.Add(ring);
 double value=size==0?0:(double)hits/size;
 if(value>0){
 double a=2*Math.PI*Math.Min(.99999,value);
 var geometry=new StreamGeometry();
 using(var g=geometry.Open()){
 g.BeginFigure(new Point(68,6),false,false);
 g.ArcTo(new Point(68+62*Math.Sin(a),68-62*Math.Cos(a)),new Size(62,62),0,a>Math.PI,SweepDirection.Clockwise,true,false);}
 graph.Children.Add(new System.Windows.Shapes.Path{Data=geometry,Stroke=good,StrokeThickness=11,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});}
 var label=T(size==0?"—":value.ToString("0%"),27,ink,true);label.HorizontalAlignment=HorizontalAlignment.Center;graph.Children.Add(label);
 return Box(V(T(caption,17,ink,true,8),graph,T("●   "+hits+" aciertos",15,good,true,6),T("●   "+(size-hits)+" errores",15,red,true)));
 }
 FrameworkElement studyGrid;
 void Adaptive(){
 if(studyGrid==null)return;
 var g=studyGrid as Grid;bool small=ActualWidth<1010;
 g.ColumnDefinitions[0].Width=new GridLength(1,GridUnitType.Star);
 g.ColumnDefinitions[1].Width=new GridLength(small?0:16);
 g.ColumnDefinitions[2].Width=new GridLength(small?0:236);
 Grid.SetColumn(g.Children[1],small?0:2);Grid.SetRow(g.Children[1],small?1:0);
 }
 void WithSummary(UIElement a,UIElement b){
 var g=Pair(a,b);g.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});g.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
 studyGrid=g;Adaptive();Add(g);
 }
}
