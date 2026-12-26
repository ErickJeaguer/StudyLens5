using System;
using System.IO;
using System.Linq;


using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Diagnostics;
using System.Net;
partial class Study {
 static string Decode(string raw){
 dynamic r=new JavaScriptSerializer().DeserializeObject(raw);
 foreach(dynamic part in r["candidates"][0]["content"]["parts"]){
 if(part.ContainsKey("text")&&!part.ContainsKey("thought")&&!string.IsNullOrWhiteSpace((string)part["text"]))return ((string)part["text"]).Trim();}
 throw new Exception();
 }
 
 string model="gemini-3.1-flash-lite";
 int attempts,local,errors,unknown;
 long incoming,visible,thoughts,total;
 static string Short(Item i,string note){
 var a=note.Split('\n')[0].Trim().Trim('*');
 return i.choices.Contains(a)?Answer(i,a):note;
 }

 static bool Missing(string s){
 return Regex.IsMatch(s.Trim(),@"(?i)^(?:\?|contexto|falta[_ ]contexto|insuficiente|no se puede determinar|información insuficiente)[.!]?$|(?:falta (?:el )?(?:texto|contexto|información)|necesito (?:el |más )?(?:texto|contexto|información)|sin el texto|no hay suficiente información|no se (?:puede|proporciona|incluye) (?:determinar|el texto))");
 }
 static string Letter(Item i,string raw){
 var s=raw.Trim().Trim('*','~','"',(char)39,(char)96).Trim();
 if(Missing(s))throw new InvalidDataException();
 if(Regex.IsMatch(s,@"^[A-Da-d]$")){int n=char.ToUpperInvariant(s[0])-65;if(n>=i.choices.Length)throw new InvalidDataException();return i.choices[n];}
 var matches=i.choices.Where(x=>Item.Norm(x)==Item.Norm(s)).ToArray();
 if(matches.Length==1)return matches[0];
 s=Regex.Replace(s,@"(?i)^(?:la\s+)?(?:respuesta|alternativa|opción|opcion)(?:\s+correcta)?(?:\s+es)?\s*[:\-]?\s*(?:la\s+)?(?:opción\s+)?","").Trim('*',' ');
 var m=Regex.Match(s,@"(?is)^\(?([a-d])(?:\s*$|[.)\]:\-]\s*(.*)$|\s+(.*)$)");
 if(!m.Success)throw new InvalidDataException();
 int j=char.ToUpperInvariant(m.Groups[1].Value[0])-'A';
 if(j>=i.choices.Length)throw new InvalidDataException();
 string tail=(m.Groups[2].Value+m.Groups[3].Value).Trim('*',' ','.','\r','\n');
 if(tail.Length>0&&!string.Equals(Item.Norm(tail),Item.Norm(i.choices[j]).TrimEnd('.'),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
 return i.choices[j];
 }


 static string Prompt(Item i,bool explain){
 return (explain?"Explica en español en 40 palabras. Comprueba la clave si existe.":"Solo la letra correcta. Si falta un texto necesario escribe CONTEXTO. Si es ambiguo escribe ?.")+"\n"+i.q+"\n"+string.Join("\n",i.choices.Select((x,j)=>((char)('A'+j))+". "+x))+(explain&&i.answer!=null?"\nClave: "+i.answer:"");
 }
 void Meter(string raw){
 var r=(Dictionary<string,object>)new JavaScriptSerializer().DeserializeObject(raw);
 if(!r.ContainsKey("usageMetadata")){unknown++;return;}
 var m=(Dictionary<string,object>)r["usageMetadata"];
 Func<string,long> n=x=>m.ContainsKey(x)?Convert.ToInt64(m[x]):0L;
 incoming+=n("promptTokenCount");visible+=n("candidatesTokenCount");thoughts+=n("thoughtsTokenCount");total+=n("totalTokenCount");
 if(!m.ContainsKey("totalTokenCount"))unknown++;
 }
 static string Ask(string k,string prompt,string chosen,bool explain){
 var json=new JavaScriptSerializer();
 var options=new Dictionary<string,object>();options["maxOutputTokens"]=explain?512:128;if(chosen.StartsWith("gemini-3")&&chosen.Contains("flash"))options["thinkingConfig"]=new{thinkingLevel="minimal"};
 var bytes=System.Text.Encoding.UTF8.GetBytes(json.Serialize(new{contents=new[]{new{parts=new[]{new{text=prompt}}}},generationConfig=options}));
 var req=(HttpWebRequest)WebRequest.Create("https://generativelanguage.googleapis.com/v1beta/models/"+chosen+":generateContent");
 req.AllowAutoRedirect=false;req.Timeout=45000;req.ReadWriteTimeout=45000;
 req.Method="POST";req.ContentType="application/json";req.Headers["x-goog-api-key"]=k;
 using(var stream=req.GetRequestStream())stream.Write(bytes,0,bytes.Length);
 using(var res=req.GetResponse())using(var reader=new StreamReader(res.GetResponseStream()))return reader.ReadToEnd();
 }
 static string Clean(string raw){
 var s=raw.Replace("\r","").Replace('\u00a0',' ').Replace("\uFFFC","").Trim();
 var last=Regex.Match(s,@"(?im)^[ \t]*La respuesta correcta es\s*:\s*[^\n]+");
 if(last.Success)s=s.Substring(0,last.Index+last.Length);
 else s=Regex.Split(s,@"(?im)^[ \t]*(?:Siguiente página|Página anterior|Terminar intento|Finalizar intento|Navegación (?:por|del) el cuestionario|Navegación del cuestionario|Quitar mi elección|Borrar mi elección|Bloques|Volver arriba|Actividad previa|Actividad siguiente|Tiempo restante|Ir a\.\.\.)[^\n]*$").Where(x=>Regex.IsMatch(x,@"(?im)^\s*(?:a[.)]|verdadero\s*$)")).FirstOrDefault()??s;
 s=Regex.Replace(s,@"(?im)^[ \t]*(?:Pregunta\s*\d+\s+Respuesta|Respuesta|Seleccione una(?: opción)?[:.]?|Retroalimentación|Respuesta correcta|Respuesta incorrecta|Desmarcar|Marcar pregunta)[ \t]*$","");
 s=Regex.Split(s,@"(?im)^[ \t]*(?:Pregunta\s*\d+|Se puntúa[^\n]*|Enunciado de la pregunta|Texto de la pregunta|Sin responder aún|Correcta|Incorrecta)[ \t]*$").Last().Trim();
 return Regex.Replace(s,@"\n{2,}","\n");
 }
 static string Chrome(){
 bool found=false;
 foreach(var p in Process.GetProcessesByName("chrome"))using(p){
 if(p.MainWindowHandle==IntPtr.Zero||p.MainWindowTitle.Length==0)continue;
 found=true;
 var root=AutomationElement.FromHandle(p.MainWindowHandle);
 foreach(AutomationElement doc in root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document))){
 if(doc.Current.IsOffscreen)continue;
  if(!Regex.IsMatch(doc.Current.Name+" "+p.MainWindowTitle,@"(?i)simulador|cuestionario|quiz|práctica|revisión del intento|evaluación|examen|pregunta|moodle"))continue;
 var lines=new List<string>();
 var radios=new List<string>();
 foreach(AutomationElement el in doc.FindAll(TreeScope.Descendants,new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text),new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.RadioButton)))){
 var t=el.Current.Name.Trim();if(t=="")continue;
 if(el.Current.ControlType==ControlType.RadioButton)radios.Add(t);
 else lines.Add(t);}
 var raw=string.Join("\n",lines);
 var candidates=new List<string>{raw};
 object tp;
 if(doc.TryGetCurrentPattern(TextPattern.Pattern,out tp))candidates.Add(((TextPattern)tp).DocumentRange.GetText(40000));
 var parsed=ParsePage(raw,radios,candidates);if(parsed!=null)return parsed;
 }}
 throw new Exception(found?"Chrome no entregó todas las opciones. Copia el enunciado y las respuestas y usa Pegar texto.":"Abre el cuestionario en Chrome sin minimizarlo.");
 }
 static string ParsePage(string raw,List<string> radios,List<string> candidates){
 if(radios.Count==2||radios.Count==4){
 var stem=Clean(raw).Split(new[]{radios[0]},StringSplitOptions.None)[0].Trim();
 if(!Regex.IsMatch(raw,"(?i)La respuesta correcta es")&&stem.Length>5&&stem.Length<2000&&raw.Contains(radios[0]))
 candidates.Add(stem+"\n"+string.Join("\n",radios.Select((v,n)=>((char)('a'+n))+". "+Regex.Replace(v,@"(?i)^[a-d][.)]\s*",""))));
 }
 foreach(var c in candidates){
 try{
 var clean=Clean(c);var i=Item.Read(clean);
 if(i.q.Length>3500||i.choices.Any(x=>x.Length>1500)||Regex.IsMatch(clean,@"(?i)https?://|sesskey=|@|Cerrar sesión|Área personal"))continue;
 if(radios.Count>0&&i.choices.Length!=radios.Count)continue;
 return i.q+"\n"+string.Join("\n",i.choices.Select((v,n)=>((char)('a'+n))+". "+v))+(i.answer==null?"":"\nLa respuesta correcta es: "+i.answer);
 }catch(Exception){}
 }
 return null;
 }
 static string Answer(Item i,string answer){
 int index=Array.IndexOf(i.choices,answer);
 if(index<0)throw new Exception("No se encontró la alternativa.");
 return ((char)('A'+index))+". "+answer;
 }

}
