using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Input;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
using System.Diagnostics;
using Microsoft.Win32;

[assembly:System.Reflection.AssemblyVersion("5.0.0.0")]
static class Brand {
 public static DrawingImage Logo(){
 var g=new DrawingGroup();
 g.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromRgb(126,94,255)),null,Geometry.Parse("M 4,84 L 20,65 56,65 13,42 Q 5,37 12,29 L 34,6 Q 37,3 42,3 L 95,3 77,23 37,23 75,43 56,84 Z")));
 g.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromRgb(61,215,170)),null,Geometry.Parse("M 56,84 L 56,63 75,43 75,65 99,65 81,84 Z")));
 var d=new DrawingImage(g);d.Freeze();return d;
 }
}
partial class Study:Window {
 static string folder=AppDomain.CurrentDomain.BaseDirectory,dir=Path.Combine(folder,"Datos"),file=Path.Combine(dir,"studylens.db");
 static string prefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StudyLens5","perfil.json");
 Bank db;
 bool dark,mini,collapsed,busy,connected;
 int page=1;
 string[] names={"Inicio","Resolver","Banco de preguntas","Simulador","Repaso","Estadísticas","Ajustes"};
 string[] glyph={"\uE80F","\uE721","\uE8F1","\uE9D9","\uE72C","\uE9D2","\uE713"};
 Brush bg,side,card,line,ink,muted,accent,soft,good,mint,red,danger,primary,white=Brushes.White;
 static Brush C(string s){var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+s));b.Freeze();return b;}
 void Palette(){
  dark=cfg.theme==1||(cfg.theme==2&&Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))==0);
  bg=C(dark?"101117":"F4F5FB");side=C(dark?"161720":"FFFFFF");card=C(dark?"1C1E29":"FFFFFF");line=C(dark?"323546":"DFE2EF");
  ink=C(dark?"F6F6FD":"171831");muted=C(dark?"B3B6CB":"555D77");primary=C("6943DC");accent=C(dark?"B59AFF":"6134CF");soft=C(dark?"332850":"EEE9FF");
  good=C(dark?"5CE4B8":"007459");mint=C(dark?"123831":"DFF8EF");red=C(dark?"FF999D":"AF2743");danger=C(dark?"412331":"FDEAF0");
 }
 ControlTemplate template=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Name='box' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='9' Padding='{TemplateBinding Padding}'><ContentPresenter VerticalAlignment='Center' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='box' Property='BorderBrush' Value='#9572FF'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='box' Property='Opacity' Value='0.72'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='box' Property='Opacity' Value='0.5'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
 static Thickness M(double x=0,double y=0,double r=0,double b=0){return new Thickness(x,y,r,b);}
 TextBlock T(string s,double size=15,Brush color=null,bool bold=false,double gap=0){
 return new TextBlock{Text=s,FontSize=size,Foreground=color??ink,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,Margin=M(0,0,0,gap)};
 }
 StackPanel V(params UIElement[] children){var p=new StackPanel();foreach(var c in children)if(c!=null)p.Children.Add(c);return p;}
 WrapPanel Row(params UIElement[] children){var p=new WrapPanel();foreach(var c in children)if(c!=null)p.Children.Add(c);return p;}
 Grid Pair(UIElement a,UIElement b,double ratio=1,int space=14){
 var g=new Grid();foreach(double n in new[]{ratio,0,1})g.ColumnDefinitions.Add(new ColumnDefinition{Width=n==0?new GridLength(space):new GridLength(n,GridUnitType.Star)});
 g.Children.Add(a);Grid.SetColumn(b,2);g.Children.Add(b);return g;
 }
 Grid End(UIElement left,UIElement right){
 var g=Pair(left,right,1,8);g.ColumnDefinitions[2].Width=GridLength.Auto;return g;
 }
 Border Box(UIElement ui,Brush fill=null,Brush edge=null,int pad=20){
 return new Border{Child=ui,Background=fill??card,BorderBrush=edge??line,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(15),Padding=new Thickness(mini?Math.Min(14,pad):pad),Margin=M(0,0,0,15)};
 }
 Button Btn(string label,Action run,bool main=false){
 var b=new Button{Content=T(label,14,main?white:ink,true),Template=template,Background=main?primary:card,BorderBrush=main?primary:line,Cursor=Cursors.Hand,Padding=M(15,9,15,9),Margin=M(0,0,8,8),MinHeight=40,HorizontalContentAlignment=HorizontalAlignment.Center};
 b.Click+=(s,e)=>Safe(run);return b;
 }
 TextBox Field(string value,int height=40){
 return new TextBox{Text=value,MaxLength=50000,MinHeight=height,Background=bg,Foreground=ink,CaretBrush=ink,SelectionBrush=accent,BorderBrush=line,Padding=new Thickness(10),FontSize=15,VerticalContentAlignment=VerticalAlignment.Center,Margin=M(0,0,0,12)};
 }
 Button Nav(int n){
 bool rail=mini||collapsed;
 var b=Btn("",()=>{if(n<0){collapsed=!collapsed;LayoutShell();return;}if(page==6)tested="";page=n;Render();});
 b.ToolTip=n<0?"Menú":names[n];
 var icon=T(n<0?"\uE700":glyph[n],17,n==page?accent:muted);
 icon.FontFamily=new FontFamily("Segoe MDL2 Assets");icon.Width=rail?20:32;icon.TextAlignment=rail?TextAlignment.Center:TextAlignment.Left;
 b.Content=rail?(object)icon:Row(icon,T(n<0?"Menú":names[n],14,n==page?accent:ink,n==page));
 b.HorizontalContentAlignment=rail?HorizontalAlignment.Center:HorizontalAlignment.Left;b.Padding=new Thickness(10);b.Margin=M(0,0,0,5);
 b.Background=n==page?soft:Brushes.Transparent;b.BorderBrush=Brushes.Transparent;
 return b;
 }
 DockPanel root;
 ScrollViewer scroll;
 StackPanel content;
 TextBlock status;
 Border railPanel;
 void LayoutShell(){
 mini=ActualWidth>0&&ActualWidth<890;
 bool rail=mini||collapsed;
 var nav=new DockPanel{Margin=M(rail?8:14,20,rail?8:14,12)};
 var logo=new Image{Source=Brand.Logo(),Width=36,Height=34,Margin=M(0,0,rail?0:9,0)};
 var word=T("StudyLens",23,ink,true);word.FontStyle=FontStyles.Italic;
 var brand=Row(logo,rail?null:word);brand.HorizontalAlignment=HorizontalAlignment.Center;brand.Margin=M(0,0,0,24);
 var bottom=V(Nav(6),rail?null:T(cfg.name+"   ·   Local",13,muted,true));DockPanel.SetDock(bottom,Dock.Bottom);nav.Children.Add(bottom);
 var list=V(brand);if(!mini)list.Children.Add(Nav(-1));for(int i=0;i<6;i++)list.Children.Add(Nav(i));
 nav.Children.Add(new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
 railPanel.Width=rail?66:222;railPanel.Background=side;railPanel.Child=nav;railPanel.BorderBrush=line;
 content.Margin=mini?M(16,18,16,14):M(34,30,34,24);
 }
 void Render(){
 Palette();studyGrid=null;TitleTheme();Background=bg;root.Background=bg;content.Children.Clear();LayoutShell();scroll.ScrollToTop();
 status=T("",13,muted,true);
 var title=T(names[page],mini?26:32,ink,true);
 var top=End(title,status);top.Margin=M(0,0,0,20);Add(top);
 switch(page){case 0:Home();break;case 1:Resolver();break;case 2:Library();break;case 3:case 4:Practice();break;case 5:Stats();break;case 6:Settings();break;}
 }
 void Add(params UIElement[] items){foreach(var c in items)if(c!=null)content.Children.Add(c);}
 void Info(string msg){MessageBox.Show(this,msg,"StudyLens",MessageBoxButton.OK,MessageBoxImage.Information);}
 bool Confirm(string msg){return MessageBox.Show(this,msg,"StudyLens",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;}
 void Safe(Action f){try{f();}catch(Exception ex){Info(ex.Message);}}
 public Study(Bank bank){
 db=bank;LoadProfile();Title="StudyLens";Icon=Brand.Logo();FontFamily=new FontFamily("Segoe UI");FontSize=15;UseLayoutRounding=true;
 Width=Math.Min(1190,SystemParameters.WorkArea.Width);Height=Math.Min(820,SystemParameters.WorkArea.Height);MinWidth=400;MinHeight=430;WindowStartupLocation=WindowStartupLocation.CenterScreen;
 root=new DockPanel();Content=root;railPanel=new Border{BorderThickness=M(0,0,1,0)};root.Children.Add(railPanel);
 content=V();content.MaxWidth=1120;scroll=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};root.Children.Add(scroll);
 SourceInitialized+=(s,e)=>TitleTheme();SizeChanged+=(s,e)=>{Adaptive();if((ActualWidth<890)!=mini)LayoutShell();};
 Closing+=(s,e)=>{if(busy&&!Confirm("Hay una operación en curso. ¿Cerrar sin esperar el resultado?"))e.Cancel=true;};
 Render();
 }
}
