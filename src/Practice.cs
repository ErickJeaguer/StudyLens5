using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Net;
using Microsoft.Win32;
partial class Study {
 string search="",filter="Todas";int offset;
 Random rng=new Random();
 List<Item> pool;
 int pos,score,count=10,sessionPage;
 string picked;
 bool checkedNow;
 int confirmed{get{return db.items.Count(i=>i.answer!=null);}}
 int pending{get{return db.items.Count(i=>i.review);}}
 Border Metric(string name,string value,Brush color){return Box(V(T(name,14,muted,true,5),T(value,26,color,true)));}
 void Home(){
 Add(Box(V(T("Hola, "+cfg.name,26,ink,true,8),T(pending>0?"Tienes "+pending+" preguntas para repasar.":"Elige una pregunta o comienza una práctica.",16,muted,false,18),
 Row(Btn("Resolver pregunta",()=>New(),true),Btn("Practicar",()=>{page=3;Render();}))),soft,soft),
 Pair(Metric("En el banco",db.items.Count.ToString(),accent),Metric("Confirmadas",confirmed.ToString(),good)),
 T("Últimas preguntas",19,ink,true,12));
 foreach(var i in db.items.Take(5))Add(Entry(i));
 }
 Button Entry(Item i){
 var b=Btn("",()=>Open(i));b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Margin=M(0,0,0,8);
 var q=T(i.q.Replace("\n"," "),15,ink,true);q.TextWrapping=TextWrapping.NoWrap;q.TextTrimming=TextTrimming.CharacterEllipsis;
 b.Content=V(T((i.star?"★  ":"")+Topic(i)+"   /   "+(i.answer!=null?"Confirmada":Suggest(i)!=null?"Sugerencia de IA":"Pendiente")+(i.review?"   ·   Repasar":""),13,i.answer!=null?good:accent,true,5),q);return b;
 }
 void Library(){
 status.Text=db.items.Count+" preguntas";
 var field=Field(search);field.ToolTip="Buscar por enunciado, tema u opción";
 var results=V();
 Action redraw=null;
 redraw=()=>{
 results.Children.Clear();
 var matches=db.items.Where(i=>(filter=="Todas"||filter=="Favoritas"&&i.star||filter=="Confirmadas"&&i.answer!=null||filter=="Sin confirmar"&&i.answer==null)&&
 (search==""||(i.q+" "+Topic(i)+" "+string.Join(" ",i.choices)).IndexOf(search,StringComparison.CurrentCultureIgnoreCase)>=0)).ToList();
 if(offset>=matches.Count)offset=0;
 results.Children.Add(T(matches.Count+" resultados",14,muted,false,10));
 foreach(var i in matches.Skip(offset).Take(12))results.Children.Add(Entry(i));
 results.Children.Add(Row(offset>0?Btn("Anterior",()=>{offset-=12;redraw();scroll.ScrollToTop();}):null,offset+12<matches.Count?Btn("Siguiente",()=>{offset+=12;redraw();scroll.ScrollToTop();}):null));
 };
 field.TextChanged+=(s,e)=>{search=field.Text;offset=0;redraw();};
 Add(Row(Btn("+ Añadir",()=>New(),true),Btn("Exportar HTML",Export),Btn("Importar banco",ImportBank)),T("Buscar por pregunta, opción o tema",14,muted,false,5),field,
 Row(new[]{"Todas","Confirmadas","Sin confirmar","Favoritas"}.Select(n=>Btn(n,()=>{filter=n;offset=0;Render();},filter==n)).ToArray()),results);redraw();
 }
 void Export(){
 var d=new SaveFileDialog{FileName="StudyLens-Repaso.html",Filter="Repaso web|*.html"};
 if(d.ShowDialog()!=true)return;Func<string,string> h=WebUtility.HtmlEncode;
 using(var w=new StreamWriter(d.FileName)){
 w.Write("<!doctype html><html lang=es><meta charset=utf-8><meta name=viewport content='width=device-width,initial-scale=1'><title>StudyLens</title><style>body{background:#f4f5fb;color:#191830;font:17px/1.55 system-ui;margin:24px auto;padding:0 16px;max-width:760px}article{background:white;padding:22px;border-radius:18px;margin:18px 0}b{white-space:pre-line}summary,h1{color:#6943dc}summary{cursor:pointer}</style><h1>StudyLens</h1>");
 foreach(var i in db.items)w.Write("<article><b>"+h(i.q)+"</b><ol type=a>"+string.Concat(i.choices.Select(c=>"<li>"+h(c)+"</li>"))+"</ol><details><summary>Mostrar respuesta</summary>"+h(i.answer??"Pendiente de confirmación")+"</details></article>");
 w.Write("</html>");}
 }
 void ImportBank(){
 var d=new OpenFileDialog{Filter="Banco StudyLens|*.db;*.bak"};if(d.ShowDialog()!=true)return;
 if(string.Equals(d.FileName,file,StringComparison.OrdinalIgnoreCase))return;
 var tmp=Path.Combine(dir,Guid.NewGuid()+".tmp");
 try{
 File.Copy(d.FileName,tmp);
 using(var b=new Bank(tmp)){
 var ids=new HashSet<string>(db.items.Select(x=>x.Key()));
 var rows=b.items.Where(i=>!string.IsNullOrWhiteSpace(i.q)&&i.choices!=null&&i.choices.Length>=2&&i.choices.Length<=4&&i.choices.All(x=>!string.IsNullOrWhiteSpace(x))&&(i.answer==null||i.choices.Contains(i.answer))&&ids.Add(i.Key())).ToList();
 if(rows.Count==0){Info("No hay preguntas nuevas.");return;}
 if(!Confirm("Añadir "+rows.Count+" preguntas sin sustituir las existentes. ¿Continuar?"))return;
 Backup();db.Merge(rows);Render();}
 }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 void ResetSession(){pool=null;pos=score=0;checkedNow=false;picked=null;}
 void Start(){
 ResetSession();sessionPage=page;
 pool=db.items.Where(i=>i.answer!=null&&(page==3||i.review)).OrderBy(i=>rng.Next()).Take(page==4?int.MaxValue:count).ToList();Render();
 }
 void Check(){
 if(checkedNow||picked==null||pool==null||pos>=pool.Count)return;
 var i=pool[pos];var hit=picked==i.answer;bool old=i.review;
 if(hit)i.hits++;else i.miss++;i.review=!hit;
 try{db.Save(i);}catch{if(hit)i.hits--;else i.miss--;i.review=old;throw;}
 if(hit)score++;checkedNow=true;Render();
 }
 void Next(){
 if(!checkedNow)return;pos++;checkedNow=false;picked=null;
 if(pos==pool.Count){cfg.last=score;cfg.size=pos;Safe(SaveProfile);}
 Render();
 }
 void Practice(){
 if(pool==null||page!=sessionPage){
 int available=page==3?confirmed:pending;
 Add(Box(V(T(page==3?"Práctica personalizada":"Vuelve a intentar las preguntas falladas",21,ink,true,9),
 T(available+" disponibles. Solo se practican las preguntas con respuesta confirmada.",15,muted,false,16),
 page==3?Row(new[]{5,10,20,50}.Where(n=>n<available).Concat(new[]{available}).Distinct().Select(n=>Btn(n==available?"Todas":n.ToString(),()=>{count=n;Render();},count==n||count>=available&&n==available)).ToArray()):null,
 Row(available>0?Btn("Comenzar",()=>{if(pool==null||pos==pool.Count||Confirm("Se cerrará la práctica en curso. ¿Continuar?"))Start();},true):null,Btn("Ver banco",()=>{page=2;Render();})))));
 if(cfg.size>0)Add(Donut(cfg.last,cfg.size,"Última práctica"));return;
 }
 if(pos==pool.Count){
 Add(Box(V(T("Práctica terminada",23,ink,true,12),T(score+" de "+pos+" aciertos",25,good,true,10),T("Por repasar en total: "+pending,16,muted,false,14),
 Row(Btn("Finalizar",()=>{ResetSession();Render();},true),pending>0?Btn("Repasar errores",()=>{page=4;Start();}):null))));return;}
 var i=pool[pos];status.Text=(pos+1)+" de "+pool.Count;
 var question=Box(V(T(Topic(i)+"    ·    "+score+" aciertos",14,accent,true,10),
 new ProgressBar{Maximum=pool.Count,Value=pos+(checkedNow?1:0),Height=6,Foreground=primary,Background=soft,BorderThickness=new Thickness(0),Margin=M(0,0,0,20)},
 T(i.q,20,ink,true,15),Choices(i,i.choices,picked,checkedNow,false,checkedNow?null:(Action<string>)(s=>{picked=s;var y=scroll.VerticalOffset;Render();scroll.ScrollToVerticalOffset(y);})),
 checkedNow?T(picked==i.answer?"✓  Correcto":"Respuesta correcta: "+i.answer,16,picked==i.answer?good:red,true,8):null,
 checkedNow&&i.explanation!=null?T(i.explanation,15,muted,false,10):null));
 var next=Btn(checkedNow?pos+1==pool.Count?"Ver resultado":"Siguiente →":"Comprobar",()=>{if(checkedNow)Next();else Check();},true);
 next.IsEnabled=picked!=null;
 WithSummary(V(question,Row(next,Btn("Terminar",()=>{if(Confirm("¿Salir de la práctica? Se conservan las respuestas ya comprobadas.")){ResetSession();Render();}}))),V(Donut(score,pos+(checkedNow?1:0),"Esta práctica"),Metric("Por repasar",pending.ToString(),accent)));
 }
 void Stats(){
 int h=db.items.Sum(i=>i.hits),m=db.items.Sum(i=>i.miss);
 Add(Pair(Metric("Aciertos",h.ToString(),good),Metric("Errores",m.ToString(),red)),Box(V(T("Precisión acumulada",17,ink,true,8),
 T(h+m==0?"Sin intentos":(100.0*h/(h+m)).ToString("0.#")+" %",27,accent,true,12),
 new ProgressBar{Maximum=Math.Max(1,h+m),Value=h,Height=8,Foreground=good,Background=soft,BorderThickness=new Thickness(0)},
 T("\n"+pending+" preguntas para repasar",15,muted))),
 Box(V(T("Gemini   /   Sesión actual",19,accent,true,14),T("Consultas: "+attempts+"     ·     Errores: "+errors+"     ·     Respuestas locales: "+local,15,ink,false,12),
 T("Tokens informados: "+total,18,ink,true,6),T("Entrada: "+incoming+"   ·   Salida: "+visible+"   ·   Razonamiento: "+thoughts+"\nSin total informado: "+unknown,14,muted))),
 Row(Btn("Repasar errores",()=>{page=4;Render();},true),Btn("Ajustes",()=>{page=6;Render();})));
 }
}
