using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Net;
using System.Text;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;
class Profile{
 public string name="Estudiante",secret="",model="gemini-3.1-flash-lite";
 public int theme=1,last=0,size=0;
}
partial class Study{
 Profile cfg=new Profile();
 static string Protect(string value){
 return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value),null,DataProtectionScope.CurrentUser));
 }
 static string Recover(string s){
 return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s),null,DataProtectionScope.CurrentUser));
 }
 void LoadProfile(){
 if(!File.Exists(prefs))return;
 try{
 cfg=new JavaScriptSerializer().Deserialize<Profile>(File.ReadAllText(prefs))??new Profile();
 if(ValidModel(cfg.model))model=cfg.model;
 if(!string.IsNullOrEmpty(cfg.secret))key=Recover(cfg.secret);
 }catch{key="";cfg.secret="";MessageBox.Show("Se inició sin la clave guardada. Revisa Ajustes.","StudyLens");}
 }
 void SaveProfile(){
 Directory.CreateDirectory(Path.GetDirectoryName(prefs));
 var tmp=prefs+".tmp";File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(cfg));
 if(File.Exists(prefs))File.Replace(tmp,prefs,null);else File.Move(tmp,prefs);
 }
 static bool ValidModel(string s){return s!=null&&Regex.IsMatch(s,@"^gemini-[A-Za-z0-9._-]{1,80}$");}
 static void Validate(string k,string name){
 if(!ValidModel(name))throw new Exception("Escribe el identificador del modelo, por ejemplo gemini-3.1-flash-lite.");
 if(k!=""&&!Regex.IsMatch(k,@"^[A-Za-z0-9_.-]{20,200}$"))throw new Exception("Revisa el formato de tu clave de Gemini.");
 }
 async void TestKey(string k,string name,TextBlock text){
 if(busy)return;
 tested="";
 try{
 Validate(k,name);if(k==""){Info("Escribe una clave primero.");return;}
 busy=true;root.IsEnabled=false;text.Text="Comprobando…";
 await Task.Run(()=>{var req=(HttpWebRequest)WebRequest.Create("https://generativelanguage.googleapis.com/v1beta/models/"+name);
 req.Headers["x-goog-api-key"]=k;req.AllowAutoRedirect=false;req.Timeout=12000;using(var r=req.GetResponse()){}});
 text.Text="●  Modelo accesible";text.Foreground=good;tested=k;testedModel=name;
 }catch(WebException e){text.Text="Sin conexión";text.Foreground=red;Info(NetworkError(e));}
 catch(Exception e){Info(e.Message);}
 finally{root.IsEnabled=true;busy=false;}
 }
 string tested="",testedModel="";
 void Settings(){
 var name=Field(cfg.name);name.MaxLength=32;
 var pass=new PasswordBox{Password=key,Background=bg,Foreground=ink,CaretBrush=ink,BorderBrush=line,Padding=new Thickness(10),MaxLength=200,FontSize=15,Margin=M(0,0,0,10)};
 var remember=new CheckBox{Content="Recordar en este equipo",IsChecked=cfg.secret!="",Foreground=ink,Margin=M(0,6,0,8)};
 var id=Field(model);
 var state=T(connected?"●  Conectado":key==""?"Sin clave":"Clave cargada",14,connected?good:muted,true,12);
 pass.PasswordChanged+=(s,e)=>{state.Text="Sin comprobar";state.Foreground=muted;tested="";};
 id.TextChanged+=(s,e)=>{state.Text="Sin comprobar";state.Foreground=muted;tested="";};
 int theme=cfg.theme;var modes=Row();
 Action show=null;show=()=>{modes.Children.Clear();int n=0;foreach(string mode in new[]{"☀  Claro","☾  Oscuro","Sistema"}){
 int index=n++;modes.Children.Add(ThemeChoice(index,mode,theme==index,()=>{theme=index;show();}));}};show();
 Add(Box(V(T("Apariencia",19,ink,true,12),modes,T("Nombre del perfil local",14,muted,false,6),name)),
 Box(V(End(T("✦  Gemini",19,accent,true,12),state),T("Clave de API",14,muted,false,5),pass,
 Row(Btn("Probar conexión",()=>TestKey(pass.Password.Trim(),id.Text.Trim(),state)),Btn("Cargar TXT",()=>{
 var d=new OpenFileDialog{Filter="Texto|*.txt"};if(d.ShowDialog()!=true)return;
 if(new FileInfo(d.FileName).Length>512)throw new Exception("El archivo debe contener solo la clave.");
 var k=File.ReadAllText(d.FileName).Trim();Validate(k,id.Text.Trim());pass.Password=k;}),Btn("Quitar clave",()=>{pass.Clear();remember.IsChecked=false;})),
 remember,T("Si activas esta opción, Windows cifra la clave para tu usuario. Si la desactivas, solo se conserva durante la sesión.",13,muted,false,14),
 T("Modelo de Gemini",14,muted,false,5),id,Row(Btn("3.1 Flash Lite",()=>id.Text="gemini-3.1-flash-lite"),Btn("3.5 Flash Lite",()=>id.Text="gemini-3.5-flash-lite")))),
 Row(Btn("Guardar cambios",()=>{
 var k=pass.Password.Trim();var m=id.Text.Trim();Validate(k,m);
 var old=cfg;cfg=new Profile{name=string.IsNullOrWhiteSpace(name.Text)?"Estudiante":name.Text.Trim(),theme=theme,model=m,secret=remember.IsChecked==true&&k!=""?Protect(k):"",size=old.size,last=old.last};
 try{SaveProfile();}catch{cfg=old;throw;}
 connected=k!=""&&((k==tested&&m==testedModel)||(connected&&k==key&&m==model));key=k;model=m;tested="";Render();status.Text="Guardado";
 },true),Btn("Cancelar",()=>Render())),
 Box(V(T("Datos locales",18,ink,true,8),T("StudyLens 5.0   ·   "+db.items.Count+" preguntas",14,muted,false,10),
 Row(Btn("Guardar respaldo",()=>{var d=new SaveFileDialog{Filter="Base de datos|*.db",FileName="StudyLens-"+DateTime.Now.ToString("yyyyMMdd-HHmm")+".db"};
 if(d.ShowDialog()==true){File.Copy(file,d.FileName,false);Info("Respaldo guardado.");}}),Btn("Importar",ImportBank)))));
 }
 static void Backup(){
 if(!File.Exists(file))return;
 var path=Path.Combine(dir,"respaldo-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".bak");
 File.Copy(file,path);
 foreach(var p in Directory.GetFiles(dir,"respaldo-*.bak").Where(x=>Regex.IsMatch(Path.GetFileName(x),@"^respaldo-\d{8}-\d{9}\.bak$")).OrderByDescending(x=>x).Skip(5))File.Delete(p);
 }
 [STAThread]public static int Main(string[] args){
 try{
 #if TEST
 if(args.Contains("--test")){Test(args[1]);return 0;}
 #endif
 using(var mutex=new System.Threading.Mutex(false,@"Local\StudyLens5")){
 try{if(!mutex.WaitOne(0)){MessageBox.Show("StudyLens ya está abierto.");return 0;}}catch(System.Threading.AbandonedMutexException){}
 Directory.CreateDirectory(dir);
 if(File.Exists(file)&&!Directory.GetFiles(dir,"respaldo-"+DateTime.Now.ToString("yyyyMMdd")+"-*.bak").Any())Backup();
 using(var b=new Bank(file)){var app=new Application();app.DispatcherUnhandledException+=(s,e)=>{MessageBox.Show(e.Exception.Message,"StudyLens");e.Handled=true;};app.Run(new Study(b));}
 }
 return 0;
 }catch(Exception ex){if(args.Contains("--test"))Console.WriteLine(ex);else MessageBox.Show(ex.Message,"StudyLens");return 1;}
 }
}
