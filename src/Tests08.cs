using System;
using System.Reflection;
using System.Runtime.Serialization;
using System.IO;
class Tests{
 static Type t=typeof(BirdLens);
 static BindingFlags f=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static object Fresh(){
 var o=FormatterServices.GetUninitializedObject(t);
 t.GetField("times",f).SetValue(o,new float[4]);t.GetField("levels",f).SetValue(o,new int[4]);return o;
 }
 static void Main(){
 var k=t.GetMethod("TargetKey",f);
 var map=typeof(DeskBird2D.BirdState).Assembly.GetType("DeskBird2D.PlayerModel").GetMethod("BuildCloseUpPhotoMapKey",f|BindingFlags.Public);
 int n=0;
 foreach(string a in Enum.GetNames(typeof(DeskBird2D.BirdState))){
 var args=new object[]{"bird",a};
 string native=(string)map.Invoke(null,args);
 string lens=(string)k.Invoke(null,args);
 if(native!=lens.Replace("|","_"))throw new Exception(a);
 if(a.Contains("Eat")||a.Contains("TanTu")||a=="Feed")Console.WriteLine(a+" "+lens);
 n++;
 }
 Console.WriteLine(n+" states passed");
 string path=Path.GetFullPath("settings-test.txt");
 string[] names="run collectDrops strict showFrame limit fill timeIndex dimIndex".Split(' ');
 for(int i=0;i<16;i++){
 object a=Fresh(),b=Fresh();
 object[] values={(i&1)!=0,(i&2)!=0,(i&4)!=0,(i&8)!=0,i%5*5,new int[]{56,68,78}[i%3],i%4,(i+1)%4};
 for(int j=0;j<8;j++)t.GetField(names[j],f).SetValue(a,values[j]);
 t.GetMethod("WriteSettings",f).Invoke(a,new object[]{path});
 t.GetMethod("LoadSettings",f).Invoke(b,new object[]{path});
 for(int j=0;j<8;j++)if(!values[j].Equals(t.GetField(names[j],f).GetValue(b)))throw new Exception(names[j]);
 }
 foreach(string s in new[]{"1,1","1,1,1,1,10,68,4,1","1,1,1,1,12,68,1,1","1,1,1,1,10,68,1,-1"}){
 File.WriteAllText(path,s);object o=Fresh();t.GetMethod("LoadSettings",f).Invoke(o,new object[]{path});if((bool)t.GetField("run",f).GetValue(o))throw new Exception(s);}
 Console.WriteLine("16 settings round trips + 4 invalid configs passed");
 }
}
