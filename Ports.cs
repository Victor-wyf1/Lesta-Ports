using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

[assembly:System.Reflection.AssemblyVersion("2.5.1.0")]
[assembly:System.Reflection.AssemblyFileVersion("2.5.1.0")]
[assembly:System.Reflection.AssemblyProduct("Lesta Ports Community Installer")]
partial class Ports {
 const string Link="https://github.com/Victor-wyf1/Lesta-Ports/releases/download/8873943/";
 const string Dorm="AzurDorm-Static-8873943.zip", AL="AL-All-8873943.zip", Pack="WG-12-Ports-8873943.zip", Table="DesignerTable-8873943.zip";
 const long Block=384L*1024*1024;
 static string cache=AppDomain.CurrentDomain.BaseDirectory;
 static Dictionary<string,string> hashes=new Dictionary<string,string>();
 static string Hex(byte[] b){return BitConverter.ToString(b).Replace("-","").ToLowerInvariant();}
 static string Hash(Stream input){using(var sha=SHA256.Create())return Hex(sha.ComputeHash(input));}
 static string Hash(string path){using(var input=File.OpenRead(path))return Hash(input);}
 static bool Valid(string file,string key){return File.Exists(file)&&Hash(file)==hashes[key];}
 static string Fetch(string key){
  string dest=Path.Combine(cache,key);
  if(Valid(dest,key))return dest;
  if(File.Exists(dest))throw new IOException("校验失败，请移走此文件后重试 "+dest);
  string tmp=dest+".downloading";
  for(int i=0;i<4;i++){
   try{
    var req=(HttpWebRequest)WebRequest.Create(Link+key);
    req.UserAgent="LestaPorts/8873943";req.Timeout=60000;req.ReadWriteTimeout=90000;
    using(var resp=req.GetResponse())
    using(var src=resp.GetResponseStream())
    using(var dst=new FileStream(tmp,FileMode.Create,FileAccess.Write)){
     byte[] buffer=new byte[262144];int n;long next=0;
     while((n=src.Read(buffer,0,buffer.Length))>0){
      dst.Write(buffer,0,n);
      if(dst.Position>=next){Console.Write("\r{0}  {1} / {2} MiB     ",key,dst.Position>>20,resp.ContentLength>>20);next=dst.Position+4194304;}
     }
    }
    Console.WriteLine();
    if(!Valid(tmp,key))throw new IOException("SHA-256 校验失败");
    File.Move(tmp,dest);return dest;
   }catch(Exception e){Console.WriteLine(e.Message);if(i==3)throw;System.Threading.Thread.Sleep(3000*(1+i));}
  }
  throw new IOException();
 }
 static string Download(string name){
  if(name==Dorm||name==Table||name==AL)return Fetch(name);
  string zip=Path.Combine(cache,Pack),partial=zip+".partial";
  if(Valid(zip,Pack))return zip;
  if(File.Exists(zip))throw new IOException("完整包校验失败，请移走后重试 "+zip);
  if(Valid(partial,Pack)){File.Move(partial,zip);return zip;}
  using(var w=new FileStream(partial,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
   byte[] buf=new byte[1048576];
   for(int i=1;i<=30;i++){
    string key=Pack+"."+i.ToString("000");
    long pos=(i-1)*Block;
    if(i<30 && w.Length>=pos+Block){
     w.Position=pos;
     using(var h=SHA256.Create()){
      for(long k=0;k<Block;){
       int n=w.Read(buf,0,(int)Math.Min(buf.Length,Block-k));if(n==0)throw new EndOfStreamException();
       h.TransformBlock(buf,0,n,null,0);k+=n;
      }
      h.TransformFinalBlock(buf,0,0);
      if(Hex(h.Hash)==hashes[key]){Console.WriteLine("已校验 "+key);continue;}
     }
    }
    w.SetLength(pos);w.Position=pos;
    bool local=File.Exists(Path.Combine(cache,key));
    var part=Fetch(key);
    using(var f=File.OpenRead(part))f.CopyTo(w);
    w.Flush(true);
    if(!local)File.Delete(part);
    Console.WriteLine("已合并 {0}/30",i);
   }
  }
  Console.WriteLine("正在校验完整压缩包…");
  if(!Valid(partial,Pack))throw new IOException("合并校验失败");
  File.Move(partial,zip);return zip;
 }
 static string Safe(string root,string rel){
  if(rel.Contains(":")||rel.Contains("..")||Path.IsPathRooted(rel)||String.IsNullOrEmpty(rel))throw new IOException("路径异常 "+rel);
  string p=Path.GetFullPath(Path.Combine(root,rel));
  if(!p.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException("路径异常 "+rel);
  for(string a=p;a!=null;a=Path.GetDirectoryName(a)){
   if((File.Exists(a)||Directory.Exists(a))&&(File.GetAttributes(a)&FileAttributes.ReparsePoint)!=0)throw new IOException("不支持链接目录 "+a);
  }
  return p;
 }
 static void Closed(){if(System.Diagnostics.Process.GetProcessesByName("Korabli64").Length>0)throw new IOException("请完全退出莱服后重试。");}
 static void Install(string root,string name,string zip){
  Closed();
  string label=name==AL?"AL":name==Pack?"Ports12":name==Dorm?"Dorm":"Table";
  string log=Safe(root,"LestaPorts-8873943-"+label+".txt");
  bool upgrade=name==AL && File.Exists(log);
  if(!upgrade && File.Exists(log))throw new IOException("已存在安装记录。如需重装请先卸载本组件。");
  var list=new List<string>();
  if(upgrade){
   var allow=new HashSet<string>(FileLines(label));
   foreach(string line in File.ReadAllLines(log)){
    if(!allow.Contains(line))throw new IOException("旧版记录不匹配，未改动游戏。");
    string file=Safe(root,line.Substring(66));
    if(File.Exists(file)&&Hash(file)==line.Substring(0,64))list.Add(line);
   }
  }
  var missing=new List<ZipArchiveEntry>();
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  Console.WriteLine("正在检查文件冲突…");
  using(var stream=File.OpenRead(zip)){
   if(Hash(stream)!=hashes[name])throw new IOException("压缩包不匹配");
   stream.Position=0;
   using(var z=new ZipArchive(stream,ZipArchiveMode.Read)){
    foreach(var e in z.Entries){
     if(!e.FullName.StartsWith("res_mods/",StringComparison.Ordinal))continue;
     string rel=e.FullName.Substring(9);
     string p=Safe(root,rel);
     if(!seen.Add(p))throw new IOException("重复文件 "+rel);
     if(File.Exists(p)){
      if(rel=="PnFModsLoader.py")continue;
      using(var a=e.Open())if(Hash(a)!=Hash(p))throw new IOException("已有同名文件且内容不同，未覆盖。请先备份并移走冲突文件。\n"+p);
     }else missing.Add(e);
    }
    if(missing.Count==0){Console.WriteLine("全部文件已存在，未覆盖。");return;}
    Closed();
    var made=new List<string>();
    try{
     foreach(var e in missing){
      string rel=e.FullName.Substring(9),p=Safe(root,rel);
      Directory.CreateDirectory(Path.GetDirectoryName(p));
      using(var a=e.Open())using(var b=new FileStream(p,FileMode.CreateNew,FileAccess.Write)){
       made.Add(p);a.CopyTo(b);
      }
      string digest=Hash(p);
      using(var a=e.Open())if(Hash(a)!=digest)throw new IOException("写入校验失败 "+p);
      list.Add(digest+"  "+rel);
      if(made.Count%250==0)Console.Write("\r安装 {0}/{1}     ",made.Count,missing.Count);
     }
     string target=upgrade?log+"."+Guid.NewGuid().ToString("N")+".tmp":log;
     using(var f=new FileStream(target,FileMode.CreateNew,FileAccess.Write)){
      made.Add(target);using(var writer=new StreamWriter(f))foreach(string s in list)writer.WriteLine(s);
     }
     if(upgrade)File.Replace(target,log,null);
    }catch{foreach(string p in made)try{File.Delete(p);}catch{}throw;}
    Console.WriteLine("\n安装完成，新增 {0} 个文件。",missing.Count);
   }
  }
 }
 static void Remove(string root,string name){
  Closed();
  string label=name==AL?"AL":name==Pack?"Ports12":name==Dorm?"Dorm":"Table";
  string log=Safe(root,"LestaPorts-8873943-"+label+".txt");
  if(!File.Exists(log))throw new IOException("没有本工具生成的安装记录，未删除任何文件。");
  var allowed=new HashSet<string>(FileLines(label));
  foreach(string line in File.ReadAllLines(log)){
   if(!allowed.Contains(line))throw new IOException("安装记录不匹配，已停止。");
  }
  int kept=0,count=0;
  foreach(string line in File.ReadAllLines(log)){
   if(!allowed.Contains(line))throw new IOException("清单异常");
   string rel=line.Substring(66),p=Safe(root,rel);
   if(!File.Exists(p))continue;
   if(rel=="PnFModsLoader.py"||Hash(p)!=line.Substring(0,64)){kept++;continue;}
   File.Delete(p);count++;
  }
  File.Delete(log);
  Console.WriteLine("已卸载 {0} 个文件，保留 {1} 个共享加载器或已变更文件。",count,kept);
 }
 static string[] FileLines(string name){
  using(var s=typeof(Ports).Assembly.GetManifestResourceStream(name))
  using(var r=new StreamReader(s))return r.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
 }
 static string SelectBuild(string dir){
  string bin=Path.Combine(dir,"bin");
  if(!Directory.Exists(bin))throw new IOException("请选择包含 bin 的游戏根目录。");
  string build=Directory.GetDirectories(bin)
   .Where(p=>Path.GetFileName(p).All(c=>c>='0'&&c<='9') && File.Exists(Path.Combine(p,"bin64","Korabli64.exe")))
   .OrderByDescending(p=>Path.GetFileName(p).TrimStart('0').Length)
   .ThenByDescending(p=>Path.GetFileName(p).TrimStart('0'),StringComparer.Ordinal)
   .ThenBy(p=>Path.GetFileName(p).Length).FirstOrDefault();
  if(build==null)throw new IOException("bin 下找不到包含 bin64/Korabli64.exe 的数字版本目录。");
  return build;
 }

 static readonly string[] titles="愚人节 干船坞 敦刻尔克 汉堡 百慕大 意大利 伦敦 马赛 纽约 里约热内卢 鹿特丹 Twitch 设计师工台 碧蓝航线宿舍".Split(' ');
 sealed class Item {
  public long off; public int len,mask; public string line,path;
  public Item(string l){var a=l.Split(new[]{' '},4);off=long.Parse(a[0]);len=int.Parse(a[1]);mask=int.Parse(a[2]);line=a[3];path=line.Substring(66);}
  public bool MainFile {get{return path.EndsWith("/Main.py");}}
 }
 static Item[] Catalog(){return FileLines("Index").Select(x=>new Item(x)).ToArray();}
 static void CopyBytes(Stream src,Stream dst,long count){
  byte[] buf=new byte[131072];
  while(count>0){int n=src.Read(buf,0,(int)Math.Min(count,buf.Length));if(n==0)throw new EndOfStreamException();dst.Write(buf,0,n);count-=n;}
 }
 static void ReadSpan(long pos,long end,Stream dst,bool skin){
  while(pos<end){
   string key=skin?AL:Pack+"."+((pos/Block)+1).ToString("000");
   long start=skin?pos:pos%Block,len=skin?end-pos:Math.Min(end-pos,Block-start);
   string full=Path.Combine(cache,skin?AL:Pack),part=Path.Combine(cache,key);
   if(File.Exists(full)||File.Exists(part)){
    bool all=File.Exists(full);
    using(var f=File.OpenRead(all?full:part)){f.Position=all?pos:start;CopyBytes(f,dst,len);}
   }else{
    long saved=dst.Position;
    for(int t=0;;t++){
     try{
      var req=(HttpWebRequest)WebRequest.Create(Link+key);req.AddRange(start,start+len-1);req.Timeout=45000;req.ReadWriteTimeout=60000;req.UserAgent="LestaPorts-Select/1";
      using(var r=(HttpWebResponse)req.GetResponse()){
       if((int)r.StatusCode!=206||!(r.Headers["Content-Range"]??"").StartsWith("bytes "+start+"-"+(start+len-1)+"/"))throw new IOException("下载服务器未返回指定片段 "+key);
       using(var f=r.GetResponseStream())CopyBytes(f,dst,len);
      }break;
     }catch{dst.Position=saved;if(t>=3)throw;System.Threading.Thread.Sleep(1200*(1+t));}
    }
   }
   pos+=len;
  }
 }
 static void Gather(List<Item> todo,string stage,bool skin=false){
  int a=0;
  while(a<todo.Count){
   int b=a+1;long start=todo[a].off,end=start+todo[a].len;
   while(b<todo.Count&&todo[b].off-end<262144&&todo[b].off+todo[b].len-start<33554432){end=todo[b].off+todo[b].len;b++;}
   Console.WriteLine("获取并校验文件 "+b+" / "+todo.Count);
   using(var ms=new MemoryStream((int)(end-start))){
    ReadSpan(start,end,ms,skin);
    for(;a<b;a++){
     var x=todo[a];ms.Position=x.off-start;string file=Path.Combine(stage,x.off.ToString());
     using(var dst=new FileStream(file,FileMode.CreateNew)){
      if(skin){using(var src=new MemoryStream(ms.GetBuffer(),(int)ms.Position,x.len,false))using(var data=new DeflateStream(src,CompressionMode.Decompress))data.CopyTo(dst);}
      else CopyBytes(ms,dst,x.len);
     }
     if(Hash(file)!=x.line.Substring(0,64))throw new IOException("文件校验失败 "+x.path);
    }
   }
  }
 }
 static int Active(string root,Item[] items){
  int m=0;foreach(var x in items)if(x.MainFile&&File.Exists(Safe(root,x.path)))m|=x.mask;return m;
 }
 static void Change(string root,int mask,bool remove,int[] ships=null,bool legacyOnly=false){
  bool skin=ships!=null;
  if(mask<1||mask>4095)throw new IOException("请勾选港口");
  Closed();var items=skin?Skins():Catalog();int active=skin?1:Active(root,items),remaining=active & ~mask;
  string log=Safe(root,skin?"LestaPorts-8873943-AL.txt":"LestaPorts-8873943-Ports12.txt");
  bool old=File.Exists(log);
  var owned=new HashSet<string>(old?File.ReadAllLines(log):new string[0]);
  if(!owned.IsSubsetOf(items.Select(x=>x.line)))throw new IOException("安装记录与此版本不符，未改动文件。");
  var todo=new List<Item>();
  if(!skin&&remove&&(active&mask)==0){Console.WriteLine("所选港口未安装。");return;}
  if(remove)foreach(var x in items.Where(x=>x.MainFile&&(x.mask&active&mask)!=0)){
   if(!owned.Contains(x.line)||Hash(Safe(root,x.path))!=x.line.Substring(0,64))throw new IOException("港口入口由其他工具安装或已被修改，未卸载 "+x.path);
  }
  foreach(var x in items){
   if(remove){
    if(legacyOnly&&!x.path.Contains("/gun/"))continue;
    if(skin&&!ships.Contains(x.mask))continue;
    if(!owned.Contains(x.line)||(x.mask&remaining)!=0||(remaining!=0&&(x.mask&mask)==0))continue;
    var p=Safe(root,x.path);
    if(!File.Exists(p)){owned.Remove(x.line);continue;}
    if(x.path=="PnFModsLoader.py"||Hash(p)!=x.line.Substring(0,64))continue;
   }else{
    if(skin&&x.path.Contains("/gun/"))continue;
    if(skin?!ships.Contains(x.mask):((x.mask&mask)==0&&mask!=4095))continue;
    var p=Safe(root,x.path);
    if(File.Exists(p)){
     if(x.path!="PnFModsLoader.py"&&Hash(p)!=x.line.Substring(0,64))throw new IOException("已有不同文件，未覆盖 "+p);
     continue;
    }
   }
   todo.Add(x);
  }
  if(todo.Count==0){Console.WriteLine(remove?"没有可卸载的所选文件。":"所选文件已存在。");return;}
  string stage=Safe(root,".port-stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
  string temp=Path.Combine(stage,"record");var done=new List<Item>();bool clean=true;
  try{
   if(!remove)Gather(todo,stage,skin);
   Closed();
   foreach(var x in todo.OrderBy(x=>x.MainFile?(remove?-1:1):0)){
    string p=Safe(root,x.path),q=Path.Combine(stage,x.off.ToString());
    if(remove){File.Move(p,q);owned.Remove(x.line);}
    else{Directory.CreateDirectory(Path.GetDirectoryName(p));File.Move(q,p);owned.Add(x.line);}
    done.Add(x);
   }
   File.WriteAllLines(temp,owned);
   if(old)File.Replace(temp,log,null);else File.Move(temp,log);
  }catch{
   clean=false;done.Reverse();foreach(var x in done){
    string p=Safe(root,x.path),q=Path.Combine(stage,x.off.ToString());
    if(remove)File.Move(q,p);else File.Move(p,q);
   }clean=true;throw;
  }finally{
   if(clean){foreach(var x in todo)File.Delete(Path.Combine(stage,x.off.ToString()));File.Delete(temp);Directory.Delete(stage);}
  }
  Console.WriteLine((remove?"已卸载":"已安装")+(skin?"所选涂装，处理 ":"所选港口，处理 ")+done.Count+" 个文件。");
 }
 static string[] shipsList="企业 大黄蜂 大黄蜂B 科罗拉多 马萨诸塞 衣阿华 奇尔沙治 巴尔的摩 克利夫兰 蒙彼利埃 不挠 胡德 伊丽莎白女王 纳尔逊 贝尔法斯特 海王星 柴郡 敦刻尔克 黎塞留 圣路易 俾斯麦 沙恩霍斯特 海因里希亲王 希佩尔 兴登堡 罗恩 施佩伯爵 埃吉尔 罗恩CLR 罗马 马可波罗 扎拉 戈里齐亚 瑞鹤 扶桑 吾妻 爱宕 爱宕B 吾妻B 岛风 朝潮 朝潮B 雪风 苏联 阿芙乐尔 恰巴耶夫 塔林 塔什干015 塔什干045 哈尔滨011 哈尔滨018".Split(' ');
 static CheckBox independent;
 static CheckBox[] skins=new CheckBox[51];
 static int[] SelectedShips(){return Enumerable.Range(0,51).Where(i=>skins[i].Checked).ToArray();}
 static Item[] Skins(){return FileLines("SkinIndex").Select(x=>new Item(x)).ToArray();}
 static string Export(int[] ships){
  var todo=Skins().Where(x=>ships.Contains(x.mask)&&!x.path.Contains("/gun/")).ToList();
  string stage=Path.Combine(cache,"AL-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
  string zip=stage+".zip";
  try{
   Gather(todo,stage,true);
   using(var f=new FileStream(zip,FileMode.CreateNew))using(var a=new ZipArchive(f,ZipArchiveMode.Create)){
    foreach(var x in todo)using(var src=File.OpenRead(Path.Combine(stage,x.off.ToString())))using(var dst=a.CreateEntry("res_mods/"+x.path,CompressionLevel.Fastest).Open())src.CopyTo(dst);
   }
   return zip;
  }finally{foreach(var x in todo)File.Delete(Path.Combine(stage,x.off.ToString()));Directory.Delete(stage);}
 }
 static CheckBox[] boxes=new CheckBox[14];
 static int Selection(){int mask=0;for(int i=0;i<boxes.Length;i++)if(boxes[i].Checked)mask|=1<<i;return mask;}
 sealed class Window:Form { public Window(){DoubleBuffered=true;ResizeRedraw=true;} }
 static Button Btn(string text,int x,int y,int w,Action call){
  var b=new Button{Text=text,Left=x,Top=y,Width=w,Height=36,FlatStyle=FlatStyle.Flat,BackColor=System.Drawing.Color.White,Cursor=Cursors.Hand};
  b.FlatAppearance.BorderColor=System.Drawing.Color.FromArgb(192,205,219);
  b.Click+=(sender,args)=>call();bar.Controls.Add(b);return b;
 }
 sealed class Report : TextWriter {
  public override Encoding Encoding {get{return Encoding.UTF8;}}
  public override void Write(string text){if(!String.IsNullOrWhiteSpace(text))status.BeginInvoke((Action)(()=>status.Text=text.Trim()));}
  public override void WriteLine(string text){Write(text);}
 }
 static Form win; static Label status; static Panel bar; static TabControl busyTabs;static bool busy;
 static void RunAction(int op){
  try{
   Closed();
   var ships=SelectedShips();
   if(op>=5&&ships.Length==0){status.Text="请先勾选舰船。";return;}
   int selection=op<=2?Selection():0;
   if(op<=2&&selection==0){status.Text="请先勾选港口。";return;}
   string dir;
   using(var dlg=new FolderBrowserDialog()){
    dlg.Description="选择包含 bin 的 Korabli 游戏根目录";dlg.ShowNewFolderButton=false;
    if(dlg.ShowDialog(win)!=DialogResult.OK)return;
    dir=dlg.SelectedPath;
   }
   string build=SelectBuild(dir),version=Path.GetFileName(build);
   string root=Path.Combine(build,"res_mods");
   string name=op<=2?Pack:op<=4?Table:AL;
   bool remove=op%2==0;

   if(name==Pack&&selection==0)return;
   if(cache.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException("请把助手移到游戏目录外。");
   string msg=(remove?"卸载":"安装")+(name==AL?"AL 涂装 · "+String.Join("、",ships.Select(i=>shipsList[i])):name==Pack?String.Join("、",titles.Where((x,i)=>(selection&(1<<i))!=0)):"设计师工台")+"\n"+root;
   string sdk=null,wg=null;
   string[] pending=name==AL?Pending(root):new string[0];
   string[] plan=name==AL&&independent.Checked?Targets(ships).Where(s=>!File.Exists(Safe(Work(root),s+".installed"))).ToArray():new string[0];
   if(pending.Length>0){
    if(!pending.All(id=>Targets(ships).Contains(id)))throw new IOException("请重新勾选待处理舰船："+String.Join("、",pending));
    msg=(remove?"取消全部待导出部件并保留船体":"已进港并退出后才能完成以下全部待安装部件")+"\n"+String.Join("、",pending)+"\n"+root;
   }else if(!remove&&plan.Length>0){
    if(version!="8873943")throw new IOException("独立部件只适用于 8873943。");
    using(var dlg=new OpenFileDialog{Title="选择莱服 26.12 Content SDK 原始 ZIP",Filter="SDK|*.zip"}){
     if(dlg.ShowDialog(win)!=DialogResult.OK)return;sdk=dlg.FileName;
    }
    using(var dlg=new FolderBrowserDialog{Description="选择 WG 13699633 游戏根目录（含 res_packages）",ShowNewFolderButton=false}){
     if(dlg.ShowDialog(win)!=DialogResult.OK)return;wg=dlg.SelectedPath;
    }
    msg+="\n将先安装船体，再准备独立部件。进港退出后再次点击安装 / 完成。";
   }
   if(!remove&&version!="8873943")msg+="\n资源仅针对 8873943，当前版本未验证，有闪退风险。";
   if(MessageBox.Show(win,msg+"\n确认继续？","确认操作",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   busy=true;busyTabs.Enabled=false;status.Text="正在校验文件，请稍候…";
   System.Threading.Tasks.Task.Run(()=>{
    string error=null;
    try{
     Closed();
     if(name==Pack){
      if((selection&4095)!=0)Change(root,selection&4095,remove);
      for(int slot=12;slot<titles.Length;slot++){
       if((selection&(1<<slot))==0)continue;
       string package=slot==12?Table:Dorm;
       string label=slot==12?"Table":"Dorm";
       string title=titles[slot];
       Closed();
       if(build!=SelectBuild(dir))throw new IOException("版本已改变，请重新选择。");
       string record=Safe(root,"LestaPorts-8873943-"+label+".txt");
       if(remove){
        if(File.Exists(record))Remove(root,package);else Console.WriteLine(title+"没有助手安装记录，已跳过。");
       }else if(!File.Exists(record)){
        string file=Download(package);Closed();
        if(build!=SelectBuild(dir))throw new IOException("版本已改变，请重新选择。");
        Directory.CreateDirectory(root);Install(root,package,file);
       }else Console.WriteLine(title+"已有安装记录，已跳过。");
      }
     }else if(name==AL){
      if(pending.Length>0){
       Finish(root,pending,remove);Console.WriteLine(remove?"已取消准备，船体仍保留。":"独立部件已安装，请重启游戏。");
      }else{
       if(!remove&&plan.Length>0){
        if(Hash(sdk)!=sdkHash||!Directory.Exists(Path.Combine(wg,"res_packages")))throw new IOException("请核对 SDK 压缩包和 WG 根目录。");
        foreach(var id in plan)if(Directory.Exists(Mod(root,id)))throw new IOException("已有独立模组，未覆盖 "+id);
       }
       if(remove)UninstallParts(root,Targets(ships));
       Change(root,1,remove,ships);
       if(!remove&&plan.Length>0){
        Prepare(root,plan,wg,sdk);
        Change(root,1,true,ships,true);
        Console.WriteLine("已准备。启动莱服进入港口，退出游戏，再勾选原舰船点「安装 / 完成」。");
       }
      }
     }else if(remove)Remove(root,name);
     else{
      string zip=Download(name);Closed();
      if(build!=SelectBuild(dir))throw new IOException("客户端版本发生变化，请重试。");
      Directory.CreateDirectory(root);Install(root,name,zip);
     }
    }catch(Exception ex){error=(name==Pack&&(selection&12288)!=0&&(selection&(selection-1))!=0?"多个港口分步处理，已完成的操作会保留。\n":"")+ex.Message;}
    win.BeginInvoke((Action)(()=>{
     busy=false;busyTabs.Enabled=true;
     if(error!=null){status.Text="操作停止。"+error;MessageBox.Show(win,error,"操作停止");}
    }));
   });
  }catch(Exception ex){status.Text=ex.Message;MessageBox.Show(win,ex.Message,"莱服港口助手");}
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern IntPtr GetLastActivePopup(IntPtr handle);
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern bool SetForegroundWindow(IntPtr handle);
 static void FocusAssistant(){
  if(win.WindowState==FormWindowState.Minimized)win.WindowState=FormWindowState.Normal;
  IntPtr popup=GetLastActivePopup(win.Handle);
  if(popup!=IntPtr.Zero && popup!=win.Handle){SetForegroundWindow(popup);return;}
  win.TopMost=true;
  try{win.BringToFront();win.Activate();SetForegroundWindow(win.Handle);}
  finally{win.TopMost=false;}
 }
 [STAThread] public static void Main(){
  Form splash=null;
  try{
   bool first;
   using(var wake=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\VictorWyf1.LestaPorts.Choices.2.3",out first)){
    if(!first){wake.Set();return;}
    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
    Application.EnableVisualStyles();
    splash=new Window{Text="莱服港口助手 v2.5.1",StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,ControlBox=false,TopMost=true,ClientSize=new System.Drawing.Size(370,105),BackColor=System.Drawing.Color.White};
    splash.Controls.Add(new Label{Text="正在加载港口与 AL 涂装清单…",Left=22,Top=22,Width=334,Height=38,Font=new System.Drawing.Font("Microsoft YaHei UI",12)});
    splash.Controls.Add(new ProgressBar{Left=22,Top=71,Width=326,Height=8,Style=ProgressBarStyle.Marquee});
    splash.Show();splash.Refresh();
    using(var timer=new Timer{Interval=150}){
     timer.Tick+=(sender,args)=>{if(wake.WaitOne(0))FocusAssistant();};
     StartAssistant(splash,timer);
    }
   }
  }catch(Exception e){
   if(splash!=null&&!splash.IsDisposed)splash.Dispose();
   MessageBox.Show("助手未能正常运行。请记录以下信息："+Environment.NewLine+e.GetBaseException().Message+Environment.NewLine+e.GetBaseException().GetType().Name,"莱服港口助手 v2.5.1 · 运行错误",MessageBoxButtons.OK,MessageBoxIcon.Error,MessageBoxDefaultButton.Button1,MessageBoxOptions.DefaultDesktopOnly);
  }finally{if(splash!=null&&!splash.IsDisposed)splash.Dispose();}
 }
 static void StartAssistant(Form splash,Timer timer){
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   foreach(string line in FileLines("Checksums"))hashes.Add(line.Substring(66),line.Substring(0,64));
   var navy=System.Drawing.Color.FromArgb(27,52,78);
   var blue=System.Drawing.Color.FromArgb(15,99,158);
   win=new Window{Text="莱服港口助手 v2.5.1 · 港口与 AL / BA 自选",StartPosition=FormStartPosition.CenterScreen,Font=new System.Drawing.Font("Microsoft YaHei UI",10),ClientSize=new System.Drawing.Size(644,614),MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog,BackColor=System.Drawing.Color.FromArgb(244,248,252),ForeColor=navy};
   var tabs=new TabControl{Left=8,Top=8,Width=628,Height=530};
   var tab=new TabPage("  港口  ·  14  "){BackColor=win.BackColor};
   var alTab=new TabPage("  AL 涂装  ·  51  "){BackColor=win.BackColor};
   tabs.TabPages.Add(tab);tabs.TabPages.Add(alTab);win.Controls.Add(tabs);
   bar=new Panel{Dock=DockStyle.Fill,BackColor=win.BackColor};tab.Controls.Add(bar);
   
   var portsPanel=bar;
   var count=new Label{Left=22,Top=19,Width=300,Height=32,Font=new System.Drawing.Font("Microsoft YaHei UI",14,System.Drawing.FontStyle.Bold),Text="港口选择    0 / 14"};
   bar.Controls.Add(count);
   Btn("全选",398,14,92,()=>{foreach(var b in boxes)b.Checked=true;});
   Btn("清空",498,14,92,()=>{foreach(var b in boxes)b.Checked=false;});
   var items=Catalog();
   for(int i=0;i<14;i++){
    int x=22+(i/7)*288,y=65+(i%7)*34;
    var c=new CheckBox{Text=titles[i],Left=x,Top=y,Width=177,Height=32,Cursor=Cursors.Hand,BackColor=win.BackColor};
    boxes[i]=c;bar.Controls.Add(c);
    c.CheckedChanged+=(sender,args)=>count.Text="港口选择    "+boxes.Count(v=>v!=null&&v.Checked)+" / 14";
    long mb=i==13?14:i==12?250:items.Where(v=>(v.mask&(1<<i))!=0).Sum(v=>(long)v.len)/1000000;
    bar.Controls.Add(new Label{Text=mb+" MB",Left=x+175,Top=y,Width=87,Height=32,TextAlign=System.Drawing.ContentAlignment.MiddleRight,ForeColor=System.Drawing.Color.SlateGray});
   }
   var install=Btn("安装所选港口",22,318,276,()=>RunAction(1));install.BackColor=blue;install.ForeColor=System.Drawing.Color.White;install.FlatAppearance.BorderSize=0;
   Btn("卸载所选港口",310,318,280,()=>RunAction(2));
   bar.Controls.Add(new Label{Text="未勾选的港口保持原状。共享资源只安装一次。\n单港大小为估算值。碧蓝航线宿舍使用静态版，禁用动画，不含音乐补丁。",Left=22,Top=386,Width=558,Height=76});
   bar=new Panel{Dock=DockStyle.Fill,BackColor=win.BackColor};alTab.Controls.Add(bar);
   var n=new Label{Left=18,Top=17,Width=155,Height=30,Text="已选 0 / 51 个船体"};
   bar.Controls.Add(n);
   independent=new CheckBox{Left=175,Top=10,Width=212,Height=30,Text="◆ 独立部件（需 WG）",Checked=true};bar.Controls.Add(independent);
   Btn("全选",395,7,94,()=>{foreach(var b in skins)b.Checked=true;});Btn("清空",499,7,94,()=>{foreach(var b in skins)b.Checked=false;});
   var scroll=new Panel{Left=15,Top=52,Width=590,Height=378,AutoScroll=true,BackColor=System.Drawing.Color.White};bar.Controls.Add(scroll);
   for(int i=0;i<51;i++){
    var box=new CheckBox{Left=9+i/17*183,Top=4+i%17*30,Width=180,Height=29,Text=shipsList[i]+(Targets(new[]{i}).Length>0?" ◆":""),BackColor=scroll.BackColor};
    skins[i]=box;scroll.Controls.Add(box);
    box.CheckedChanged+=(sender,args)=>n.Text="已选 "+SelectedShips().Length+" / 51 个船体";
   }
   var add=Btn("安装 / 完成",14,444,185,()=>RunAction(5));add.BackColor=blue;add.ForeColor=System.Drawing.Color.White;
   Btn("卸载 / 取消准备",209,444,185,()=>RunAction(6));
   var download=Btn("仅导出船体 ZIP",404,444,190,()=>{});
   AddBA(tabs);AddNative(tabs);bar=portsPanel;busyTabs=tabs;
   download.Click+=async (sender,args)=>{
    var chosen=SelectedShips();if(chosen.Length==0){status.Text="请先勾选舰船。";return;}
    busy=true;busyTabs.Enabled=false;status.Text="正在获取 AL 涂装…";
    try{
     string file=await System.Threading.Tasks.Task.Run(()=>Export(chosen));
     status.Text="校验成功，已保存到 "+file;
    }catch(Exception ex){status.Text="下载失败。"+ex.Message;MessageBox.Show(win,ex.Message,"下载失败");}
    finally{busy=false;busyTabs.Enabled=true;}
   };
   status=new Label{Left=17,Top=546,Width=610,Height=63,Text="请先退出游戏。勾选需要的港口或涂装，再选择安装或卸载。\n◆ 独立部件需 WG 和 SDK。进港退出后再点安装，处理全部待办。"};
   win.Controls.Add(status);Console.SetOut(new Report());
   win.FormClosing+=(s,e)=>{if(busy){e.Cancel=true;MessageBox.Show(win,"任务进行中，请等待当前操作结束。");}};
   win.Shown+=(s,e)=>{splash.Dispose();FocusAssistant();timer.Start();};
   Application.Run(win);

 }
}


