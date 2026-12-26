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
class Item {
 public string q,answer,source,note,explanation,unparsed;
 public string[] choices;
 public int hits,miss; public bool review,star; public string topic;
 public override string ToString(){return (answer==null?"○  ":"✓  ")+q.Split('\n')[0];}
 public static string Norm(string x){return Regex.Replace(x.Trim(),@"\s+"," ");}
 public string Key(){return new JavaScriptSerializer().Serialize(new[]{Norm(q)}.Concat(choices.Select(Norm).OrderBy(x=>x,StringComparer.Ordinal)).ToArray());}
 public static Item Read(string s){
 s=s.Replace("\r","").Replace('\u00a0',' ').Trim();
  s=Regex.Replace(s,@"(?im)^[ \t]*(?:Pregunta \d+ Respuesta|Respuesta|Retroalimentación|Respuesta correcta|Respuesta incorrecta)[ \t]*$","");
 var feedback=Regex.Split(s,@"(?i)La respuesta correcta es\s*:\s*");
 if(feedback.Length>2)throw new Exception("Importa una sola pregunta a la vez.");
 s=Regex.Split(feedback[0],@"(?im)^\s*Pregunta\s*\d+\s*$").Last();
 s=Regex.Split(s,@"(?im)^[ \t]*(?:Se puntúa[^\n]*|Enunciado de la pregunta|Texto de la pregunta|Correcta|Incorrecta|Marcar pregunta|Sin responder aún)[ \t]*$").Last();
 s=Regex.Replace(s,@"(?im)^[ \t]*(?:Seleccione una:|Retroalimentación|Respuesta correcta|Respuesta incorrecta|Correcta|Incorrecta|Respuesta|Pregunta \d+ Respuesta|Quitar mi elección|Borrar mi elección|Siguiente página)[ \t]*$","");
 s=Regex.Replace(s,@"(?im)^[ \t]*([a-d])\s*\n[ \t]*\.[ \t]*","$1. ");
 var a=Regex.Split(s,@"(?im)^[ \t]*([a-d])[.)]\s*");
 if(a.Length==1){
 s=Regex.Replace(s,@"(?im)^[ \t]*(Verdadero|Falso)[ \t]*$",m=>m.Value.Trim().ToLowerInvariant()=="verdadero"?"a. Verdadero":"b. Falso");
 a=Regex.Split(s,@"(?im)^[ \t]*([a-d])[.)]\s*");
 }
 if((a.Length!=5&&a.Length!=9)||a[0].Trim()=="")throw new Exception("Usa un enunciado y 2 o 4 opciones en líneas separadas con a. b. c. d.");
 var it=new Item{q=a[0].Trim(),choices=new string[a.Length/2]};
 for(int i=0;i<it.choices.Length;i++){
 if(a[2*i+1].ToLowerInvariant()[0]!='a'+i)throw new Exception("Revisa el orden de las letras.");
 it.choices[i]=Norm(a[2*i+2]);
 }
 if(it.choices.Any(x=>x=="")||it.choices.Distinct().Count()!=it.choices.Length)throw new Exception("Hay opciones vacías o repetidas.");
 if(feedback.Length==2){
 var t=Norm(feedback[1]);
 it.answer=it.choices.FirstOrDefault(x=>t==x||t==x+".");
 if(it.answer==null)throw new Exception("La solución no coincide. Deja solo el texto exacto de la opción tras «La respuesta correcta es:».");
 it.source="Texto importado";
 }
 return it;
 }
}
class Bank:IDisposable{
 const string lib="winsqlite3.dll";
 [DllImport(lib,CharSet=CharSet.Unicode)]static extern int sqlite3_open16(string path,out IntPtr db);
 [DllImport(lib)]static extern int sqlite3_close(IntPtr db);
 [DllImport(lib,CharSet=CharSet.Unicode)]static extern int sqlite3_prepare16_v2(IntPtr db,string sql,int n,out IntPtr stmt,IntPtr tail);
 [DllImport(lib,CharSet=CharSet.Unicode)]static extern int sqlite3_bind_text16(IntPtr stmt,int i,string value,int n,IntPtr d);
 [DllImport(lib)]static extern int sqlite3_step(IntPtr stmt);
 [DllImport(lib)]static extern IntPtr sqlite3_column_text16(IntPtr stmt,int i);
 [DllImport(lib)]static extern int sqlite3_finalize(IntPtr stmt);
 IntPtr db;
 JavaScriptSerializer json=new JavaScriptSerializer();
 public List<Item> items=new List<Item>();
 readonly Dictionary<string,Item> index=new Dictionary<string,Item>();
 public Bank(string path){
 if(sqlite3_open16(path,out db)!=0)throw new Exception("No se pudo abrir la base de datos.");
 try{
 Run("CREATE TABLE IF NOT EXISTS banco(id TEXT PRIMARY KEY, datos TEXT NOT NULL)");
 Run("SELECT datos FROM banco ORDER BY rowid DESC");
 foreach(var i in items)index[i.Key()]=i;
 }catch{Dispose();throw;}
 }
 void Run(string sql,params string[] values){
 IntPtr stmt;
 if(sqlite3_prepare16_v2(db,sql,-1,out stmt,IntPtr.Zero)!=0)throw new Exception("Error al abrir el banco.");
 try{
 for(int i=0;i<values.Length;i++)if(sqlite3_bind_text16(stmt,i+1,values[i],-1,new IntPtr(-1))!=0)throw new Exception("Error de escritura.");
 int r;
 while((r=sqlite3_step(stmt))==100)items.Add(json.Deserialize<Item>(Marshal.PtrToStringUni(sqlite3_column_text16(stmt,0))));
 if(r!=101)throw new Exception("No se guardó. Revisa el espacio y cierra otras instancias.");
 }finally{sqlite3_finalize(stmt);}
 }
 public void Save(Item i){Run("INSERT OR REPLACE INTO banco VALUES(?,?)",i.Key(),json.Serialize(i));}
 public Item Find(Item i){Item found;index.TryGetValue(i.Key(),out found);return found;}
 public void Replace(Item old,Item updated){Save(updated);items[items.IndexOf(old)]=updated;index[updated.Key()]=updated;}
 public void Merge(List<Item> rows){
 Run("BEGIN IMMEDIATE");
 try{foreach(var i in rows)Save(i);Run("COMMIT");}
 catch{Run("ROLLBACK");throw;}
 items.InsertRange(0,rows);foreach(var i in rows)index[i.Key()]=i;
 }
 public string Add(Item i){
 var old=Find(i);
 if(old!=null){
 if(i.answer==null||old.answer==i.answer)return "Ya estaba en tu banco.";
 if(old.answer!=null)throw new Exception("Las claves se contradicen. Se conservó la anterior.");
 i.review=old.review;i.star=old.star;i.topic=old.topic;i.hits=old.hits;i.miss=old.miss;
 }
 Save(i);index[i.Key()]=i;items.Remove(old);items.Insert(0,i);return "Pregunta guardada.";
 }
 public void Dispose(){sqlite3_close(db);}
}
