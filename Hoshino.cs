using System;
using System.IO;
public static class Hoshino {
 // Tint BC1 endpoints while keeping the selector bits, alpha mode and mip levels.
 static int Shade(int x){
  double l=((x>>11)*.28+((x>>5)&63)*.56*31/63+(x&31)*.16)/31;
  double y=Math.Min(1,l*.55+Math.Max(0,l-.62)*.9);
  return ((int)Math.Round(31*y*1.14)<<11)|((int)Math.Round(63*y*.92)<<5)|(int)Math.Round(31*y*.98);
 }
 public static byte[] Apply(byte[] b){
  if(b.Length<136||BitConverter.ToUInt32(b,84)!=0x31545844||(b.Length-128)%8!=0)throw new IOException("Expected BC1");
  for(int i=128;i<b.Length;i+=8){
   int a=BitConverter.ToUInt16(b,i),c=BitConverter.ToUInt16(b,i+2);
   int u=Shade(a),v=Shade(c);
   if((a>c)!=(u>v)){
    if(u==v){u++;}
    else{int z=u;u=v;v=z;for(int j=i+4;j<i+8;j++){
      int t=b[j];b[j]=(byte)(t^(a>c?85:(~(t>>1)&85)));
    }}
   }
   b[i]=(byte)u;b[i+1]=(byte)(u>>8);b[i+2]=(byte)v;b[i+3]=(byte)(v>>8);
  }
  return b;
 }
}
