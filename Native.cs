using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Windows.Forms;
partial class Ports {
 static string[][] NativeRows=FileLines("Native").Select(x=>x.Split('|')).ToArray();
 internal static void NativeApply(string root,int id,bool restore){
  Closed();
  if(Path.GetFileName(Path.GetDirectoryName(root))!="8873943")throw new IOException("需要莱服 8873943");
  var row=NativeRows[id];string s=row[0],w=Safe(Work(root),"Native25/"+s),live=Safe(root,"PnFMods/Native25_"+s);
  Directory.CreateDirectory(w);
  string old=Safe(w,"previous"),stage=Safe(w,Guid.NewGuid().ToString("N"));
  bool active=Directory.Exists(live);
  if(active&&(!File.Exists(Safe(live,"Main.py"))||File.ReadAllText(Safe(live,"Main.py"))!=Entry(s)||!NativeRows.Concat(FileLines("Legacy25").Select(x=>x.Split('|'))).Any(a=>a[0]==s&&File.ReadAllText(Safe(live,s+"/compile.info"))=="<content_info>"+a[2]+"</content_info>")))throw new IOException("已有手动修改 "+s);
  string[] others=new[]{"AL_","LocalHSF_","Collab_"}.Select(p=>Safe(root,"PnFMods/"+p+s)).Where(Directory.Exists).ToArray();
  if(others.Length>1||others.Length>0&&(active||Directory.Exists(old)))throw new IOException("有多个冲突模组 "+s);
  if(restore&&!active)return;
  if(!restore){
   if(!File.Exists(Safe(root,"PnFModsLoader.py")))WriteNew(Safe(root,"PnFModsLoader.py"),new byte[0]);
   WriteNew(Safe(stage,"Main.py"),Encoding.ASCII.GetBytes(Entry(s)));
   WriteNew(Safe(stage,s+"/compile.info"),Encoding.ASCII.GetBytes("<content_info>"+row[2]+"</content_info>"));
  }
  string save=Safe(w,"saved-"+Guid.NewGuid().ToString("N"));
  if(active)Directory.Move(live,save);
  try{
   if(restore){
    if(Directory.Exists(old)){
     string prev=Directory.GetDirectories(old).Single();
     Directory.Move(prev,Safe(root,"PnFMods/"+Path.GetFileName(prev)));
     Directory.Delete(old);
    }
   }else{
    if(others.Length==1){Directory.CreateDirectory(old);Directory.Move(others[0],Safe(old,Path.GetFileName(others[0])));}
    Directory.Move(stage,live);
   }
  }catch{
   if(active&&!Directory.Exists(live))Directory.Move(save,live);
   if(others.Length==1&&!Directory.Exists(others[0]))Directory.Move(Safe(old,Path.GetFileName(others[0])),others[0]);
   throw;
  }
 }
 static void AddNative(TabControl tabs){
  var tab=new TabPage("ARP / 战锤");tabs.TabPages.Add(tab);
  bar=new Panel{Dock=DockStyle.Fill,AutoScroll=true};tab.Controls.Add(bar);
  bar.Controls.Add(new Label{Text="莱服 8873943 · 每艘船选一款，未选的船保持原样。\n切换会暂存原 AL / 高校舰队模组，恢复后再管理 AL。",Left=12,Top=8,AutoSize=true});
  var boxes=NativeRows.Select((r,i)=>new CheckBox{Text=r[1],Left=12+294*(i/10),Top=60+33*(i%10),AutoSize=true}).ToArray();
  bar.Controls.AddRange(boxes);
  for(int i=0;i<boxes.Length;i++){int j=i;boxes[i].CheckedChanged+=(o,e)=>{if(boxes[j].Checked)for(int k=0;k<boxes.Length;k++)if(k!=j&&NativeRows[k][0]==NativeRows[j][0])boxes[k].Checked=false;};}
  for(int i=0;i<2;i++){bool restore=i==1;
   Btn(restore?"恢复之前版本":"安装所选",12+i*186,404,175,()=>{
    int done=0;
    try{
     Closed();using(var d=new FolderBrowserDialog{Description="选择莱服游戏根目录"}){
      if(d.ShowDialog(win)!=DialogResult.OK)return;
      string root=Path.Combine(SelectBuild(d.SelectedPath),"res_mods");
      if(Pending(root).Length>0)throw new IOException("请先完成或取消待安装项目");
      for(int j=0;j<boxes.Length;j++)if(boxes[j].Checked){NativeApply(root,j,restore);done++;}
      MessageBox.Show(win,done==0?"请先勾选舰船":"已处理 "+done+" 艘，请重启客户端。");
     }
    }catch(Exception e){MessageBox.Show(win,"已处理 "+done+" 艘。"+e.Message);}
   });
  }
 }
}

