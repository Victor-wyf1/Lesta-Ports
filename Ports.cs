using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

class Ports {
 const string Link="https://github.com/Victor-wyf1/Lesta-Ports/releases/download/8873943/";
 const string AL="AL-All-8873943.zip", Pack="WG-12-Ports-8873943.zip", Table="DesignerTable-8873943.zip";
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
  if(name==Table||name==AL)return Fetch(name);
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
  string label=name==AL?"AL":name==Pack?"Ports12":"Table";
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
  string label=name==AL?"AL":name==Pack?"Ports12":"Table";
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

 static readonly string[] titles="愚人节 干船坞 敦刻尔克 汉堡 百慕大 意大利 伦敦 马赛 纽约 里约热内卢 鹿特丹 Twitch".Split(' ');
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
 static void ReadSpan(long pos,long end,Stream dst){
  while(pos<end){
   string key=Pack+"."+((pos/Block)+1).ToString("000");
   long start=pos%Block,len=Math.Min(end-pos,Block-start);
   string full=Path.Combine(cache,Pack),part=Path.Combine(cache,key);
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
 static void Gather(List<Item> todo,string stage){
  int a=0;
  while(a<todo.Count){
   int b=a+1;long start=todo[a].off,end=start+todo[a].len;
   while(b<todo.Count&&todo[b].off-end<262144&&todo[b].off+todo[b].len-start<33554432){end=todo[b].off+todo[b].len;b++;}
   Console.WriteLine("获取并校验港口资源 "+b+" / "+todo.Count);
   using(var ms=new MemoryStream((int)(end-start))){
    ReadSpan(start,end,ms);
    for(;a<b;a++){
     var x=todo[a];ms.Position=x.off-start;string file=Path.Combine(stage,x.off.ToString());
     using(var dst=new FileStream(file,FileMode.CreateNew))CopyBytes(ms,dst,x.len);
     if(Hash(file)!=x.line.Substring(0,64))throw new IOException("文件校验失败 "+x.path);
    }
   }
  }
 }
 static int Active(string root,Item[] items){
  int m=0;foreach(var x in items)if(x.MainFile&&File.Exists(Safe(root,x.path)))m|=x.mask;return m;
 }
 static void Change(string root,int mask,bool remove){
  if(mask<1||mask>4095)throw new IOException("请勾选港口");
  Closed();var items=Catalog();int active=Active(root,items),remaining=active & ~mask;
  string log=Safe(root,"LestaPorts-8873943-Ports12.txt");
  bool old=File.Exists(log);
  var owned=new HashSet<string>(old?File.ReadAllLines(log):new string[0]);
  if(!owned.IsSubsetOf(items.Select(x=>x.line)))throw new IOException("安装记录与此版本不符，未改动文件。");
  var todo=new List<Item>();
  if(remove&&(active&mask)==0){Console.WriteLine("所选港口未安装。");return;}
  if(remove)foreach(var x in items.Where(x=>x.MainFile&&(x.mask&active&mask)!=0)){
   if(!owned.Contains(x.line)||Hash(Safe(root,x.path))!=x.line.Substring(0,64))throw new IOException("港口入口由其他工具安装或已被修改，未卸载 "+x.path);
  }
  foreach(var x in items){
   if(remove){
    if(!owned.Contains(x.line)||(x.mask&remaining)!=0||(remaining!=0&&(x.mask&mask)==0))continue;
    var p=Safe(root,x.path);
    if(!File.Exists(p)){owned.Remove(x.line);continue;}
    if(x.path=="PnFModsLoader.py"||Hash(p)!=x.line.Substring(0,64))continue;
   }else{
    if((x.mask&mask)==0&&mask!=4095)continue;
    var p=Safe(root,x.path);
    if(File.Exists(p)){
     if(x.path!="PnFModsLoader.py"&&Hash(p)!=x.line.Substring(0,64))throw new IOException("已有不同文件，未覆盖 "+p);
     continue;
    }
   }
   todo.Add(x);
  }
  if(todo.Count==0){Console.WriteLine(remove?"没有可卸载的所选文件。":"所选港口文件已存在。");return;}
  string stage=Safe(root,".port-stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
  string temp=Path.Combine(stage,"record");var done=new List<Item>();bool clean=true;
  try{
   if(!remove)Gather(todo,stage);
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
  Console.WriteLine((remove?"已卸载":"已安装")+"所选港口，处理 "+done.Count+" 个文件。");
 }
 static int Pick(string root,bool remove){
  var items=Catalog();int active=Active(root,items);
  using(var d=new Form{Text=remove?"卸载所选港口":"安装所选港口",ClientSize=new System.Drawing.Size(440,485),Font=win.Font,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
   var list=new CheckedListBox{Left=16,Top=46,Width=408,Height=320,CheckOnClick=true,IntegralHeight=false};
   for(int i=0;i<12;i++){int bit=1<<i;list.Items.Add(titles[i]+((active&bit)!=0?"  ·  已检测到入口":"")+"    "+(items.Where(x=>(x.mask&bit)!=0).Sum(x=>(long)x.len)/1000000)+" MB");}
   var all=new Button{Text="全选",Left=16,Top=422,Width=80,Height=40};
   var none=new Button{Text="清空",Left=104,Top=422,Width=80,Height=40};
   var ok=new Button{Text=remove?"卸载所选":"安装所选",Left=275,Top=422,Width=149,Height=40,DialogResult=DialogResult.OK};
   all.Click+=(s,e)=>{for(int i=0;i<12;i++)list.SetItemChecked(i,true);};
   none.Click+=(s,e)=>{for(int i=0;i<12;i++)list.SetItemChecked(i,false);};
   d.Controls.AddRange(new Control[]{new Label{Text="可多选，未勾选的港口保持原状",Top=12,Left=16,Width=400,Height=30},list,all,none,ok,new Label{Text="标注单港资源量，共享文件只安装一次。",Left=16,Top=377,Width=405,Height=35}});
   if(d.ShowDialog(win)!=DialogResult.OK)return 0;
   int m=0;foreach(int i in list.CheckedIndices)m|=1<<i;return m;
  }
 }

 sealed class Report : TextWriter {
  public override Encoding Encoding {get{return Encoding.UTF8;}}
  public override void Write(string text){if(!String.IsNullOrWhiteSpace(text))status.BeginInvoke((Action)(()=>status.Text=text.Trim()));}
  public override void WriteLine(string text){Write(text);}
 }
 static Form win; static Label status; static FlowLayoutPanel bar;static bool busy;
 static void RunAction(int op){
  try{
   Closed();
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
   int selection=name==Pack?Pick(root,remove):0;
   if(name==Pack&&selection==0)return;
   if(cache.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException("请把助手移到游戏目录外。");
   string msg=(remove?"卸载":"安装")+(name==AL?"AL 涂装":name==Pack?String.Join("、",titles.Where((x,i)=>(selection&(1<<i))!=0)):"设计师工台")+"\n"+root;
   if(!remove&&name==AL)msg+="\n预装全部可用涂装，包含尚未逐舰实测的贴图。信浓未启用。";
   if(!remove&&version!="8873943")msg+="\n资源仅针对 8873943，当前版本未验证，有闪退风险。";
   if(MessageBox.Show(win,msg+"\n确认继续？","确认操作",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   busy=true;bar.Enabled=false;status.Text="正在校验文件，请稍候…";
   System.Threading.Tasks.Task.Run(()=>{
    string error=null;
    try{
     Closed();
     if(name==Pack)Change(root,selection,remove);else if(remove)Remove(root,name);
     else{
      string zip=Download(name);Closed();
      if(build!=SelectBuild(dir))throw new IOException("客户端版本发生变化，请重试。");
      Directory.CreateDirectory(root);Install(root,name,zip);
     }
    }catch(Exception ex){error=ex.Message;}
    win.BeginInvoke((Action)(()=>{
     busy=false;bar.Enabled=true;
     if(error!=null){status.Text="操作停止。"+error;MessageBox.Show(win,error,"操作停止");}
    }));
   });
  }catch(Exception ex){status.Text=ex.Message;MessageBox.Show(win,ex.Message,"莱服港口助手");}
 }
 [STAThread] public static void Main(){
  try{
   Application.EnableVisualStyles();
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   foreach(string line in FileLines("Checksums"))hashes.Add(line.Substring(66),line.Substring(0,64));
   win=new Form{Text="莱服港口助手 · 港口与 AL 涂装",StartPosition=FormStartPosition.CenterScreen,Font=new System.Drawing.Font("Microsoft YaHei UI",10),ClientSize=new System.Drawing.Size(560,415),MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog};
   win.Controls.Add(new Label{Text="港口与碧蓝航线涂装",Left=22,Top=18,Width=515,Height=35,Font=new System.Drawing.Font("Microsoft YaHei UI",14,System.Drawing.FontStyle.Bold)});
   win.Controls.Add(new Label{Text="安装或卸载前请退出游戏。仅下载涂装无需退出。",Left=24,Top=60,Width=515,Height=30});
   bar=new FlowLayoutPanel{Left=20,Top=96,Width=530,Height=158};
   string[] labels={"自选安装港口…","自选卸载港口…","安装设计师工台 · 250 MB","卸载设计师工台","安装 AL 涂装 · 全量测试版","卸载 AL 涂装"};
   for(int i=0;i<labels.Length;i++){int op=i+1;var b=new Button{Text=labels[i],Width=250,Height=45};b.Click+=(s,e)=>RunAction(op);bar.Controls.Add(b);}
   win.Controls.Add(bar);
   var download=new Button{Text="仅下载 AL 涂装全量 ZIP（约 625 MB）",Left=23,Top=258,Width=506,Height=45};
   download.Click+=async (sender,args)=>{
    busy=true;bar.Enabled=false;status.Text="正在获取 AL 涂装…";
    try{
     string file=await System.Threading.Tasks.Task.Run(()=>Download(AL));
     status.Text="校验成功，已保存到 "+file;
    }catch(Exception ex){status.Text="下载失败。"+ex.Message;MessageBox.Show(win,ex.Message,"下载失败");}
    finally{busy=false;bar.Enabled=true;}
   };
   bar.EnabledChanged+=(sender,args)=>download.Enabled=bar.Enabled;
   win.Controls.Add(download);
   status=new Label{Left=24,Top=325,Width=510,Height=82,Text="资源基于 8873943。下载缓存保存在助手所在文件夹。\n港口支持多选，安装前请退出游戏。"};
   win.Controls.Add(status);Console.SetOut(new Report());
   win.FormClosing+=(s,e)=>{if(busy){e.Cancel=true;MessageBox.Show(win,"任务进行中，请等待当前操作结束。");}};
   win.Shown+=(s,e)=>{win.Activate();win.BringToFront();};
   Application.Run(win);
  }catch(Exception e){MessageBox.Show(e.ToString(),"助手启动失败");}
 }
}
