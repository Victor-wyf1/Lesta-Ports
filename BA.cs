using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
partial class Ports {
 static string Prefix(string s){return Parts.Any(a=>a[1]==s&&int.Parse(a[0])>=100)?"Collab_":"AL_";}
 static void TintBA(string dir){
  foreach(string spec in new string[]{
   "AGA003_20mm_Oerlikon_MK4_a.dds 46871ee5408c1f2b934bb92f71b33f4d38106b889422f4d38b45178108a3b8b6 c0d1e930df0d05005da5e50ed15e1ea7a466659a8d85d88bdc239dc1407cb058",
   "AGA056_40mm_Bofors_a.dds 4be12bd7a99311a7247ae73278e072f7b9f27a540413241c9fde3b413489d700 d469e93151cd3680bfe81427b612626d40a6c2165d4acfd9383bf37cdedd7d7f",
   "AGS145_5in54_a.dds a75a6413429a682a40c2dccefd245fe413c2329a1743c129641d53e6f32a63bf 244313b9f42d5d1bd4348f658fdd6aa0fd41782621f5522fac0739b7506a80f6",
  }){
   var row=spec.Split(' ');
   string p=Safe(dir,"ASB017_Montana_1945/gun/"+row[0]);
   string hash=Hash(p);
   if(hash==row[2])continue;
   if(hash!=row[1])throw new IOException("蒙大拿部件版本不符 "+p);
   File.WriteAllBytes(p,Hoshino.Apply(File.ReadAllBytes(p)));
   if(Hash(p)!=row[2])throw new IOException("炮塔校验失败 "+p);
  }
 }
 static void AddBA(TabControl tabs){
  var tab=new TabPage("BA 蔚蓝档案");
  tabs.TabPages.Add(tab);
  bar=new Panel{Dock=DockStyle.Fill,AutoScroll=true};
  tab.Controls.Add(bar);
  var names=new[]{"蒙大拿 · 星野","提尔皮茨","高梁","伊-56","布雷斯特","符拉迪沃斯托克","弗朗切斯科·卡拉乔洛"};
  var boxes=names.Select((n,i)=>new CheckBox{Text=n,Left=15,Top=12+30*i,AutoSize=true}).ToArray();
  bar.Controls.AddRange(boxes);
  bar.Controls.Add(new Label{Text="准备后进入莱服港口，退出游戏再点完成。\n需要本地 WG 资源和莱服 26.12 SDK。",Left=15,Top=230,AutoSize=true});
  string[] actions={"准备安装","完成安装","取消准备","卸载所选"};
  for(int j=0;j<4;j++){
   int mode=j;
   Btn(actions[j],15+(j%2)*156,296+44*(j/2),148,()=>RunBA(mode,Targets(Enumerable.Range(0,7).Where(i=>boxes[i].Checked).Select(i=>i+100).ToArray())));
  }
 }
 static async void RunBA(int mode,string[] ships){
  if(busy)return;
  busy=true;busyTabs.Enabled=false;
  try{
   Closed();
   string root,wg="",sdk="";
   using(var d=new FolderBrowserDialog{Description="选择莱服根目录（包含 bin）"}){
    if(d.ShowDialog(win)!=DialogResult.OK)return;
    string b=SelectBuild(d.SelectedPath);
    if(Path.GetFileName(b)!="8873943")throw new IOException("BA 仅适配 8873943");
    root=Path.Combine(b,"res_mods");
    var pending=Pending(root);
    if(mode==1||mode==2){
     if(pending.Length==0||pending.Any(s=>Prefix(s)!="Collab_"))throw new IOException("没有待安装的 BA 舰船。");
     ships=pending;
    }else if(pending.Length!=0||ships.Length==0)throw new IOException("请先处理待安装项目，再勾选 BA 舰船。");
    if(mode==0){
     d.Description="选择 WG 根目录（包含 res_packages）";
     if(d.ShowDialog(win)!=DialogResult.OK)return;
     wg=d.SelectedPath;
     using(var f=new OpenFileDialog{Title="莱服 26.12 Content SDK",Filter="SDK|*.zip"}){
      if(f.ShowDialog(win)!=DialogResult.OK)return;
      sdk=f.FileName;
     }
    }
   }
   if(MessageBox.Show(win,root+"\n"+String.Join("\n",ships),"确认 BA 操作",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
   status.Text="正在处理 BA…";
   await Task.Run(()=>{
    Closed();
    if(mode==0)Prepare(root,ships,wg,sdk);
    else if(mode==3)UninstallParts(root,ships);
    else Finish(root,ships,mode==2);
   });
   MessageBox.Show(win,new[]{"已准备。进入港口后退出游戏，再点完成安装。","安装完成，请重启。","已取消准备。","已处理所选助手安装记录，手动安装的文件保留。"}[mode]);
  }catch(Exception ex){MessageBox.Show(win,ex.GetBaseException().Message);}
  finally{busy=false;busyTabs.Enabled=true;status.Text="就绪";}
 }
}
