using System.Collections.Generic;
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;
class Setup {
 const string hash="5ECA629AF8BF5EFE7B0CC082AB91839B28C327FEBD19A6AE491FA2F190D01A98";
 static string Hash(string path){using(var h=SHA256.Create()) return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(path))).Replace("-","");}
 static void Build(string file,string dest,bool reference){
 var resolver=new DefaultAssemblyResolver();resolver.AddSearchDirectory(Path.GetDirectoryName(file));
 using(var a=AssemblyDefinition.ReadAssembly(file,new ReaderParameters{AssemblyResolver=resolver,InMemory=true})){
 var m=a.MainModule;var c=m.GetType("BirdAreaPhotoCameraViewController");
 var target=c.NestedTypes.Single(x=>x.Name=="CloseUpTargetInfo");target.IsNestedPrivate=false;target.IsNestedPublic=true;
 foreach(var t in new[]{c,target,m.GetType("DeskBird2D.AbstractViewController"),m.GetType("DeskBird2D.BirdAreaManager"),m.GetType("DeskBird2D.BirdDropItemViewController")}){
 string names=t.Name=="BirdDropItemViewController"?" id initialized isPlayingDropAnimation ":" mainCamera frame currentScale closeUpMinScale closeUpMaxScale birdAreaManager birdArea isPhotoModeActive isTakingPhoto followingTarget cachedCloseUpTargetFrame cachedCloseUpTarget bird brood renderer actionId isOnlineVisitorBird get_BirdId get_StateForDisplay get_playerModel get_birdModel get_localizationModel GetBirdAreaWindowScreenBounds GetFrameScreenRect CreateCloseUpTargetInfo SetFollowingTarget GetCenteredCloseUpTarget IsBirdCloseUpActive TakePhoto IsRenderedInFront originalSize baseCameraSize cachedBorderSprite ";
 foreach(var f in t.Fields) if((t==c||t.Name=="BirdAreaManager"||t.Name=="BirdDropItemViewController")&&names.Contains(" "+f.Name+" ")&&!f.IsStatic){
 var prop=new PropertyDefinition("BL_"+f.Name,PropertyAttributes.None,f.FieldType);
 var attr=MethodAttributes.Public|MethodAttributes.HideBySig|MethodAttributes.SpecialName;
 var get=new MethodDefinition("get_"+prop.Name,attr,f.FieldType);
 t.Methods.Add(get);prop.GetMethod=get;t.Properties.Add(prop);
 var code=get.Body.GetILProcessor();code.Emit(OpCodes.Ldarg_0);code.Emit(OpCodes.Ldfld,f);code.Emit(OpCodes.Ret);
 if(f.Name=="currentScale"||f.Name=="cachedCloseUpTargetFrame"||f.Name=="cachedCloseUpTarget"){
 var set=new MethodDefinition("set_"+prop.Name,attr,m.TypeSystem.Void);
 set.Parameters.Add(new ParameterDefinition(f.FieldType));t.Methods.Add(set);prop.SetMethod=set;
 code=set.Body.GetILProcessor();code.Emit(OpCodes.Ldarg_0);code.Emit(OpCodes.Ldarg_1);code.Emit(OpCodes.Stfld,f);code.Emit(OpCodes.Ret);
 }
 }
 foreach(var b in t.Methods) if(names.Contains(" "+b.Name+" ")) b.IsPublic=true;
 }
 if(!reference)using(var mod=AssemblyDefinition.ReadAssembly("BirdLens.dll")){
 var hooks=mod.MainModule.GetType("BirdLens").Methods;
 var start=c.Methods.Single(x=>x.Name=="Start").Body;
 var last=start.Instructions.Last();last.OpCode=OpCodes.Ldarg_0;
 var il=start.GetILProcessor();il.Emit(OpCodes.Call,m.ImportReference(hooks.Single(x=>x.Name=="Boot")));il.Emit(OpCodes.Ret);
 var save=c.NestedTypes.Single(x=>x.Name.StartsWith("<CapturePhotoCoroutine>")).Methods.Single(x=>x.Name=="MoveNext").Body.Instructions.Single(x=>x.OpCode==OpCodes.Callvirt && ((MethodReference)x.Operand).Name=="GetAutoSavePhoto");
 save.OpCode=OpCodes.Call;save.Operand=m.ImportReference(hooks.Single(x=>x.Name=="AutoSave"));
 }
 a.Write(dest);
 }}
 const string game="Birdwatching Notebook", appId="4111370";
 static string[] Lines(string path){
 try{return File.ReadAllLines(path,System.Text.Encoding.UTF8);}catch(IOException){}catch(UnauthorizedAccessException){}
 return new string[0];
 }
 static string Value(string line,string key){
 var match=System.Text.RegularExpressions.Regex.Match(line,@"^\s*""(?:"+key+@")""\s+""([^""]*)""",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
 return match.Success?match.Groups[1].Value.Replace(@"\\",@"\"):null;
 }
 static string GameFolder(string path){
 if(String.IsNullOrWhiteSpace(path))return null;
 if(File.Exists(path))path=Path.GetDirectoryName(Path.GetFullPath(path));
 var root=new DirectoryInfo(path);
 if(root.Name.Equals("Managed",StringComparison.OrdinalIgnoreCase))root=root.Parent;
 if(root!=null&&root.Name.Equals(game+"_Data",StringComparison.OrdinalIgnoreCase))root=root.Parent;
 if(root==null||!File.Exists(Path.Combine(root.FullName,game+".exe")))return null;
 string dir=Path.Combine(root.FullName,game+"_Data","Managed");
 return File.Exists(Path.Combine(dir,"Assembly-CSharp.dll"))?dir:null;
 }
 static string Reg(string key,string name){
 try{return Microsoft.Win32.Registry.GetValue(key,name,null) as string;}catch{return null;}
 }
 static void AddRoot(HashSet<string> paths,string path){
 if(String.IsNullOrWhiteSpace(path)||!System.Text.RegularExpressions.Regex.IsMatch(path,@"^[A-Za-z]:[\\/]"))return;
 try{if(Directory.Exists(path))paths.Add(Path.GetFullPath(path).TrimEnd('\\')+"\\");}catch(ArgumentException){}catch(IOException){}catch(NotSupportedException){}
 }
 static string[] Search(IEnumerable<string> roots){
 var libs=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 var results=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 foreach(var root in roots){
 AddRoot(libs,root);
 foreach(var sub in new[]{"steamapps","config"})
 foreach(var line in Lines(Path.Combine(root,sub,"libraryfolders.vdf")))AddRoot(libs,Value(line,@"path|\d+"));
 }
 foreach(var lib in libs){
 var apps=Path.Combine(lib,"steamapps");
 var lines=Lines(Path.Combine(apps,"appmanifest_"+appId+".acf"));
 var folder=lines.Select(x=>Value(x,"installdir")).FirstOrDefault(x=>!String.IsNullOrWhiteSpace(x));
 if(folder!=null&&(folder=="."||folder==".."||folder.IndexOfAny(Path.GetInvalidFileNameChars())>=0))folder=null;
 foreach(var name in new[]{folder,"观鸟笔记",game}){
 if(name==null)continue;
 var dir=GameFolder(Path.Combine(apps,"common",name));if(dir!=null)results.Add(dir);
 }
 }
 return results.OrderBy(x=>x).ToArray();
 }
 static string[] Detect(){
 var roots=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 AddRoot(roots,Reg(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath"));
 foreach(string key in new[]{@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam",@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam"})AddRoot(roots,Reg(key,"InstallPath"));
 foreach(var d in DriveInfo.GetDrives()){
 if(d.DriveType!=DriveType.Fixed&&d.DriveType!=DriveType.Removable)continue;
 foreach(string sub in new[]{@"Program Files (x86)\Steam",@"Program Files\Steam","Steam","SteamLibrary",@"Games\Steam",@"Games\SteamLibrary"})AddRoot(roots,Path.Combine(d.Name,sub));
 }
 return Search(roots);
 }
 static string Pick(string[] matches){
 using(var picker=new System.Windows.Forms.OpenFileDialog()){
 picker.Title=matches.Length>1?"发现多个游戏目录，请选择要操作的游戏程序":"请选择游戏文件 Birdwatching Notebook.exe";
 picker.Filter=game+"|"+game+".exe";picker.RestoreDirectory=true;
 if(matches.Length>0)picker.InitialDirectory=Directory.GetParent(matches[0]).Parent.FullName;
 if(picker.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return null;
 var dir=GameFolder(picker.FileName);
 if(dir==null)throw new Exception("游戏目录无效，未修改文件。");
 return dir;
 }}
 // Known output of the 0.6.1, 0.7 and 0.8 patchers on Official-1.6.1.
 const string patched="E9CA682FD92DFE4C2C873DFD53E4C4C0B16709DD88190ABF98351DF1F1B2A958";
 static void Apply(string dir,bool restore){
  string file=Path.Combine(dir,"Assembly-CSharp.dll"),backup=file+".birdlens.original";
  string stamp=file+".birdlens.sha256",plugin=Path.Combine(dir,"BirdLens.dll");
  string current=Hash(file);
  bool clean=current==hash;
  if(!clean && current!=patched)
   throw new Exception("游戏版本不兼容或有未知修改。未覆盖任何文件。请确认游戏为 Official-1.6.1，并检查其他模组。");
  if(!clean && (!File.Exists(backup)||Hash(backup)!=hash))
   throw new Exception("缺少有效的原版备份。请先在 Steam 验证游戏文件完整性，再运行 Install.cmd。");
  if(String.Equals(Path.GetFullPath(plugin),Path.GetFullPath("BirdLens.dll"),StringComparison.OrdinalIgnoreCase))
   throw new Exception("请将安装包解压到游戏目录以外的文件夹，再运行安装器。");
  string[] paths={backup,stamp,plugin,file};
  foreach(string path in paths){
   if(Directory.Exists(path)||(File.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0))
    throw new Exception("检测到同名目录或链接，已停止。请检查 "+path);
  }
  bool leftovers=paths.Take(3).Any(File.Exists);
  if(restore&&clean&&!leftovers){Console.WriteLine("已是原版。Restored.");return;}
  if(!restore&&!clean&&File.Exists(plugin)&&Hash(plugin)==Hash("BirdLens.dll")
     &&File.Exists(stamp)&&File.ReadAllText(stamp)==patched){
   Console.WriteLine("已安装 BirdLens 0.9.0，文件校验正常，无需重复安装。Installed.");return;
  }
  string root=Directory.GetParent(dir).Parent.FullName;
  string stage=Path.Combine(root,"BirdLens-Backups",DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8));
  Directory.CreateDirectory(stage);
  string[] next=paths.Select(p=>Path.Combine(stage,Path.GetFileName(p)+".new")).ToArray();
  string[] old=paths.Select(p=>Path.Combine(stage,Path.GetFileName(p)+".bak")).ToArray();
  var changed=new Stack<int>();
  bool keep=leftovers;
  try{
   if(!restore){
    File.Copy(clean?file:backup,next[0]);
    if(Hash(next[0])!=hash)throw new Exception("原版备份校验失败。");
    Build(clean?file:backup,next[3],false);
    if(Hash(next[3])!=patched)throw new Exception("生成的游戏补丁校验失败，请重新解压官方发布包。");
    File.WriteAllText(next[1],patched);
    File.Copy("BirdLens.dll",next[2]);
    if(Hash(next[2])!=Hash("BirdLens.dll"))throw new Exception("模组复制失败。");
   }else if(!clean){
    File.Copy(backup,next[3]);
    if(Hash(next[3])!=hash)throw new Exception("还原校验失败。");
   }
   if(Hash(file)!=current)throw new Exception("游戏文件发生变化，已取消。");
   // Install the camera hook last. On restore remove it before the plugin.
   foreach(int i in (restore?new[]{3,2,1,0}:new[]{0,1,2,3})){
    if(i==3 && clean==restore)continue;
    if(File.Exists(next[i])){
     if(File.Exists(paths[i]))File.Replace(next[i],paths[i],old[i]);
     else File.Move(next[i],paths[i]);
    }else if(File.Exists(paths[i]))File.Move(paths[i],old[i]);
    else continue;
    changed.Push(i);
   }
   if(Hash(file)!=(restore?hash:patched))throw new Exception("安装后校验失败。");
  }catch{
   bool failed=false;
   while(changed.Count>0){
    int i=changed.Pop();
    try{
     if(File.Exists(old[i])){
      if(File.Exists(paths[i]))File.Replace(old[i],paths[i],null);
      else File.Move(old[i],paths[i]);
     }else File.Delete(paths[i]);
    }catch(Exception err){failed=true;Console.Error.WriteLine(err.Message);}
   }
   if(failed){keep=true;Console.Error.WriteLine("回滚不完整，请保留 "+stage+" 并使用 Steam 验证游戏文件。");}
   throw;
  }finally{
   try{
    foreach(string p in next)if(File.Exists(p))File.Delete(p);
    if(!keep&&File.Exists(old[3])&&Hash(old[3])==hash)File.Delete(old[3]);
    if(!Directory.EnumerateFileSystemEntries(stage).Any())Directory.Delete(stage);
    else Console.WriteLine("已保留备份："+stage);
   }catch(Exception e){Console.Error.WriteLine("请检查备份目录 "+stage+" "+e.Message);}
  }
  if(restore)Console.WriteLine("已还原原版。Restored.");
  else Console.WriteLine((clean?(leftovers?"已备份残留并重新安装。":"安装完成。"):"已升级或修复。")+" BirdLens 0.9.0 Installed. F8 自动拍照 / F9 模组设置");
 }
 [STAThread]
 static int Main(string[] args){
 try{
 if(args.Length<1){Console.WriteLine("Use Install.cmd or Restore.cmd.");return 1;}
 string action=args[0].ToLowerInvariant();
 if(action!="install"&&action!="restore"&&action!="find"&&action!="ref")return 1;
 string dir=null;
 if(args.Length>1){
 dir=action=="ref"?Path.GetFullPath(args[1]):GameFolder(args[1]);
 if(dir==null)throw new Exception("游戏目录无效，未修改文件。");
 }else{
 var dirs=Detect();
 foreach(string match in dirs)Console.WriteLine("Found: "+match);
 if(action=="find"){if(dirs.Length==0)Console.WriteLine("Not found. Install.cmd will ask you to select the game executable.");return dirs.Length==0?1:0;}
 if(dirs.Length==1)dir=dirs[0];else dir=Pick(dirs);
 if(dir==null){Console.WriteLine("Cancelled. No changes made.");return 1;}
 }
 Console.WriteLine("Target: "+dir);
 if(action=="find")return 0;
 if(action!="ref"&&System.Diagnostics.Process.GetProcessesByName(game).Length>0)throw new Exception("请先完全退出游戏。");
 Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
 if(action=="ref"){
  string file=Path.Combine(dir,"Assembly-CSharp.dll");
  if(Hash(file)!=hash)throw new Exception("需要未修改的游戏程序集。");
  Build(file,args[2],true);return 0;
 }
 using(var gate=new System.Threading.Mutex(false,@"Local\BirdLens.Setup.4111370")){
  try{if(!gate.WaitOne(0))throw new Exception("另一个安装器正在运行。");}
  catch(System.Threading.AbandonedMutexException){}
  try{Apply(dir,action=="restore");}finally{gate.ReleaseMutex();}
 }
 return 0;
 }catch(Exception e){Console.Error.WriteLine("操作失败："+e.Message);return 1;}
 }}

