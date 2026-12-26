using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
partial class Study {
 string draft="",key="";
 Item current;
 bool reveal,correcting;
 string[] order;
 string Topic(Item i){
 if(!string.IsNullOrEmpty(i.topic))return i.topic;
 var q=i.q.ToLowerInvariant();
 if(Regex.IsMatch(q,"coeficiente|función|ecuaci|logar|polinom"))return "Álgebra";
 if(Regex.IsMatch(q,"tangent|razones trig|pitag|geometr|ángulo|circul"))return "Geometría";
 if(Regex.IsMatch(q,"deriva|integra|límite|secante"))return "Cálculo";
 if(Regex.IsMatch(q,"regresi|probabil|combinaci"))return "Estadística";
 return "General";
 }
 string Suggest(Item i){if(string.IsNullOrWhiteSpace(i.note))return null;var s=i.note.Split('\n')[0].Trim().Trim('*');return i.choices.Contains(s)?s:null;}
 string Format(Item i){return i.q+"\n"+string.Join("\n",i.choices.Select((s,n)=>(char)(97+n)+". "+s));}
 void Open(Item item,string[] options=null){
 current=item;order=options??item.choices;page=1;reveal=correcting=false;Render();
 }
 void New(string text=""){draft=text;current=null;page=1;Render();}
 void Resolve(bool save){
 var i=Item.Read(Clean(draft));var old=db.Find(i);
 if(old==null||i.answer!=null){db.Add(i);if(old!=null&&old.answer==null)ResetSession();}
 var match=db.Find(i);Open(match,i.choices);
 if(save)return;
 if(match.answer!=null||match.note!=null||match.unparsed!=null){local++;return;}
 Query(false);
 }
 Border Choices(Item i,string[] opts,string picked,bool show,bool suggestion,Action<string> choose){
 var body=V();var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};bool pair=choose==null&&opts.Length==4&&opts.All(v=>v.Length<65);if(pair){body.Children.Add(grid);grid.SizeChanged+=(s,e)=>grid.Columns=grid.ActualWidth>610?2:1;}
 for(int n=0;n<opts.Length;n++){
 string c=opts[n];bool right=show&&c==i.answer,sel=c==picked,wrong=show&&sel&&!right;
 Brush color=right?good:wrong?red:sel?accent:ink;
 var b=Btn("",()=>{if(choose!=null)choose(c);});
 b.Background=right?mint:wrong?danger:sel?soft:bg;
 b.BorderBrush=right||sel?color:line;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
 b.Padding=M(12,11,12,11);b.Margin=M(0,4,0,4);b.Cursor=choose==null?System.Windows.Input.Cursors.Arrow:System.Windows.Input.Cursors.Hand;
 var letter=T(((char)(65+n)).ToString(),14,color,true);letter.Width=28;
 var row=new DockPanel();row.Children.Add(letter);
 var check=T(right?"✓":wrong?"×":sel?suggestion?"IA":"●":"",16,color,true);DockPanel.SetDock(check,Dock.Right);row.Children.Add(check);row.Children.Add(T(c,16,color,right||sel));
 b.Content=row;b.Focusable=choose!=null;b.IsHitTestVisible=choose!=null;if(pair){b.Margin=M(0,4,6,4);grid.Children.Add(b);}else body.Children.Add(b);
 }
 return new Border{Child=body};
 }
 void Resolver(){
 status.Text=connected?"●  Gemini conectado":key==""?"●  Local":"●  Clave cargada";status.Foreground=connected?good:muted;
 Add(Row(Btn("Leer de Chrome",ReadChrome),Btn("Pegar texto",()=>{var s=Clipboard.GetText();if(!string.IsNullOrWhiteSpace(s))New(s);})));
 if(current==null){
 var input=Field(draft);input.AcceptsReturn=true;input.Height=238;input.VerticalContentAlignment=VerticalAlignment.Top;input.TextWrapping=TextWrapping.Wrap;input.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
 input.TextChanged+=(s,e)=>draft=input.Text;
 Add(Box(V(T("Pregunta y opciones",19,ink,true,6),T("Escribe el enunciado y una opción por línea con a., b., c. y d. También admite Verdadero y Falso.",14,muted,false,16),input,
 Row(Btn("Resolver",()=>Resolve(false),true),Btn("Solo guardar",()=>Resolve(true)),Btn("Limpiar",()=>New())),
 T("Primero se busca en tu banco. Si falta la respuesta y hay una clave, Resolver envía la pregunta y las opciones a Gemini. Puede consumir cuota.",13,muted))),
 Box(V(T("Estudia sin conexión",16,accent,true,6),T("Puedes consultar respuestas guardadas, confirmar opciones y practicar sin configurar Gemini.",14,muted,false,12),Row(Btn("Abrir banco",()=>{page=2;Render();}),Btn("Ajustes",()=>{page=6;Render();}))),soft,soft));return;
 }
 var i=current;var guess=Suggest(i);
 string label=i.answer!=null?"Respuesta confirmada":guess!=null?"Sugerencia de Gemini · Sin confirmar":"Pendiente de respuesta";
 var actions=Row(Btn(i.star?"★ Favorita":"☆ Favorita",()=>{i.star=!i.star;try{db.Save(i);}catch{i.star=!i.star;throw;}Render();}),Btn("Editar copia",()=>New(Format(i))));
 Add(Box(V(Row(T(Topic(i)+"      ",14,accent,true,8),actions),T(i.q,20,ink,true,16),T(label,14,i.answer!=null?good:accent,true,6),
 Choices(i,order,guess,i.answer!=null,guess!=null,correcting?(Action<string>)(s=>SetAnswer(i,s)):null),
 i.unparsed!=null&&i.answer==null?T(Missing(i.unparsed)?"Falta contexto. Edita una copia para añadir el texto necesario.":"Sin resolver · "+i.unparsed,14,red):null)));
 if(correcting)Add(T("Selecciona arriba la opción correcta y confirma el cambio.",15,accent,true,12));
 Add(Row(Btn("+  Nueva pregunta",()=>New(),true),Btn(correcting?"Cancelar edición":i.answer==null?"Confirmar respuesta":"Corregir respuesta",()=>{correcting=!correcting;Render();}),
 Btn(reveal?"Ocultar explicación":"Ver explicación",()=>{if(!reveal&&string.IsNullOrEmpty(i.explanation))Query(true);else{reveal=!reveal;Render();}}),
 i.answer==null?Btn(guess==null?"Consultar Gemini":"Reintentar con Gemini",()=>Query(false)):null,Btn("Banco",()=>{page=2;Render();})));
 if(reveal)Add(Box(V(T("✦   Explicación de Gemini",17,accent,true,8),T(i.explanation,16)),soft,soft));
 }
 void SetAnswer(Item i,string s){
 if(!Confirm("¿Guardar como respuesta correcta?\n\n"+s))return;
 var copy=new System.Web.Script.Serialization.JavaScriptSerializer();
 var updated=copy.Deserialize<Item>(copy.Serialize(i));updated.answer=s;updated.source="Manual";updated.note=updated.unparsed=updated.explanation=null;
 db.Replace(i,updated);ResetSession();Open(updated,order);
 }
 Task<string> chromeJob;
 async void ReadChrome(){
 if(busy)return;busy=true;root.IsEnabled=false;status.Text="Leyendo…";
 try{if(chromeJob!=null&&!chromeJob.IsCompleted)throw new Exception("Chrome sigue ocupado. Usa Pegar texto.");var job=chromeJob=Task.Run(()=>Chrome());if(await Task.WhenAny(job,Task.Delay(10000))!=job)throw new Exception("Chrome tardó demasiado. Usa Pegar texto.");New(await job);}
 catch(Exception e){Info(e.Message);status.Text="Lectura pendiente";}finally{busy=false;root.IsEnabled=true;}
 }
 async void Query(bool explain){
 if(busy||current==null)return;
 if(key==""){Info("Pregunta guardada. Agrega tu clave en Ajustes y vuelve a Resolver para consultar Gemini.");return;}
 var i=current;if(!explain&&i.answer!=null)return;
 busy=true;attempts++;status.Text="Consultando…";root.IsEnabled=false;
 try{
 var prompt=Prompt(i,explain);var raw=await Task.Run(()=>Ask(key,prompt,model,explain));
 Meter(raw);var reply=Decode(raw);connected=true;
 var updated=new System.Web.Script.Serialization.JavaScriptSerializer();var original=i;i=updated.Deserialize<Item>(updated.Serialize(i));
 if(explain){i.explanation=reply;reveal=true;}
 else{try{i.note=Letter(i,reply);i.unparsed=null;}catch(InvalidDataException){i.unparsed=reply;i.note=null;}i.explanation=null;}
 db.Replace(original,i);current=i;
 if(pool!=null){var idx=pool.IndexOf(original);if(idx>=0)pool[idx]=i;}
 }catch(WebException e){errors++;connected=false;Info(NetworkError(e));}
 catch{errors++;Info("No se pudo interpretar o guardar el resultado. Revisa el banco antes de volver a consultar.");}
 finally{busy=false;root.IsEnabled=true;RenderLater();}
 }
 void RenderLater(){if(IsLoaded)Safe(Render);}
 static string NetworkError(WebException e){
 using(var r=e.Response as HttpWebResponse){
 int n=r==null?0:(int)r.StatusCode;
 return n==429?"Se alcanzó el límite de consultas. Inténtalo más tarde.":n==404?"Modelo no disponible. Cambia el modelo en Ajustes.":n==400||n==401||n==403?"Google rechazó la solicitud. Comprueba la clave, los permisos y el modelo.":"No se pudo conectar a Gemini. Revisa tu conexión e inténtalo de nuevo.";
 }}
}
