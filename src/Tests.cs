#if TEST
using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Diagnostics;
partial class Study{
 static void Test(string output){
 prefs=Path.Combine(output,"prueba.json");
 var app=new Application();
 var icon=new DrawingVisual();using(var c=icon.RenderOpen())c.DrawImage(Brand.Logo(),new Rect(2,18,252,218));
 var im=new RenderTargetBitmap(256,256,96,96,PixelFormats.Pbgra32);im.Render(icon);
 var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(im));var mem=new MemoryStream();png.Save(mem);
 using(var bin=new BinaryWriter(File.Create(Path.Combine(output,"StudyLens.ico")))){
 bin.Write(new byte[]{0,0,1,0,1,0,0,0,0,0,1,0,32,0});bin.Write((int)mem.Length);bin.Write(22);bin.Write(mem.ToArray());}
 using(var b=new Bank(":memory:")){
 using(var original=new Bank(file))b.Merge(original.items);
 var w=new Study(b);w.ShowInTaskbar=false;w.WindowStyle=WindowStyle.None;w.ShowActivated=false;w.Left=-8000;w.Top=-8000;w.Show();
 Console.WriteLine("Rows "+b.items.Count+" confirmed "+w.confirmed);
 foreach(var i in b.items){
 var x=Item.Read(Clean(w.Format(i)));Array.Reverse(x.choices);if(b.Find(x)!=i)throw new Exception("Order: "+i.q);
 if(i.answer!=null)Answer(x,i.answer);
 }
 if(w.confirmed==0)b.Add(Item.Read("Prueba\na. A\nb. B\nLa respuesta correcta es: A"));

 var raw="Pregunta 22\nIncorrecta\nSe puntúa 0,00 sobre 2,00\nMarcar pregunta\nEjemplo de prueba\nPregunta 22 Respuesta\na. Uno\nb. Dos\nc. Tres\nd. Cuatro\nLa respuesta correcta es: Cuatro\nSiguiente página";
 var extracted=ParsePage(raw,new System.Collections.Generic.List<string>(),new System.Collections.Generic.List<string>{raw});
 if(extracted==null||Item.Read(extracted).answer!="Cuatro")throw new Exception("Chrome sample");
 var sample=Item.Read(extracted);
 if(Letter(sample,Decode(@"{""candidates"":[{""content"":{""parts"":[{""text"":""D""}]}}]}"))!="Cuatro")throw new Exception("Gemini parsing");
 bool blocked=false;try{Letter(sample,"CONTEXTO");}catch(InvalidDataException){blocked=true;}if(!blocked)throw new Exception("Missing context");
 using(var temp=new Bank(":memory:")){
 temp.Add(sample);temp.Add(Item.Read(extracted));if(temp.items.Count!=1)throw new Exception("Duplicate");
 bool conflict=false;try{temp.Add(Item.Read(extracted.Replace("es: Cuatro","es: Uno")));}catch{conflict=true;}
 if(!conflict||temp.Find(sample).answer!="Cuatro")throw new Exception("Conflict");
 }
 Console.WriteLine("Page, Gemini sample and conflicts OK");
 if(Recover(Protect("test"))!="test")throw new Exception("profile");
 if(Decode(@"{""candidates"":[{""content"":{""parts"":[{""text"":""A""}]}}]}")!="A")throw new Exception("gemini");
 w.Meter(@"{""usageMetadata"":{""totalTokenCount"":49}}");if(w.total!=49)throw new Exception("tokens");
 foreach(int size in new[]{1150,496}){
 w.Width=size;w.Height=780;w.UpdateLayout();
 foreach(int n in new[]{0,1,2,3,4,5,6,7}){
 w.page=n;w.cfg.theme=n==4||n==2?0:1;
 if(n==7){var i=b.items.FirstOrDefault(t=>t.q.StartsWith("Al cambiar"))??b.items.First(t=>t.answer!=null);w.Open(i);}
 else if(n==4)w.Start();else w.Render();
 w.UpdateLayout();
 var bmp=new RenderTargetBitmap(size,780,96,96,PixelFormats.Pbgra32);bmp.Render(w.root);
 var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(Path.Combine(output,"view"+size+"-"+n+".png")))enc.Save(f);
 }}
 w.page=3;w.Start();var first=w.pool[0];w.picked=first.choices.First(c=>c!=first.answer);w.Check();w.Check();
 if(!first.review)throw new Exception("review");
 w.ResetSession();w.page=4;w.Start();while(w.pos<w.pool.Count){w.picked=w.pool[w.pos].answer;w.Check();w.Next();}
 if(w.pending!=0)throw new Exception("pending");
 var item=b.items.First();b.Replace(item,item);if(b.Find(item)!=item)throw new Exception("index");
 w.Close();Console.WriteLine("OK");}
 }
}

#endif
