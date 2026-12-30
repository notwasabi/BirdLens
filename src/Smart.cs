using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DeskBird2D;
using Gen=Assets.Scripts.Module.Bird.BirdGenerateManager;
using LiveBird=DeskBird2D.BirdAbstractViewController;

public partial class BirdLens {
 RectTransform smart, chooser, monitor;
 TextMeshProUGUI smartTab, targetLabel, statusLine, listPage;
 TextMeshProUGUI[] stats=new TextMeshProUGUI[12], choices=new TextMeshProUGUI[8];
 SliderOnOffComponent driveSwitch;
 List<BirdConfig> pool=new List<BirdConfig>();
 string activeArea, wanted, lastMove="尚未赶鸟";
 bool drive;
 float sampleAt, moveAt;
 int listIndex;
 static bool LocalRare(bool rare,string home,string map){return rare&&!String.IsNullOrEmpty(map)&&home==map;}
 void SetupSmart(Button tab){
 var btn=CopyButton(tab,book,delegate{Page(false);options.gameObject.SetActive(false);
 tab1.transform.parent.GetComponent<Image>().enabled=false;
 smart.gameObject.SetActive(true);smartTab.transform.parent.GetComponent<Image>().enabled=true;ChooseMode(false);});
 Move((RectTransform)btn.transform,-169,18,96,20);
 smartTab=Type(btn.transform,"智能赶鸟",0,0,112,35,19,true);
 var hit=Place(btn.transform,"Tab hit",0,0,116,42).gameObject.AddComponent<Image>();
 hit.color=Color.clear;hit.raycastTarget=true;btn.interactable=true;
 smart=Place(book,"Smart",0,0,0,0);chooser=Place(smart,"Targets",0,0,0,0);monitor=Place(smart,"Monitor",0,0,0,0);
 Type(chooser,"本地图稀有鸟",12,168,200,30,19,false);
 SmallButton(chooser,"返回",153,168,76,delegate{ChooseMode(false);});
 for(int i=0;i<8;i++){int j=i;choices[i]=SmallButton(chooser,"",54,122-i*39,278,delegate{SelectBird(listIndex*8+j);});}
 SmallButton(chooser,"上一页",-45,-197,82,delegate{listIndex--;ListBirds();});
 listPage=Type(chooser,"",55,-197,100,26,15,true);
 SmallButton(chooser,"下一页",153,-197,82,delegate{listIndex++;ListBirds();});
 targetLabel=SmallButton(monitor,"选择目标",54,164,278,delegate{if(pool.Count>0)ChooseMode(true);});
 Type(monitor,"自动赶鸟",8,121,190,32,18,false);
 driveSwitch=Switch(monitor,158,121,delegate(bool v){drive=v&&wanted!=null;sampleAt=0;moveAt=0;});
 for(int i=0;i<stats.Length;i++)stats[i]=Type(monitor,"",55,84-i*22,292,22,15,false);
 Pixel(monitor,53,100,280,1,new Color32(191,153,119,160));
 statusLine=Type(monitor,"",55,-195,292,25,15,false);statusLine.color=ink;

 }
 void HideSmart(){smart.gameObject.SetActive(false);smartTab.transform.parent.GetComponent<Image>().enabled=false;}
 void ChooseMode(bool selecting){
 chooser.gameObject.SetActive(selecting);monitor.gameObject.SetActive(!selecting);sampleAt=0;
 if(selecting)ListBirds();
 }
 void ListBirds(){
 int count=Math.Max(1,(pool.Count+7)/8);listIndex=Mathf.Clamp(listIndex,0,count-1);
 listPage.text=(listIndex+1)+" / "+count;
 for(int i=0;i<8;i++){
 int k=8*listIndex+i;var label=choices[i];label.transform.parent.gameObject.SetActive(k<pool.Count);
 if(k<pool.Count){var b=pool[k];label.text=BirdName(b.Id)+"   "+(c.playerModel.IsCollectBird(b.Id)?"已发现":"未发现")+"   "+(Complete(b.Id)?"全收集":"未收齐");}
 }
 }
 string BirdName(string id){string k=c.birdModel.GetBirdNameKey(id);return !String.IsNullOrEmpty(k)&&c.localizationModel.HasLocalization(k)?c.localizationModel.GetLocalization(k):id;}
 void SelectBird(int i){
 if(i<0||i>=pool.Count)return;
 wanted=pool[i].Id;moveAt=0;lastMove="尚未赶鸟";ChooseMode(false);
 try{var path=SettingsFile()+".target";System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));System.IO.File.WriteAllText(path,wanted);}
 catch(Exception e){Debug.LogWarning("[BirdLens] "+e.Message);}
 }
 void StopSmart(){drive=false;}
 void SmartTick(BirdAreaManager area){
 try{
 if(!smart)return;

 bool own=area.BL_birdArea&&area.BL_birdArea.gameObject.activeInHierarchy&&!area.IsBirdAreaRunBack()&&!area.IsVisitingAny;
 bool visible=open&&smart.gameObject.activeInHierarchy;

 if(!own){drive=false;if(visible){Sync(driveSwitch,false);if(chooser.gameObject.activeSelf)ChooseMode(false);Blank("请进入自己的鸟区");}return;}
 string map=area.BL_birdArea.Id;if(String.IsNullOrEmpty(map)){drive=false;return;}
 if(map!=activeArea){
 // Disable before rebuilding the roster. A previous target can never arm a new map.
 drive=false;wanted=null;listIndex=0;pool.Clear();
 foreach(var b in c.birdModel.GetAllBirdConfigList())if(LocalRare(b.IsRareBird(),b.UnlockBirdAreaId,map)&&b.AppearBirdAreaConfigMap!=null&&b.AppearBirdAreaConfigMap.ContainsKey(map))pool.Add(b);
 try{string path=SettingsFile()+".target";if(System.IO.File.Exists(path)){string id=System.IO.File.ReadAllText(path);if(pool.Exists(b=>b.Id==id))wanted=id;}}catch(System.IO.IOException){}
 activeArea=map;ChooseMode(false);lastMove="尚未赶鸟";
 }
 if(drive&&wanted!=null&&Time.unscaledTime>=moveAt){
 moveAt=Time.unscaledTime+.1f;
 Sweep(Gen.Instance);
 }
 if(!visible)return;
 if(Time.unscaledTime<sampleAt)return;
 sampleAt=Time.unscaledTime+.5f;
 Sync(driveSwitch,drive);
 if(pool.Count==0){Blank("本地图没有专属稀有鸟");targetLabel.text="暂无可选目标";return;}
 if(wanted==null){Blank("请点击上方选择目标鸟");return;}
 Evaluate(area,Gen.Instance,c.birdModel.GetBirdConfig(wanted));
 }catch(Exception e){StopSmart();sampleAt=Time.unscaledTime+3;Debug.LogException(e);if(statusLine)statusLine.text="检测异常，赶鸟已停止";}
 }
 void Blank(string message){
 targetLabel.text="选择目标鸟";foreach(var s in stats){s.text="";s.color=ink;}
 stats[0].text=message;stats[2].text="只拍目标，其他鸟未拍齐也会赶走";stats[3].text="只保留必要陪鸟、访客和育雏鸟";
 statusLine.text="自动赶鸟未运行";
 }
 void Display(string msg){
 statusLine.text=msg;
 }
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static object ReadField(object o,string name){return o.GetType().GetField(name,Flags).GetValue(o);}
 static bool Flag(Gen g,string field){return (bool)ReadField(g,field);}
 static string Clock(double t){int n=(int)Math.Ceiling(Math.Max(0,t));return n<=0?"就绪":(n/60).ToString("00")+":"+(n%60).ToString("00");}
 static string P(float n){return (n*100).ToString("0.###")+"%";}
 static string Home(string id){
 switch(id){
 case "BirdArea_Balcony":return "阳台";case "BirdArea_Pond":return "池塘";case "BirdArea_Wharf":return "码头";case "BirdArea_Temperateforest":return "森林";
 case "BirdArea_Lake":return "湖泊";case "BirdArea_Marsh":return "沼泽";case "BirdArea_Rainforest":return "热带雨林";case "BirdArea_Desert":return "戈壁";
 case "BirdArea_Tundra":return "冻土苔原";case "BirdArea_Tidalflat":return "滩涂";case "BirdArea_Cliff":return "海岸悬崖";default:return id;}
 }
 static int Need(string id){
 switch(id){case "Bird_YouSun":return 6;case "Bird_HeiChiYuan":return 4;case "Bird_BaiFuHaiDiao":return 3;case "Bird_JiaoDiao":return 1;default:return 0;}
 }
 static bool Supports(string id,BirdConfig b){
 if(id=="Bird_JiaoDiao")return b.IsLargeBird()||b.IsMiddleBird()||b.TagSet.Contains("YingWu");
 return Need(id)>0&&b.IsSmallBird();
 }
 static int CountFor(Gen g,string method,string tag){
 object model=typeof(AbstractViewController).GetProperty("specialConditionModel",Flags).GetValue(g,null);
 return (int)model.GetType().GetMethod(method,Flags).Invoke(model,new object[]{tag});
 }
 static string Hint(string id,int count,int total,bool night,bool ok,out string advice){
 advice=ok?"特殊条件已满足":"请检查场景条件";
 int n=Need(id);
 if(n>0){
 bool eagle=id=="Bird_JiaoDiao";
 if(!ok)advice=eagle?"保留一只鹦鹉、中型或大型鸟":"再留 "+Math.Max(0,n-count)+" 只小型鸟";
 return (eagle?"鹦鹉或中大型鸟 ":"小型鸟 ")+count+" / "+n;
 }
 string label="";
 switch(id){
 case "Bird_KuiHuaFengTouYingWu":case "Bird_E":
 label=id=="Bird_E"?"鱼类":"植物";
 if(!ok)advice=total<5?"场上共 "+total+" 份，再补 "+(5-total)+" 份"+label:"场上共 "+total+" 份，等成熟或补充可吃食物";
 return label+"可吃 "+count+" / 5";
 case "Bird_HongSun":
 if(!ok)advice="需减少 "+Math.Max(0,count-2)+" 只鸦科鸟";
 return "鸦科 "+count+" 只，最多 2 只";
 case "Bird_MianFu":label="水生植物";n=3;break;
 case "Bird_ZhenDanYaQue":label="芦苇";n=5;break;
 case "Bird_ShuiZhi":label="浮水植物";n=3;break;
 case "Bird_DaBanZhuoMuNiao":label="树木";n=1;break;
 case "Bird_PuTongShi":label="树木";n=2;break;
 case "Bird_XianBaSeDong":if(!ok)advice="请切换到「绿茵旷野」";return "背景：绿茵旷野";
 case "Bird_ZhuHuan":
 label=night?"树影深深":"广阔芦苇";
 if(!ok)advice="请切换到「"+label+"」";
 return (night?"夜间":"白天")+"背景："+label;
 case "Bird_FengWeiLvYaoJuan":
 if(!ok)advice=count<300?"繁荣还差 "+(300-count)+"，并需高处停落点":"检查高处地面停落点是否可用";
 return "高处停落点及繁荣 "+count+"/300";
 case "Bird_ZhongHuaQiuShaYa":n=800;break;
 case "Bird_SuoYuHe":n=500;break;
 case "Bird_BaiHe":n=100;break;
 case "Bird_DongFangBaiGuan":n=300;break;
 case "Bird_ZiLanJinGangYingWu":n=600;break;
 case "Bird_HongYan":case "Bird_FengTouMaiJi":case "Bird_CaiHuan":case "Bird_ShaoZuiYu":case "Bird_JiYu":
 advice="检查地图等级、鸟口和冷却";return "无额外条件";
 default:advice="请核对游戏版本";return "未收录条件";
 }
 if(!ok)advice=label==""?"繁荣度还差 "+Math.Max(0,n-count)+" 点":"再摆 "+Math.Max(0,n-count)+" 件"+label+"建筑";
 return (label==""?"繁荣度":label)+" "+count+" / "+n;
 }
 string CheckHint(Gen g,BirdAreaManager area,int support,bool night,bool ok,out string advice){
 int count=Need(wanted)>0?support:c.playerModel.GetBirdAreaProsperityInt(activeArea),total=0;
 switch(wanted){
 case "Bird_HongSun":count=g.GetCurrentBirdAreaBirdTagCount("Yake");break;
 case "Bird_KuiHuaFengTouYingWu":count=CountFor(g,"GetFoodCategoryCanEatCount","Plant");total=area.GetFoodCategoryCount(FoodCategory.Plant);break;
 case "Bird_E":count=CountFor(g,"GetFoodTypeCanEatCount","Fish");total=area.GetFoodTypeCount(FoodType.Fish);break;
 case "Bird_MianFu":count=CountFor(g,"GetBuildingTagCount","AquaticPlants");break;
 case "Bird_ZhenDanYaQue":count=CountFor(g,"GetBuildingTagCount","Reed");break;
 case "Bird_ShuiZhi":count=CountFor(g,"GetBuildingTagCount","FloatPlants");break;
 case "Bird_DaBanZhuoMuNiao":case "Bird_PuTongShi":count=CountFor(g,"GetBuildingTagCount","Tree");break;
 }
 return Hint(wanted,count,total,night,ok,out advice);
 }
 bool Complete(string id){
 var all=c.birdModel.GetAllUnlockableBehaviorIdList(id);
 var brood=c.playerModel.GetBroodCloseUpActionIdList(id);
 return AllSaved(all,brood,delegate(string action){return c.playerModel.HasBirdCloseUpPhoto(id,action);});
 }
 static bool AllSaved(ICollection<string> all,ICollection<string> brood,Predicate<string> savedPhoto){
 if(all==null||all.Count==0||brood==null)return false;
 foreach(var a in all)if(String.IsNullOrEmpty(a)||!savedPhoto(a))return false;
 foreach(var a in brood)if(String.IsNullOrEmpty(a)||!savedPhoto(a))return false;
 return true;
 }
 static bool Leaving(BirdState s){return s==BirdState.FlyAway||s==BirdState.WalkAway||s==BirdState.WaterSwimAway||s==BirdState.WaterDiveAway;}
 static readonly FieldInfo breedingField=typeof(LiveBird).GetField("breedingCtrl",Flags);
 static bool Nesting(LiveBird b){
 var ctrl=(BirdBreedingActionController)breedingField.GetValue(b);
 return ctrl!=null&&(ctrl.IsActive||ctrl.Nest!=null);
 }
 static bool PhotoAllowed(bool active,string target,string id){
 return !active||String.IsNullOrEmpty(target)||target==id;
 }
 // Choose the lowest-quota helpers first. An existing raptor blocks a new one.
 struct Candidate {
 public LiveBird bird;
 public int cost;
 public bool helper;
 }
 readonly List<Candidate> batch=new List<Candidate>();
 static bool Reserve(bool helper,ref int remaining){
 if(!helper||remaining<=0)return false;
 remaining--;return true;
 }
 static bool Eligible(string target,string id,bool visitor,bool nesting,BirdState state){
 return !String.IsNullOrEmpty(id)&&target!=id&&!visitor&&!nesting&&!Leaving(state);
 }
 static bool Busy(Gen g){
 var buildPanel=(BirdAreaBuildingScrollViewController)ReadField(g,"birdAreaBuildingScrollViewController");
 return !buildPanel||buildPanel.IsActive()||!g.GetIsGenerateBirdSystem()||Flag(g,"isInGuide")||Flag(g,"isInShake")||Flag(g,"isRestoringFromBuildingMode")||
 (BirdAreaBuildingOperationViewController.Instance&&BirdAreaBuildingOperationViewController.Instance.IsActive())||Time.timeScale<=0;
 }
 int Plan(Transform root,out int support,out bool here,out int nesting){
 batch.Clear();support=0;here=false;nesting=0;
 int remaining=Need(wanted);
 foreach(Transform child in root){
 var bird=child.GetComponent<LiveBird>();
 if(!bird||!bird.isActiveAndEnabled||bird.isOnlineVisitorBird||Leaving(bird.State))continue;
 if(bird.id==wanted){here=true;continue;}
 var cfg=c.birdModel.GetBirdConfig(bird.id);if(cfg==null)continue;
 bool helper=Supports(wanted,cfg)&&!cfg.IsRaptorBird();
 if(helper)support++;
 if(Nesting(bird)){nesting++;Reserve(helper,ref remaining);continue;}
 var item=new Candidate{bird=bird,cost=cfg.Quota,helper=helper};
 // Stable order avoids replacing a helper with another of equal cost.
 int i=batch.Count;
 while(i>0&&batch[i-1].cost>item.cost)i--;
 batch.Insert(i,item);
 }
 int kept=0;
 for(int i=0;i<batch.Count;i++){
 if(Reserve(batch[i].helper,ref remaining)){kept++;continue;}
 batch[i-kept]=batch[i];
 }
 if(kept>0)batch.RemoveRange(batch.Count-kept,kept);
 return batch.Count;
 }
 void Sweep(Gen g){
 if(c.BL_isTakingPhoto||c.BL_isPhotoModeActive||key!=null||c.BL_followingTarget!=null||(!open&&(Input.GetMouseButton(0)||Input.GetMouseButton(1))))return;
 if(!g||Busy(g)||g.IsTidalflatStayExpired()||Flag(g,"isWaitingForNonRaptorLeave")||c.playerModel.GetCurrentGuideState()!=NewComerGuideState.Done||!g.CheckBirdNecessaryConditions(wanted))return;
 var root=g.GetBirdContainer();if(!root)return;
 int support,nesting;bool here;
 Plan(root,out support,out here,out nesting);
 int moved=0;
 // Snapshot first: a native departure may change the live child collection.
 foreach(var item in batch){
 var bird=item.bird;
 if(!bird||!bird.isActiveAndEnabled||bird.transform.parent!=root||!Eligible(wanted,bird.id,bird.isOnlineVisitorBird,Nesting(bird),bird.State))continue;
 bird.GmForceFlyAway();moved++;
 }
 if(moved>0)lastMove="上次驱赶  "+moved+" 只";
 }
 void Evaluate(BirdAreaManager area,Gen g,BirdConfig b){
 var pm=c.playerModel;string map=activeArea;var loc=b.AppearBirdAreaConfigMap[map];
 int used=g.GetCurrentBirdAreaUsedQuota(),cap=pm.GetPlayerBirdQuotaLimit(map);
 bool night=area.IsNightMode(),fresh=!pm.IsCollectBird(wanted),raptor=b.IsRaptorBird();
 bool visitor=!String.IsNullOrEmpty(b.UnlockBirdAreaId)&&map!=b.UnlockBirdAreaId;
 bool first=visitor&&pm.GetBirdFirstDiscoveryAreaId(wanted)!=b.UnlockBirdAreaId;
 bool necessary=g.CheckBirdNecessaryConditions(wanted);
 bool validTime=night?b.IsNightBird():b.IsDayBird();
 bool special=(bool)typeof(Gen).GetMethod("IsSpecialConditionSatisfied",Flags).Invoke(g,new object[]{b,wanted,null});
 bool full=used>=cap&&(b.IsRareBird()||(b.IsCommonBird()&&!fresh));
 bool threat=g.IsRaptorThreatActive();
 bool danger=raptor?threat:!(bool)typeof(Gen).GetMethod("CanNonRaptorBirdGenerate",Flags).Invoke(g,new object[]{b});
 bool occupied=visitor&&(int)ReadField(g,"_scannedVisitorBirdCount")>=1;
 bool expel=b.IsSmallBird()&&!b.IsExpelSmall()&&Flag(g,"_scannedHasExpelSmallBird");
 float? then=(float?)ReadField(g,"lastNewBirdAppearTime");
 double newWait=fresh&&then.HasValue?Math.Max(0,300-(Time.time-then.Value)):0;
 long stamp=pm.GetLastRaptorAppearTime();
 double rWait=raptor&&stamp>0?Math.Max(0,300-(DateTime.Now-new DateTime(stamp)).TotalSeconds*Time.timeScale):0;
 bool cooling=raptor&&!(bool)typeof(Gen).GetMethod("CanRaptorAppear",Flags).Invoke(g,null);
 var root=g.GetBirdContainer();if(!root){Display("等待鸟区加载");return;}
 int support,nesting;bool here;
 int candidates=Plan(root,out support,out here,out nesting);
 bool expired=g.IsTidalflatStayExpired();
 bool busy=Busy(g)||pm.GetCurrentGuideState()!=NewComerGuideState.Done;
 bool wait=Flag(g,"isWaitingForNonRaptorLeave");
 bool forbid=b.IsCommonBird()&&Flag(g,"forbidNormalBirdGenerate");
 string hard=expired?"滩涂停留已过期":first?"需先在"+Home(b.UnlockBirdAreaId)+"发现":!validTime?"时段不符":!necessary?"地图等级不足":newWait>0?"新鸟冷却中":cooling?"猛禽冷却中":wait?"猛禽正在入场":forbid?"暂停普通鸟刷新":null;
 bool ready=hard==null&&!busy&&special&&!danger&&!occupied&&!expel&&!full;
 float chance=g.GetBirdProbability(wanted);
 targetLabel.text=BirdName(b.Id)+"    ·    更换目标";
 stats[0].color=necessary?ink:(Color)new Color32(167,52,26,255);
 stats[0].text=Home(map)+"  "+pm.GetBirdAreaLevel(map)+" 级 / 需 "+loc.MinAppearLevelId.Substring(loc.MinAppearLevelId.LastIndexOf('_')+1)+" 级    "+(night?"夜间":"白天")+(validTime?"":"不符");
 string advice;
 stats[1].text=(special?"达标  ":"警告  ")+CheckHint(g,area,support,night,special,out advice);
 stats[11].text=advice;stats[1].color=stats[11].color=special?ink:(Color)new Color32(167,52,26,255);
 stats[2].text="鸟口  "+used+" / "+cap+(full?"    已满":"")+(used<8?"    概率 ×2":"    低于 8 翻倍");
 stats[3].text="繁荣加成 +"+P(pm.GetBirdAreaPropersityBonusPercent(map))+"   基础 "+P(loc.BirdAreaProbability);
 stats[4].text=(fresh?"未发现":"已发现")+"    目标特写："+(Complete(wanted)?"已全收集":"未全收集");
 stats[5].text="新鸟 "+(fresh?Clock(newWait):"不限")+"    猛禽 "+(raptor?Clock(rWait):"不限");
 stats[6].text=ready?"每轮概率  "+P(chance):"当前 0%    预计每轮 "+P(chance);
 stats[7].text=drive?"仅拍目标，其他鸟未拍齐也赶走":"开启后只拍目标，未拍齐也赶走";
 stats[8].text=lastMove;
 stats[9].text=here?"目标已到场，继续清场":hard??(danger?"猛禽阻挡":occupied?"造访名额已满":expel?"小型鸟被驱逐":full?"鸟口已满":!special?"特殊条件未达标":busy?"刷新暂停":"等待随机刷新");
 stats[10].text="可赶 "+candidates+" 只    留条件鸟 "+Math.Min(support,Need(wanted))+" 只";
 if(!drive)Display("自动赶鸟已关闭 · 仅监测");
 else if(expired||!necessary||wait||busy)Display("暂停赶鸟 · "+(busy?"场景暂停":hard));
 else Display("自动赶鸟运行中 · 每 0.1 秒检查");
 }
}
