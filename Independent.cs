using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Text;

partial class Ports {
 static string[][] Parts=FileLines("Parts").Select(s=>s.Split(' ')).ToArray();
 static string[] Targets(int[] ids){return Parts.Where(a=>ids.Contains(int.Parse(a[0]))).Select(a=>a[1]).Distinct().ToArray();}
 static byte[] ReadPart(string wg,string desc){
  var a=desc.Split(',');
  using(var f=File.OpenRead(Safe(wg,"res_packages/"+a[0])))
  using(var m=new MemoryStream()){
   f.Position=long.Parse(a[1]);CopyBytes(f,m,int.Parse(a[2]));m.Position=0;
   if(a[2]==a[3])return m.ToArray();
   using(var z=new DeflateStream(m,CompressionMode.Decompress))
   using(var raw=new MemoryStream()){CopyBytes(z,raw,int.Parse(a[3]));return raw.ToArray();}
  }
 }
 static byte[] Merge(string wg,string[] a){
  byte[] x=ReadPart(wg,a[4]);int n=x[32],count=Math.Max(1,(int)x[28])+n;
  if(a.Length!=5+n)throw new IOException("WG 分层数量异常");
  Array.Clear(x,32,44);
  foreach(int i in new[]{12,16})BitConverter.GetBytes(BitConverter.ToInt32(x,i)<<n).CopyTo(x,i);
  BitConverter.GetBytes(count).CopyTo(x,28);
  if(count>1){BitConverter.GetBytes(0x401008).CopyTo(x,108);BitConverter.GetBytes(0x21007).CopyTo(x,8);}
  using(var m=new MemoryStream()){
   m.Write(x,0,128);
   foreach(string spec in a.Skip(5)){byte[] y=ReadPart(wg,spec);m.Write(y,128,y.Length-128);}
   m.Write(x,128,x.Length-128);m.Position=0;
   if(Hash(m)!=a[3])throw new IOException("WG 文件版本或校验不符 "+a[1]+" "+a[2]);
   return m.ToArray();
  }
 }
 const string sdkHash="c3410264afc486d03b4861c9ab5d946d79f3bac1cab73944d572adb724754feb";
 static string Entry(string s){return "API_VERSION = 'API_v1.0'\nSHIP_NAME = '"+s+"'\ncontentSdk.registerShipMod(SHIP_NAME)\n";}
 static string ExportCode(string[] ships){return "API_VERSION = 'API_v1.0'\n"+String.Concat(ships.Select(s=>"contentSdk.extractSources('"+Prefix(s)+s+"', '"+s+"')\n"));}
 static void WriteNew(string p,byte[] data){
  Directory.CreateDirectory(Path.GetDirectoryName(p));
  using(var f=new FileStream(p,FileMode.CreateNew))f.Write(data,0,data.Length);
 }
 static string Work(string root){return Safe(Path.GetDirectoryName(root),"LestaPorts-AL23");}
 static string[] Pending(string root){
  string f=Safe(Work(root),"pending.txt");
  if(!File.Exists(f))return new string[0];
  var a=File.ReadAllLines(f);
  if(a.Length==0||a.Except(Parts.Select(x=>x[1])).Any())throw new IOException("独立部件记录异常");
  return a;
 }
 static string Mod(string root,string s){return Safe(root,"PnFMods/"+Prefix(s)+s);}
 static void Prepare(string root,string[] ships,string wg,string sdk){
  if(Hash(sdk)!=sdkHash)throw new IOException("需要莱服 26.12 原版 Content SDK ZIP，校验未通过。");
  string w=Work(root),loader=Safe(root,"PnFModsLoader.py");
  string tmp=Safe(root,"PnFMods/ALSourceExport"),data=Safe(root,"PnFMods/ModsSDK.zip");
  if(Directory.Exists(tmp)||Directory.Exists(data)||File.Exists(data))throw new IOException("存在其他 SDK 工作目录，请先备份并移出。");
  foreach(string s in ships)if(Directory.Exists(Mod(root,s)))throw new IOException("已有独立模组，未覆盖 "+s);
  string stage=Safe(w,Guid.NewGuid().ToString("N"));
  foreach(var a in Parts.Where(a=>ships.Contains(a[1])))WriteNew(Safe(stage,a[1]+"/"+a[2]),Merge(wg,a));
  using(var file=File.OpenRead(sdk))using(var zip=new ZipArchive(file,ZipArchiveMode.Read)){
   foreach(var e in zip.Entries.Where(e=>e.Name!=""&&ships.Contains(e.FullName.Split('/')[0]))){
    string path=Safe(stage,"sdk/"+e.FullName);Directory.CreateDirectory(Path.GetDirectoryName(path));
    using(var input=e.Open())using(var dst=new FileStream(path,FileMode.CreateNew))input.CopyTo(dst);
   }
  }
  Closed();
  if(!File.Exists(loader))WriteNew(loader,new byte[0]);
  Directory.CreateDirectory(Path.GetDirectoryName(data));
  Directory.Move(stage,Safe(w,"active"));
  Directory.Move(Safe(w,"active/sdk"),data);
  WriteNew(Safe(w,"pending.txt"),Encoding.ASCII.GetBytes(String.Join("\n",ships)));
  WriteNew(Safe(tmp,"Main.py"),Encoding.ASCII.GetBytes(ExportCode(ships)));
 }
 static void Finish(string root,string[] ships,bool cancel){
  string w=Work(root),stage=Safe(w,"active"),tmp=Safe(root,"PnFMods/ALSourceExport"),data=Safe(root,"PnFMods/ModsSDK.zip");
  if(Directory.Exists(tmp)&&File.ReadAllText(Safe(tmp,"Main.py"))!=ExportCode(ships))throw new IOException("导出入口已变动");
  var rows=Parts.Where(a=>ships.Contains(a[1])).ToArray();
  if(!cancel){
   foreach(var a in rows){
    string d=Safe(Mod(root,a[1]),a[1]);
    if(!File.Exists(Safe(d,"compile.info"))||!File.Exists(Safe(d,a[2])))throw new IOException("尚未完成导出，请进入莱服港口后退出，再点完成。"+a[1]);
    if(Hash(Safe(stage,a[1]+"/"+a[2]))!=a[3])throw new IOException("暂存文件校验失败");
   }
  }
  Closed();
  if(Directory.Exists(tmp))Directory.Move(tmp,Safe(stage,"export"));
  if(Directory.Exists(data))Directory.Move(data,Safe(stage,"sdk"));
  foreach(string s in ships){
   string dir=Mod(root,s),main=Safe(dir,"Main.py");
   if(File.Exists(main)&&File.ReadAllText(main)!=Entry(s))throw new IOException("入口冲突 "+s);
   if(cancel){if(Directory.Exists(dir))Directory.Move(dir,Safe(stage,"cancel-"+s));continue;}
   foreach(var a in rows.Where(a=>a[1]==s)){
    string p=Safe(dir,s+"/"+a[2]);File.Copy(Safe(stage,s+"/"+a[2]),p,true);
    if(Hash(p)!=a[3])throw new IOException("写入校验失败 "+p);
   }
   if(s=="ASB017_Montana_1945")TintBA(dir);
   if(!File.Exists(main))WriteNew(main,Encoding.ASCII.GetBytes(Entry(s)));
   File.WriteAllText(Safe(w,s+".installed"),s);
  }
  Directory.Move(stage,Safe(w,"backup-"+Guid.NewGuid().ToString("N")));
  File.Delete(Safe(w,"pending.txt"));
 }
 static void UninstallParts(string root,string[] ships){
  string w=Work(root);
  foreach(string s in ships){
   string mark=Safe(w,s+".installed");
   if(!File.Exists(mark))continue;
   string dir=Mod(root,s);
   if(Directory.Exists(dir)){
    if(File.ReadAllText(Safe(dir,"Main.py"))!=Entry(s))throw new IOException("已修改的模组，未移出 "+s);
    Directory.Move(dir,Safe(w,"removed-"+s+"-"+Guid.NewGuid().ToString("N")));
   }
   File.Delete(mark);
  }
 }
}
