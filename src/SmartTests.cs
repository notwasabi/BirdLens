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
 var mode=t.GetMethod("BadgeMode",f);
 var width=t.GetMethod("BadgeWidth",f);
 for(int i=0;i<4;i++){
 int state=(int)mode.Invoke(null,new object[]{(i&1)!=0,(i&2)!=0});
 if(state!=i||(int)width.Invoke(null,new object[]{state})!=new[]{0,114,120,152}[i])throw new Exception("badge");
 }
 Console.WriteLine("4 badge combinations passed");
 var photos=t.GetMethod("AllSaved",f);
 for(int i=0;i<16;i++){
 var normal=new[]{"Idle","Eat"};var brood=new[]{"Egg","Chick"};
 Predicate<string> test=delegate(string s){return (i&(1<<Array.IndexOf(new[]{"Idle","Eat","Egg","Chick"},s)))!=0;};
 if((bool)photos.Invoke(null,new object[]{normal,brood,test})!=(i==15))throw new Exception("photos");
 if((bool)photos.Invoke(null,new object[]{normal,new string[0],test})!=((i&3)==3))throw new Exception("normal");
 if((bool)photos.Invoke(null,new object[]{null,brood,test}))throw new Exception("null actions");
 if((bool)photos.Invoke(null,new object[]{normal,null,test}))throw new Exception("null brood");
 }
 Console.WriteLine("64 collection status checks passed");
 int count=0;
 var reserve=t.GetMethod("Reserve",f);
 var need=t.GetMethod("Need",f);
 var eligible=t.GetMethod("Eligible",f);
 var photo=t.GetMethod("PhotoAllowed",f);
 foreach(string pair in new[]{"Bird_YouSun:6","Bird_HeiChiYuan:4","Bird_BaiFuHaiDiao:3","Bird_JiaoDiao:1","Bird_ShaoZuiYu:0","Bird_KuiHuaFengTouYingWu:0","Bird_E:0"}){
 var bits=pair.Split(new char[]{':'});int threshold=int.Parse(bits[1]);
 for(int i=0;i<=15;i++){
 int left=(int)need.Invoke(null,new object[]{bits[0]}),kept=0;
 for(int j=0;j<2*i;j++){
 object[] args={(j%2)==1,left};
 if((bool)reserve.Invoke(null,args)){kept++;if(j%2!=1)throw new Exception("wrong helper");}
 left=(int)args[1];
 }
 if(kept!=Math.Min(i,threshold))throw new Exception(pair);
 count++;
 }}
 foreach(DeskBird2D.BirdState state in Enum.GetValues(typeof(DeskBird2D.BirdState))){
 for(int i=0;i<8;i++){
 bool target=(i&1)!=0,visitor=(i&2)!=0,nesting=(i&4)!=0;
 bool ok=(bool)eligible.Invoke(null,new object[]{"t",target?"t":"other",visitor,nesting,state});
 if(ok!=(i==0&&!state.ToString().EndsWith("Away")))throw new Exception("departure "+state);
 count++;
 }}
 for(int i=0;i<4;i++){
 bool active=(i&1)!=0,target=(i&2)!=0;
 if((bool)photo.Invoke(null,new object[]{active,"t",target?"t":"other"})!=(!active||target))throw new Exception("camera filter");
 count++;
 }
 var hint=t.GetMethod("Hint",f);
 int extras=0,plain=0;
 foreach(string id in new[]{"Bird_KuiHuaFengTouYingWu","Bird_HongSun","Bird_YouSun","Bird_MianFu","Bird_ZhenDanYaQue","Bird_E","Bird_BaiFuHaiDiao","Bird_DaBanZhuoMuNiao","Bird_PuTongShi","Bird_HeiChiYuan","Bird_XianBaSeDong","Bird_ZhongHuaQiuShaYa","Bird_HongYan","Bird_ShuiZhi","Bird_SuoYuHe","Bird_BaiHe","Bird_FengTouMaiJi","Bird_DongFangBaiGuan","Bird_ZhuHuan","Bird_CaiHuan","Bird_FengWeiLvYaoJuan","Bird_JiaoDiao","Bird_ZiLanJinGangYingWu","Bird_ShaoZuiYu","Bird_JiYu"}){
 object[] args=new object[]{id,0,4,false,false,null};
 string result=(string)hint.Invoke(null,args);
 if(result=="未收录条件"||String.IsNullOrEmpty((string)args[5]))throw new Exception(id);
 if(result=="无额外条件")plain++;else extras++;
 if(id=="Bird_KuiHuaFengTouYingWu"||id=="Bird_E"){
 if(!args[5].ToString().Contains("再补 1"))throw new Exception("4/5");
 args[2]=5;hint.Invoke(null,args);if(!args[5].ToString().Contains("等成熟"))throw new Exception("5/5");
 }
 if(id=="Bird_ZhuHuan"){if(!result.Contains("广阔芦苇"))throw new Exception("day");args[3]=true;if(!hint.Invoke(null,args).ToString().Contains("树影深深"))throw new Exception("night");}
 }
 if(extras!=20||plain!=5)throw new Exception("coverage");
 var local=t.GetMethod("LocalRare",f);
 if(!(bool)local.Invoke(null,new object[]{true,"a","a"})||(bool)local.Invoke(null,new object[]{true,"b","a"})||(bool)local.Invoke(null,new object[]{false,"a","a"}))throw new Exception("map");
 Console.WriteLine("25 rare birds, 4/5 vs 5/5, map and day/night passed");
 var gen=typeof(Assets.Scripts.Module.Bird.BirdGenerateManager);
 foreach(string field in new[]{"lastNewBirdAppearTime","_scannedVisitorBirdCount","_scannedHasExpelSmallBird","isInGuide","isInShake","isRestoringFromBuildingMode","isWaitingForNonRaptorLeave","forbidNormalBirdGenerate","birdAreaBuildingScrollViewController"})
 if(gen.GetField(field,f|BindingFlags.Public)==null)throw new Exception(field);
 foreach(string method in new[]{"CanNonRaptorBirdGenerate","IsSpecialConditionSatisfied","CanRaptorAppear"})
 if(gen.GetMethod(method,f)==null)throw new Exception(method);
 if(typeof(DeskBird2D.BirdAbstractViewController).GetField("breedingCtrl",f)==null||typeof(DeskBird2D.AbstractViewController).GetProperty("specialConditionModel",f)==null)throw new Exception("reflection");
 foreach(string method in new[]{"GetFoodCategoryCanEatCount","GetFoodTypeCanEatCount","GetBuildingTagCount"})
 if(gen.Assembly.GetType("DeskBird2D.SpecialConditionModel").GetMethod(method,f|BindingFlags.Public)==null)throw new Exception(method);
 Console.WriteLine(count+" smart rules and reflection checks passed"); var k=t.GetMethod("TargetKey",f);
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
 string[] names="run collectDrops strict showFrame limit fill timeIndex dimIndex".Split(new char[]{' '});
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
