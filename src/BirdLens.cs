using TMPro;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Cam=BirdAreaPhotoCameraViewController;
using Target=BirdAreaPhotoCameraViewController.CloseUpTargetInfo;
using DeskBird2D;

[DefaultExecutionOrder(30000)]
public partial class BirdLens:MonoBehaviour {
 Cam c;
 static BirdLens pending;
 string key,act,last="等待目标",reason="";
 bool run,strict,open;
 int scanFrame=-1; int page,shots,fill=68,cursor;
 float next,refresh,check;
 List<string> rows=new List<string>();
 Dictionary<string,string> names=new Dictionary<string,string>();
 HashSet<string> missing=new HashSet<string>();
 SpriteRenderer[] scene=new SpriteRenderer[0];
 List<Component> subjects=new List<Component>();
 public static void Boot(object camera){
 try{Debug.Log("[BirdLens 0.9.0] Camera ready");var v=(Cam)camera; if(!v.GetComponent<BirdLens>()) v.gameObject.AddComponent<BirdLens>().c=v;}
 catch(Exception e){Debug.LogException(e);}
 }
 public static bool AutoSave(object model){
 if(pending && pending.c && pending.c.BL_isTakingPhoto){pending=null;return true;}
 return ((IPlayerModel)model).GetAutoSavePhoto();
 }
 static readonly System.Reflection.FieldInfo mode=typeof(MenuUIViewController).GetField("currentMenuState",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public);
 MenuUIViewController menu;
 SettingUIViewController settings;
 Transform paper;
 RectTransform book,options,album,ring,badge,flash;
 Image[] dots=new Image[8];
 CanvasGroup flashAlpha;
 TextMeshProUGUI sample,caption,progress,details,entries,percent,stamp,tab1,tab2;
 SliderOnOffComponent master,quick,hints,example;
 bool showFrame=true,second;
 SliderOnOffComponent fastSwitch,beautySwitch,dropSwitch;
 TextMeshProUGUI modeHint,limitText;
 int limit=10,dropCount;
 bool collectDrops;
 float pickupAt;
 void SetBeauty(bool value){
 strict=value;SaveSettings();next=0;Sync(beautySwitch,strict);Sync(fastSwitch,!strict);
 Debug.Log("[BirdLens 0.9.0] Beauty "+strict);
 }
 static bool CanPick(string id,bool mapUnlock,bool gift){
 if(mapUnlock||gift||String.IsNullOrWhiteSpace(id))return false;
 return !id.StartsWith("DropItem_Ticket_",StringComparison.OrdinalIgnoreCase)
     &&!id.Equals("DropItem_Photo",StringComparison.OrdinalIgnoreCase);
 }
 bool catalogLogged;
 void LogDropCatalog(){
 if(catalogLogged)return;
 var all=c.birdModel.GetAllBirdDropItemConfigList();
 if(all==null||all.Count==0)return;
 catalogLogged=true;
 foreach(var config in all){
 if(config==null||String.IsNullOrEmpty(config.Id))continue;
 var key=config.GetNameKey();
 var name=!String.IsNullOrEmpty(key)&&c.localizationModel.HasLocalization(key)?c.localizationModel.GetLocalization(key):"";
 Debug.Log("[BirdLens 0.9.0] Drop config "+config.Id+" "+name);
 }
 }
 void Pickup(BirdAreaManager area,float now){
 if(!collectDrops||now<pickupAt||Time.timeScale<=0||c.BL_isTakingPhoto)return;
 pickupAt=now+.55f;
 int count=0;
 foreach(var item in area.GetAllDropItemInstances()){
 if(!item||!item.isActiveAndEnabled||!item.BL_initialized||item.BL_isPlayingDropAnimation||item.IsCollecting||item.IsReservedForAutoCollect)continue;
 string id=item.BL_id;
 if(!CanPick(id,item.IsMapUnlockItem,item.GetComponent<GiftPhotoDropItemController>()!=null))continue;
 // Never trigger the game's radius-based chain pickup: it could include excluded items.
 item.Collect(0f,false,true,false);
 Debug.Log("[BirdLens 0.9.0] Picked "+id);
 dropCount++;if(++count>=8)break;
 }
 if(count>0){pickupAt=now+.20f;next=Mathf.Max(next,now+.045f);}
 }
 RectTransform[] menuRows;
 bool checkedMenu;
 float flashAt=-2;
 List<GameObject> saved=new List<GameObject>();
 static Color ink=new Color32(111,61,40,255),milk=new Color32(255,246,213,255),olive=new Color32(178,178,78,255);
 void OnDisable(){StopSmart();if(pending==this)pending=null;if(badge)badge.gameObject.SetActive(false);if(flash)flash.gameObject.SetActive(false);}
 void OnDestroy(){if(flash)Destroy(flash.parent.gameObject);}
 RectTransform Place(Transform p,string n,float x,float y,float w,float h){
 var r=(RectTransform)new GameObject(n,typeof(RectTransform)).transform;r.SetParent(p,false);
 Move(r,x,y,w,h);return r;
 }
 void Move(RectTransform r,float x,float y,float w,float h){
 r.pivot=r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,y);
 }
 Image Pixel(Transform p,float x,float y,float w,float h,Color color){
 var im=Place(p,"px",x,y,w,h).gameObject.AddComponent<Image>();im.raycastTarget=false;im.color=color;return im;
 }
 TextMeshProUGUI Type(Transform p,string value,float x,float y,float w,float h,float size,bool center,TextMeshProUGUI src=null){
 if(!src)src=sample;
 var t=Place(p,"BirdLens text",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
 t.font=src.font;t.fontSharedMaterial=src.fontSharedMaterial;
 if(!t.font||!t.font.HasCharacter('拍')){var f=LocalizedManager.Instance.GetFontForLanguage(src.font,SystemLanguage.ChineseSimplified);if(f)t.font=f;}
 t.fontSize=size;t.enableWordWrapping=false;t.richText=false;t.color=ink;t.raycastTarget=false;
 t.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
 t.overflowMode=TextOverflowModes.Truncate;t.text=value;return t;
 }
 Button CopyButton(Button original,Transform parent,UnityEngine.Events.UnityAction click){
 var b=Instantiate(original,parent,false);b.name="BirdLens button";
 b.onClick=new Button.ButtonClickedEvent();b.onClick.AddListener(click);
 foreach(var t in b.GetComponentsInChildren<TextMeshProUGUI>(true))t.gameObject.SetActive(false);
 b.gameObject.SetActive(true);return b;
 }
 TextMeshProUGUI SmallButton(Transform p,string str,float x,float y,float w,UnityEngine.Events.UnityAction click){
 var original=paper.Find("WindowContainer/ButtonContainer/ResetBirdAreaButton").GetComponent<Button>();
 var b=CopyButton(original,p,click);Move((RectTransform)b.transform,x,y,w,28);
 return Type(b.transform,str,0,0,w,27,14,true);
 }
 SliderOnOffComponent Switch(Transform p,float x,float y,UnityEngine.Events.UnityAction<bool> change){
 var s=Instantiate(example,p,false);s.name="BirdLens switch";
 s.onStateChanged=new UnityEngine.Events.UnityEvent<bool>();s.onStateChanged.AddListener(change);
 Move((RectTransform)s.transform,x,y,56,30);s.gameObject.SetActive(true);return s;
 }
 void Sync(SliderOnOffComponent s,bool value){if(s&&s.gameObject.activeInHierarchy&&s.IsOn()!=value)s.SetState(value,false);}
 static string SettingsFile(){
 return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BirdLens","settings-v1.txt");
 }
 void Awake(){
 try{LoadSettings(SettingsFile());}
 catch(Exception e){Debug.LogWarning("[BirdLens 0.9.0] Settings read failed: "+e.Message);}
 }
 void LoadSettings(string path){
 if(!System.IO.File.Exists(path))return;
 var fields=System.IO.File.ReadAllText(path).Trim().Split(new char[]{','});
 int[] v=new int[8];
 if(fields.Length!=v.Length)return;
 for(int i=0;i<v.Length;i++)if(!int.TryParse(fields[i],out v[i])||v[i]<0||(i<4&&v[i]>1))return;
 if(v[4]>20||v[4]%5!=0||(v[5]!=56&&v[5]!=68&&v[5]!=78)||v[6]>=times.Length||v[7]>=levels.Length)return;
 run=v[0]==1;collectDrops=v[1]==1;strict=v[2]==1;showFrame=v[3]==1;
 limit=v[4];fill=v[5];timeIndex=v[6];dimIndex=v[7];
 }
 void SaveSettings(){
 try{WriteSettings(SettingsFile());}
 catch(Exception e){Debug.LogWarning("[BirdLens 0.9.0] Settings write failed: "+e.Message);}
 }
 void WriteSettings(string path){
 System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
 string tmp=path+".tmp";
 string data=String.Join(",",new int[]{run?1:0,collectDrops?1:0,strict?1:0,showFrame?1:0,limit,fill,timeIndex,dimIndex});
 System.IO.File.WriteAllText(tmp,data);
 if(System.IO.File.Exists(path))System.IO.File.Replace(tmp,path,null);
 else System.IO.File.Move(tmp,path);
 }
 void SetAuto(bool value){Debug.Log("[BirdLens 0.9.0] Auto: "+value);run=value;SaveSettings();refresh=check=0;reason=run?"等待目标":"已暂停";Sync(quick,run);Sync(master,run);}
 void Toggle(){SetAuto(!run);}
 void PositionRows(){
 for(int i=0;i<menuRows.Length;i++){
 var r=menuRows[i];if(!r)continue;
 r.anchorMin=r.anchorMax=new Vector2(.5f,1);
 r.pivot=new Vector2(.5f,.5f);
 r.anchoredPosition=new Vector2(0,-(i<6?26+56*i:i==6?359:412));
 }
 }
 void CheckRows(){
 if(menuRows==null||!menuRows[0].gameObject.activeInHierarchy)return;
 PositionRows();
 if(checkedMenu)return;
 string report="";float prev=float.PositiveInfinity;
 foreach(var r in menuRows){
 if(!r||!r.gameObject.activeInHierarchy)return;
 float y=r.anchoredPosition.y,h=r.rect.height*.5f;
 if(y+h>prev+.1f)Debug.LogWarning("[BirdLens] overlap "+r.name);
 prev=y-h;report+=" "+r.name+" "+y+"/"+r.rect.height;
 }
 Debug.Log("[BirdLens 0.9.0] Rows:"+report);checkedMenu=true;
 }
 void SetupUI(){
 menu=MenuUIViewController.Instance;settings=menu.settingPanel;paper=settings.panel.transform;
 if(!paper.Find("PhotoContainer"))paper=settings.parentPanel.transform.Find("NewPanel");
 sample=menu.settingButton.GetComponentInChildren<TextMeshProUGUI>(true);
 example=paper.Find("PhotoContainer/AutoSaveContainer/OnOffSlider").GetComponent<SliderOnOffComponent>();
 var stack=(RectTransform)menu.settingButton.transform.parent;
 var group=stack.GetComponent<VerticalLayoutGroup>();
 var enter=CopyButton(menu.settingButton,stack,ShowBook);
 enter.transform.SetSiblingIndex(menu.settingButton.transform.GetSiblingIndex()+1);
 var label=Type(enter.transform,"模组设置",15,0,147,50,25,true,sample);label.color=sample.color;
 var row=Place(stack,"BirdLens quick",0,0,196,45);row.SetSiblingIndex(enter.transform.GetSiblingIndex()+1);
 var text=Type(row,"自动拍照",-32,0,128,44,24,true);text.color=sample.color;
 quick=Switch(row,63,0,SetAuto);
 if(group)group.enabled=false;
 stack.pivot=new Vector2(.5f,1);stack.anchoredPosition+=new Vector2(0,50);
 stack.localScale=new Vector3(.83f,.83f,1);
 menuRows=new RectTransform[]{(RectTransform)menu.albumButton.transform,(RectTransform)menu.birdAreaMapButton.transform,(RectTransform)menu.qaButton.transform,(RectTransform)menu.onlineButton.transform,(RectTransform)menu.settingButton.transform,(RectTransform)enter.transform,row,(RectTransform)stack.Find("ExitButton")};
 PositionRows();
 book=Place(paper,"BirdLens settings",0,0,494,510);book.gameObject.SetActive(false);
 var title=paper.Find("TitleText").GetComponent<TextMeshProUGUI>();
 caption=Type(book,"模组设置",0,228,183,53,30,true,title);caption.color=title.color;
 var tab=paper.Find("SwitchButtonContainer/WindowButton").GetComponent<Button>();
 var a=CopyButton(tab,book,delegate{Page(false);});Move((RectTransform)a.transform,-169,168,96,20);
 var b=CopyButton(tab,book,delegate{Page(true);});Move((RectTransform)b.transform,-169,118,96,20);
 tab1=Type(a.transform,"拍摄设置",0,0,112,35,19,true);
 tab2=Type(b.transform,"待拍图鉴",0,0,112,35,19,true);
 // The selection image can be disabled. Keep a separate hit area alive.
 foreach(var btn in new Button[]{a,b}){
 var hit=Place(btn.transform,"Tab hit",0,0,116,42).gameObject.AddComponent<Image>();
 hit.color=Color.clear;hit.raycastTarget=true;btn.interactable=true;
 }
 options=Place(book,"Settings",0,0,0,0);album=Place(book,"Album",0,0,0,0);
 Type(options,"自动拍照",12,166,200,32,19,false);
 master=Switch(options,158,166,SetAuto);
 Type(options,"符合条件就拍",12,126,200,32,18,false);
 fastSwitch=Switch(options,158,126,delegate(bool v){SetBeauty(!v);});
 Type(options,"拍美照",12,87,200,32,18,false);
 beautySwitch=Switch(options,158,87,SetBeauty);
 modeHint=Type(options,"",58,58,292,24,14,false);
 Type(options,"美照遮挡上限",12,23,200,32,17,false);
 limitText=SmallButton(options,"10%",146,23,84,delegate{limit=limit==20?0:limit+5;SaveSettings();});
 Type(options,"主体占比",12,-17,200,32,17,false);
 percent=SmallButton(options,"68%",146,-17,84,delegate{fill=fill==68?78:fill==78?56:68;SaveSettings();});
 Type(options,"自动收集掉落物",12,-58,200,32,18,false);
 dropSwitch=Switch(options,158,-58,delegate(bool v){collectDrops=v;SaveSettings();pickupAt=0;Debug.Log("[BirdLens 0.9.0] Auto pickup "+v);});
 Type(options,"显示取景提示",12,-97,200,32,18,false);
 hints=Switch(options,158,-97,delegate(bool v){showFrame=v;SaveSettings();});
 Pixel(options,50,-122,278,1,new Color32(191,153,119,160));
 progress=Type(options,"",58,-144,292,26,15,false);
 details=Type(options,"",58,-170,292,25,14,false);
 stamp=Type(options,"",58,-196,292,25,14,false);
 Type(album,"待拍特写",15,165,206,32,19,false);
 entries=Type(album,"",58,9,292,265,15,false);entries.lineSpacing=9;
 SmallButton(album,"上一页",-49,-170,78,delegate{page=Math.Max(0,page-1);});
 SmallButton(album,"下一页",151,-170,78,delegate{page++;});
 counter=Type(album,"",51,-170,114,30,15,true);
 SetupEffectPage(tab);SetupSmart(tab);Page(false);MakeFlash();MakeBadge();
 Debug.Log("[BirdLens 0.9.0] Native menu ready: "+paper.name+" / "+sample.font.name+" / "+example.name);
 }
 TextMeshProUGUI counter;
 void Page(bool showList){HideSmart();
 effects.gameObject.SetActive(false);tab3.transform.parent.GetComponent<Image>().enabled=false;
 if(open)Debug.Log("[BirdLens 0.9.0] Tab "+(showList?"Album":"Options"));second=showList;options.gameObject.SetActive(!second);album.gameObject.SetActive(second);
 tab1.transform.parent.GetComponent<Image>().enabled=!second;
 tab2.transform.parent.GetComponent<Image>().enabled=second;
 }
 void ShowBook(){
 if(open){settings.Close();return;}
 if(settings.IsActive())return;
 settings.Open();saved.Clear();
 foreach(Transform child in paper){
 if(child==book||child.name=="Background"||child.name=="CloseButton"||!child.gameObject.activeSelf)continue;
 saved.Add(child.gameObject);child.gameObject.SetActive(false);
 }
 open=true;book.gameObject.SetActive(true);Page(false);refresh=0;
 Debug.Log("[BirdLens 0.9.0] Settings open");
 }
 void RestorePage(){
 book.gameObject.SetActive(false);open=false;
 foreach(var go in saved)if(go)go.SetActive(true);saved.Clear();
 }
 // Grid units are two screen pixels. Only enabled tools occupy space.
 static readonly string[] CameraIcon={
 "....####....",
 ".##.####....",
 "############",
 "####....##o#",
 "###..oo..###",
 "###.ooo..###",
 "###..oo..###",
 "####....####",
 "############"};
 static readonly string[] FlightIcon={
 "....##.........",
 "....###........",
 ".....###..###..",
 "oo...####.#.##.",
 "......#######oo",
 "..oo.########..",
 "....#######....",
 "...###..##.....",
 ".......##......"};
 RectTransform photoGlyph,driveGlyph;
 Image[] badgeEdges=new Image[4];
 int badgeMode=-1;
 static int BadgeMode(bool photo,bool flight){return (photo?1:0)|(flight?2:0);}
 static int BadgeWidth(int state){return state==0?0:state==3?152:state==1?114:120;}
 RectTransform Glyph(string name,string[] rows){
 var tile=Place(badge,name,0,0,0,0);
 for(int y=0;y<rows.Length;y++){
 string row=rows[y];
 for(int x=0;x<row.Length;){
 char ch=row[x];int start=x++;
 while(x<row.Length&&row[x]==ch)x++;
 if(ch!='.')Pixel(tile,start+x,8-2*y,2*(x-start),2,ch=='#'?ink:olive);
 }
 }
 return tile;
 }
 void LayoutBadge(int state){
 if(badgeMode==state)return;
 badgeMode=state;
 int width=BadgeWidth(state);
 badge.sizeDelta=new Vector2(width,30);
 for(int i=0;i<4;i++)badgeEdges[i].rectTransform.sizeDelta=new Vector2(width-new int[]{4,0,8,4}[i],new int[]{30,26,26,22}[i]);
 float left=-width*.5f;
 ring.anchoredPosition=new Vector2(left+14,0);
 photoGlyph.gameObject.SetActive((state&1)!=0);
 driveGlyph.gameObject.SetActive((state&2)!=0);
 photoGlyph.anchoredPosition=new Vector2(left+82,0);
 driveGlyph.anchoredPosition=new Vector2(left+(state==3?114:82),0);
 }
 void MakeBadge(){
 badge=Place(flash.parent,"BirdLens AUTO",0,0,110,30);
 for(int i=0;i<4;i++)badgeEdges[i]=Pixel(badge,0,0,1,1,i<2?ink:milk);
 ring=Place(badge,"Auto label",0,0,0,0);
 for(int i=0;i<8;i++){float f=i*Mathf.PI/4;dots[i]=Pixel(ring,Mathf.Round(7*Mathf.Sin(f)),Mathf.Round(7*Mathf.Cos(f)),3,3,ink);}
 string[] letters={"01110100011000111111100011000110001","10001100011000110001100011000101110","11111001000010000100001000010000100","01110100011000110001100011000101110"};
 for(int j=0;j<4;j++)for(int i=0;i<35;i++)if(letters[j][i]=='1')Pixel(ring,13+j*12+(i%5)*2,6-(i/5)*2,2,2,ink);
 Pixel(ring,62,0,2,16,new Color32(204,169,123,255));
 photoGlyph=Glyph("Auto camera",CameraIcon);
 driveGlyph=Glyph("Auto drive",FlightIcon);
 badge.gameObject.SetActive(false);
 }

 RectTransform effects;
 TextMeshProUGUI tab3,durationLabel,dimLabel;
 readonly float[] times={1.2f,2f,3f,4f};
 readonly int[] levels={0,25,45,60};
 int timeIndex=1,dimIndex=2;
 Image[] shades=new Image[4];
 RectTransform[] corners=new RectTransform[4];
 Rect lastWindow;
 float lifetime;
 bool sampleActive;
 void EffectPage(){HideSmart();
 options.gameObject.SetActive(false);album.gameObject.SetActive(false);effects.gameObject.SetActive(true);
 tab1.transform.parent.GetComponent<Image>().enabled=false;
 tab2.transform.parent.GetComponent<Image>().enabled=false;
 tab3.transform.parent.GetComponent<Image>().enabled=true;
 }
 void SetupEffectPage(Button tab){
 var trigger=CopyButton(tab,book,EffectPage);Move((RectTransform)trigger.transform,-169,68,96,20);
 tab3=Type(trigger.transform,"取景效果",0,0,112,35,19,true);
 var hit=Place(trigger.transform,"Tab hit",0,0,116,42).gameObject.AddComponent<Image>();
 hit.color=Color.clear;hit.raycastTarget=true;trigger.interactable=true;
 effects=Place(book,"Viewfinder",0,0,0,0);
 Type(effects,"提示时长",12,164,200,32,18,false);
 durationLabel=SmallButton(effects,"2 秒",146,164,84,delegate{timeIndex=(timeIndex+1)%times.Length;SaveSettings();Preview();});
 Type(effects,"框外暗度",12,111,200,32,18,false);
 dimLabel=SmallButton(effects,"45%",146,111,84,delegate{dimIndex=(dimIndex+1)%levels.Length;SaveSettings();Preview();});
 Type(effects,"点击数值切换，选 0% 只显示框线",58,72,292,25,14,false);
 Pixel(effects,50,42,278,1,new Color32(191,153,119,160));
 SmallButton(effects,"预览效果",50,-3,112,Preview);
 Type(effects,"预览不拍照，不保存照片",50,-45,290,25,15,true);
 Type(effects,"取景框只在屏幕上显示",50,-118,290,24,15,true);
 Type(effects,"连续拍摄时跟随最新一张",50,-145,290,24,15,true);
 Type(effects,"F7  预览取景效果",50,-200,290,26,14,true);
 }
 Rect Window(){
 Rect r=c.GetBirdAreaWindowScreenBounds();
 return Rect.MinMaxRect(Mathf.Max(0,Mathf.Ceil(r.xMin)),Mathf.Max(0,Mathf.Ceil(r.yMin)),Mathf.Min(Screen.width,Mathf.Floor(r.xMax)),Mathf.Min(Screen.height,Mathf.Floor(r.yMax)));
 }
 void Preview(){
 Rect r=Window();if(r.width<30||r.height<30||!c.BL_birdAreaManager.BL_birdArea||c.BL_birdAreaManager.IsBirdAreaRunBack())return;
 var size=new Vector2(Mathf.Min(.48f*r.width,.74f*r.height),.52f*r.height);
 Mark(new Rect(r.center-size*.5f,size),true);
 Debug.Log("[BirdLens 0.9.0] Preview "+times[timeIndex]+"s "+levels[dimIndex]+"%");
 }
 void MakeFlash(){
 var root=new GameObject("BirdLens shutter",typeof(RectTransform),typeof(Canvas));
 var cv=root.GetComponent<Canvas>();cv.renderMode=RenderMode.ScreenSpaceOverlay;cv.sortingOrder=29000;cv.pixelPerfect=true;
 flash=Place(root.transform,"Focus",0,0,0,0);flashAlpha=flash.gameObject.AddComponent<CanvasGroup>();flashAlpha.blocksRaycasts=false;flashAlpha.interactable=false;
 for(int i=0;i<4;i++)shades[i]=Pixel(flash,0,0,1,1,Color.clear);
 for(int i=0;i<4;i++){
 bool horizontal=i<2;float edge=(i%2);
 var line=Pixel(flash,0,0,1,1,new Color32(255,246,211,215)).rectTransform;
 line.anchorMin=horizontal?new Vector2(0,edge):new Vector2(edge,0);
 line.anchorMax=horizontal?new Vector2(1,edge):new Vector2(edge,1);
 line.sizeDelta=horizontal?new Vector2(0,2):new Vector2(2,0);
 line.anchoredPosition=horizontal?new Vector2(0,1-2*edge):new Vector2(1-2*edge,0);
 }
 int n=0;
 for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2){
 var corner=Place(flash,"Corner",0,0,0,0);corners[n++]=corner;corner.anchorMin=corner.anchorMax=new Vector2((x+1)/2,(y+1)/2);
 Pixel(corner,-x*17,-y*5,34,10,ink);Pixel(corner,-x*5,-y*17,10,34,ink);
 Pixel(corner,-x*17,-y*5,30,5,milk);Pixel(corner,-x*5,-y*17,5,30,milk);
 Pixel(corner,-x*5,-y*5,5,5,olive);
 }
 flash.gameObject.SetActive(false);
 }
 static Rect Strip(int i,Rect w,Rect hole){
 float l=Mathf.Clamp(hole.xMin,w.xMin,w.xMax),r=Mathf.Clamp(hole.xMax,w.xMin,w.xMax);
 float b=Mathf.Clamp(hole.yMin,w.yMin,w.yMax),t=Mathf.Clamp(hole.yMax,w.yMin,w.yMax);
 switch(i){
 case 0:return Rect.MinMaxRect(w.xMin,w.yMin,w.xMax,b);
 case 1:return Rect.MinMaxRect(w.xMin,t,w.xMax,w.yMax);
 case 2:return Rect.MinMaxRect(w.xMin,b,l,t);
 default:return Rect.MinMaxRect(r,b,w.xMax,t);
 }
 }
 void Mark(Rect shot,bool preview=false){
 if((!preview&&!showFrame)||!flash)return;
 Rect w=Window();
 if(w.width<2||w.height<2)return;
 shot=Rect.MinMaxRect(Mathf.Max(w.xMin,Mathf.Round(shot.xMin)),Mathf.Max(w.yMin,Mathf.Round(shot.yMin)),Mathf.Min(w.xMax,Mathf.Round(shot.xMax)),Mathf.Min(w.yMax,Mathf.Round(shot.yMax)));
 if(shot.width<4||shot.height<4)return;
 lastWindow=w;sampleActive=preview;lifetime=times[timeIndex];
 flash.anchoredPosition=shot.center-new Vector2(Screen.width,Screen.height)*.5f;
 flash.sizeDelta=shot.size;
 for(int i=0;i<4;i++){
 Rect mask=Strip(i,w,shot);
 var s=shades[i];s.enabled=mask.width>0&&mask.height>0&&levels[dimIndex]>0;
 s.rectTransform.anchoredPosition=mask.center-shot.center;s.rectTransform.sizeDelta=mask.size;
 s.color=new Color(.065f,.046f,.032f,levels[dimIndex]*.01f);
 corners[i].localScale=Vector3.one*Mathf.Min(1.35f,Mathf.Min(shot.width,shot.height)/90f);
 }
 flashAt=Time.unscaledTime;flashAlpha.alpha=1;flash.gameObject.SetActive(true);
 }
 static float Fade(float age,float duration){
 float tail=Mathf.Min(.55f,duration*.30f);
 return Mathf.SmoothStep(1,0,Mathf.Clamp01((age-duration+tail)/tail));
 }
 void UpdateEffect(){
 if(effects.gameObject.activeInHierarchy){
 durationLabel.text=times[timeIndex].ToString("0.#")+" 秒";
 dimLabel.text=levels[dimIndex]+"%";
 }
 if(Input.GetKeyDown(KeyCode.F7)&&!c.BL_isPhotoModeActive)Preview();
 if(!flash.gameObject.activeSelf)return;
 float age=Time.unscaledTime-flashAt;
 if(age>=lifetime||(!showFrame&&!sampleActive)||c.BL_isPhotoModeActive||!c.BL_birdAreaManager.BL_birdArea||c.BL_birdAreaManager.IsBirdAreaRunBack()||Window()!=lastWindow){
 flash.gameObject.SetActive(false);return;
 }
 flashAlpha.alpha=Fade(age,lifetime);
 }
 void DrawUI(){
 if(!book){if(!MenuUIViewController.Instance||!MenuUIViewController.Instance.settingPanel)return;SetupUI();}
 if(open&&!settings.IsActive())RestorePage();
 if(Input.GetKeyDown(KeyCode.F8))Toggle();
 if(Input.GetKeyDown(KeyCode.F9))ShowBook();
 CheckRows(); Sync(quick,run);
 int state=BadgeMode(run,drive); bool small=state!=0&&mode.GetValue(menu).ToString()=="Small";
 badge.gameObject.SetActive(small);
 if(small){LayoutBadge(state);
 var wi=menu.windowImage;var cv=wi.canvas;
 if(cv&&wi.gameObject.activeInHierarchy){
 Vector2 pt=RectTransformUtility.WorldToScreenPoint(cv.renderMode==RenderMode.ScreenSpaceOverlay?null:cv.worldCamera,wi.rectTransform.TransformPoint(wi.rectTransform.rect.max));
 float half=BadgeWidth(state)*.5f+2; badge.anchoredPosition=new Vector2(Mathf.Clamp(Mathf.Round(pt.x)+24-half,half,Screen.width-half)-Screen.width*.5f,Mathf.Clamp(Mathf.Round(pt.y)+2,17,Screen.height-17)-Screen.height*.5f);
 }else badge.gameObject.SetActive(false);
 int head=(int)(Time.unscaledTime*9);for(int i=0;i<8;i++)dots[i].color=Color.Lerp(ink,olive,((head-i)&7)/7f);}
 UpdateEffect();
  if(!open)return;
 Sync(master,run);Sync(beautySwitch,strict);Sync(fastSwitch,!strict);Sync(dropSwitch,collectDrops);
 modeHint.text=strict?"单鸟完整入镜，飞行等待展翅":"只要游戏认定为缺少的特写就拍";
 limitText.text=limit+"%";Sync(hints,showFrame);
 percent.text=fill+"%";progress.text="待拍 "+rows.Count+" 项    已拍 "+shots+"    已拾取 "+dropCount;
 details.text=reason==""?"自动拍照已关闭":reason;stamp.text=last;
 int count=Math.Max(1,(rows.Count+9)/10);page=Mathf.Clamp(page,0,count-1);
 counter.text=(page+1)+" / "+count;
 entries.text=rows.Count==0?"暂无缺项":String.Join("\n",rows.GetRange(page*10,Math.Min(10,rows.Count-page*10)).ToArray());
 }


 static string K(string id,string action){return id+"|"+action;}
 // The album has already normalized its behavior IDs. Convert raw camera actions once,
 // just as PlayerModel.BuildCloseUpPhotoMapKey does. Keep the raw ID for camera locks.
 static readonly Dictionary<string,string> albumActions=new Dictionary<string,string>();
 static string TargetKey(string id,string action){
 if(String.IsNullOrEmpty(action))return null;
 string albumAction;
 if(!albumActions.TryGetValue(action,out albumAction)){
 albumAction=Assets.Scripts.Module.Bird.BirdGenerateManager.NormalizeBehaviorActionName(action);
 albumActions[action]=albumAction;
 }
 return K(id,albumAction);
 }
 void Album(){
 rows.Clear();names.Clear();missing.Clear();
 foreach(var b in c.birdModel.GetAllBirdConfigList()){
 string id=b.Id;
 var normal=c.birdModel.GetAllUnlockableBehaviorIdList(id);
 var actions=normal==null?new List<string>():new List<string>(normal);
 var brood=c.playerModel.GetBroodCloseUpActionIdList(id);if(brood!=null)actions.AddRange(brood);
 actions.RemoveAll(delegate(string action){return String.IsNullOrEmpty(action)||c.playerModel.HasBirdCloseUpPhoto(id,action);});
 if(actions==null||actions.Count==0)continue;
 string n=c.birdModel.GetBirdNameKey(id);
 if(!String.IsNullOrEmpty(n)&&c.localizationModel.HasLocalization(n))n=c.localizationModel.GetLocalization(n);
 else n=id;
 names[id]=String.IsNullOrEmpty(n)?id:n;
 foreach(string a in actions)if(!String.IsNullOrEmpty(a)&&missing.Add(K(id,a)))rows.Add(names[id]+"   /   "+a);
 }
 refresh=Time.unscaledTime+5;
 }
 void LateUpdate(){
 try{Tick();}catch(Exception e){run=false;reason="已暂停 "+e.GetType().Name;Debug.LogException(e);enabled=false;}
 }
 void Tick(){
 if(!c||!c.BL_mainCamera||!c.BL_birdAreaManager||!c.isActiveAndEnabled){return;}
 DrawUI();var area=c.BL_birdAreaManager;SmartTick(area);
 if(key!=null&&!c.BL_isTakingPhoto){
 if(pending==this)pending=null;
 bool ok=c.playerModel.HasBirdCloseUpPhoto(key,act);
 if(ok){shots++;missing.Remove(TargetKey(key,act));refresh=Mathf.Min(refresh,Time.unscaledTime+.5f);Debug.Log("[BirdLens 0.9.0] Saved "+key+" / "+act);}
 last=(ok?"已收录 ":"未保存 ")+(names.ContainsKey(key)?names[key]:key)+" / "+act;
 key=null;next=Time.unscaledTime+(ok?(strict?.45f:.12f):8f);
 }
 if(!area.BL_birdArea||!area.BL_birdArea.gameObject.activeInHierarchy||area.IsBirdAreaRunBack()||c.BL_isPhotoModeActive||area.IsVisitingAny){
 return;}
 var window=c.GetBirdAreaWindowScreenBounds();
 if(window.width<5)window=new Rect(0,0,Screen.width,Screen.height);
 float now=Time.unscaledTime;
 if((run||open)&&now>=refresh)Album();
 
 if(BirdAreaBuildingOperationViewController.Instance&&BirdAreaBuildingOperationViewController.Instance.IsActive()){reason="布置中";return;}
 LogDropCatalog();Pickup(area,now);
 if(!c.playerModel.IsPhotoFeatureUnlocked()){reason="等待拍照功能解锁";return;}
 if(!run||c.BL_isTakingPhoto||now<next||Time.timeScale<=0||Input.GetMouseButton(0)||Input.GetMouseButton(1)||c.BL_followingTarget!=null)return;
 if(now>=check){
 subjects.Clear();subjects.AddRange(FindObjectsOfType<BirdAbstractViewController>());subjects.AddRange(FindObjectsOfType<BroodPhotoTarget>());
 foreach(var chick in FindObjectsOfType<BirdXiaoPTChickController>())subjects.AddRange(chick.GetComponentsInChildren<Collider2D>());
 foreach(var chick in FindObjectsOfType<BirdShuiZhiChickController>())subjects.AddRange(chick.GetComponentsInChildren<Collider2D>());
 check=now+(strict?.23f:.14f);
 }
 reason="等待缺项出现";next=now+(strict?.055f:.025f);
 for(int k=0;k<subjects.Count;k++){
 var obj=subjects[(cursor+k)%subjects.Count];if(!obj||!obj.gameObject.activeInHierarchy)continue;
 Target t=obj is Collider2D?c.CreateCloseUpTargetInfo((Collider2D)obj):obj is BroodPhotoTarget?c.CreateCloseUpTargetInfo((BroodPhotoTarget)obj):c.CreateCloseUpTargetInfo((BirdAbstractViewController)obj);
 if(t==null||t.isOnlineVisitorBird||!PhotoAllowed(drive,wanted,t.BirdId)||!Visible(t.renderer)||!missing.Contains(TargetKey(t.BirdId,t.actionId)))continue;
 if(TryPhoto(t,window)){cursor=(cursor+k+1)%subjects.Count;return;}
 }
 }
 bool Visible(SpriteRenderer sr){return sr&&sr.enabled&&sr.sprite&&sr.gameObject.activeInHierarchy&&sr.color.a>.04f&&(c.BL_mainCamera.cullingMask&(1<<sr.gameObject.layer))!=0;}
 Rect ScreenBox(SpriteRenderer sr){
 Bounds b=sr.bounds;var lo=c.BL_mainCamera.WorldToScreenPoint(b.min);var hi=c.BL_mainCamera.WorldToScreenPoint(b.max);
 return Rect.MinMaxRect(lo.x,lo.y,hi.x,hi.y);
 }
 bool TryPhoto(Target t,Rect area){
 var sr=t.renderer;var bird=ScreenBox(sr);
 if((strict&&sr.color.a<.96f)||bird.width<1||bird.height<1||!area.Overlaps(bird)||!new Rect(0,0,Screen.width,Screen.height).Overlaps(bird))return false;
 if(strict&&t.actionId=="Fly"&&!Spread(sr,t.BirdId)){reason="等待展翅";return false;}
 RectTransform f=c.BL_frame;var oldSize=f.sizeDelta;var pos=f.anchoredPosition3D;float oldScale=c.BL_currentScale;
 var cached=c.BL_cachedCloseUpTarget;int frame=c.BL_cachedCloseUpTargetFrame;
 try{
 Vector2 unit=c.BL_originalSize*(c.BL_baseCameraSize/c.BL_mainCamera.orthographicSize);
 f.sizeDelta=unit;var baseline=c.GetFrameScreenRect();if(baseline.width<=0||baseline.height<=0)return false;
 float need=Mathf.Max(bird.width/baseline.width,bird.height/baseline.height);
 float scale=Mathf.Clamp(need*100f/fill,c.BL_closeUpMinScale,c.BL_closeUpMaxScale);
 if(!strict)scale=Mathf.Max(c.BL_closeUpMinScale,Mathf.Min(scale,Mathf.Min(Screen.width/baseline.width,Screen.height/baseline.height)));
 float ratio=need/scale;
 if(strict&&(ratio<.30f||ratio>.89f)){reason="超出特写尺寸";return false;}
 c.BL_currentScale=scale;f.sizeDelta=unit*scale;
 var rect=c.GetFrameScreenRect();float w=rect.width/2,h=rect.height/2;
 float l=Mathf.Max(0,area.xMin),r=Mathf.Min(Screen.width,area.xMax),b=Mathf.Max(0,area.yMin),u=Mathf.Min(Screen.height,area.yMax);
 if(!strict){if(r-l<2*w){l=0;r=Screen.width;}if(u-b<2*h){b=0;u=Screen.height;}}
 if(r-l<2*w||u-b<2*h)return false;
 Vector2 center=new Vector2(Mathf.Clamp(bird.center.x,l+w,r-w),Mathf.Clamp(bird.center.y,b+h,u-h));
 var canvas=f.GetComponentInParent<Canvas>(true);Camera cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
 Vector3 p,q;
 if(!RectTransformUtility.ScreenPointToWorldPointInRectangle(f,rect.center,cam,out p)||!RectTransformUtility.ScreenPointToWorldPointInRectangle(f,center,cam,out q))return false;
 f.position+=q-p;rect=c.GetFrameScreenRect();
 if(!rect.Overlaps(bird)||(strict&&!Fits(rect,bird))||!Fits(new Rect(l-1,b-1,r-l+2,u-b+2),rect,0)){reason="等待完整入镜";return false;}
 if(strict&&!ClearShot(sr,rect,bird))return false;
 c.SetFollowingTarget(t);
 var locked=c.GetCenteredCloseUpTarget();
 if(locked==null||locked.renderer!=sr||locked.actionId!=t.actionId||locked.BirdId!=t.BirdId){
 if(t.actionId!="Chick")return false;c.SetFollowingTarget(null);c.BL_cachedCloseUpTargetFrame=-1;locked=c.GetCenteredCloseUpTarget();if(locked==null||locked.renderer!=sr||locked.actionId!=t.actionId||locked.BirdId!=t.BirdId)return false;
 }
 if(!c.IsBirdCloseUpActive()||c.GetCenteredCloseUpTarget().renderer!=sr||c.playerModel.HasBirdCloseUpPhoto(t.BirdId,t.actionId))return false;
 pending=this;key=t.BirdId;act=t.actionId;reason="拍摄中 · "+act;c.TakePhoto();if(c.BL_isTakingPhoto)Mark(rect);return true;
 }finally{c.SetFollowingTarget(null);c.BL_cachedCloseUpTarget=cached;c.BL_cachedCloseUpTargetFrame=frame;c.BL_currentScale=oldScale;f.sizeDelta=oldSize;f.anchoredPosition3D=pos;}
 }
 static bool Fits(Rect a,Rect b,float margin=.04f){return b.xMin>=a.xMin+a.width*margin&&b.xMax<=a.xMax-a.width*margin&&b.yMin>=a.yMin+a.height*margin&&b.yMax<=a.yMax-a.height*margin;}
 readonly float[] coverage=new float[N*N];
 readonly List<SpriteRenderer> blockers=new List<SpriteRenderer>();
 bool ClearShot(SpriteRenderer sr,Rect rect,Rect bird){
 if(scanFrame!=Time.frameCount){scene=FindObjectsOfType<SpriteRenderer>();scanFrame=Time.frameCount;}
 blockers.Clear();
 foreach(var x in scene){
 if(x==sr||x==c.BL_cachedBorderSprite||!Visible(x))continue;
 Rect other=ScreenBox(x);if(!rect.Overlaps(other))continue;
 if(x.GetComponentInParent<BirdAbstractViewController>()||x.GetComponentInParent<BroodPhotoTarget>()||x.GetComponentInParent<OnlineBirdPuppetController>()||x.GetComponentInParent<BirdXiaoPTChickController>()||x.GetComponentInParent<BirdShuiZhiChickController>()){reason="有其他鸟入镜";return false;}
 if(other.Overlaps(bird)&&Cam.IsRenderedInFront(x,sr))blockers.Add(x);
 }
 if(blockers.Count==0)return true;
 var body=Silhouette(sr.sprite);
 if(!body.usable){reason="无法识别鸟身轮廓";return false;}
 Array.Clear(coverage,0,coverage.Length);
 foreach(var x in blockers)Accumulate(sr,body,x);
 int percent=Covered(body.a,coverage);
 if(percent>limit){reason="鸟身遮挡 "+percent+"%  /  上限 "+limit+"%";return false;}
 return true;
 }
 // Count each point of the bird only once, even under overlapping branches.
 static int Covered(byte[] body,float[] layers){
 double total=0,covered=0;
 for(int i=0;i<body.Length;i++){
 if(body[i]<55)continue;
 total+=body[i];covered+=body[i]*layers[i];
 }
 return total==0?100:(int)Math.Ceiling(covered*100/total-0.00001);
 }
 void Accumulate(SpriteRenderer bird,Mask body,SpriteRenderer front){
 var ab=bird.sprite.bounds;var bb=front.sprite.bounds;
 var map=front.transform.worldToLocalMatrix*bird.transform.localToWorldMatrix;
 bool scaled=front.drawMode!=SpriteDrawMode.Simple;
 if(scaled)bb=front.localBounds;
 Mask b=Silhouette(front.sprite);
 if(bb.size.x<=0||bb.size.y<=0)return;
 for(int i=0;i<N*N;i++){
 if(body.a[i]<55||coverage[i]>=.999f)continue;
 Vector3 pos=ab.min+new Vector3((i%N+.5f)*ab.size.x/N,(i/N+.5f)*ab.size.y/N,0);
 if(bird.flipX)pos.x=-pos.x;if(bird.flipY)pos.y=-pos.y;
 pos=map.MultiplyPoint3x4(pos);
 if(!scaled&&front.flipX)pos.x=-pos.x;if(!scaled&&front.flipY)pos.y=-pos.y;
 int x=Mathf.FloorToInt((pos.x-bb.min.x)*N/bb.size.x),y=Mathf.FloorToInt((pos.y-bb.min.y)*N/bb.size.y);
 if(x<0||x>=N||y<0||y>=N)continue;
 float alpha=b.a[y*N+x]*front.color.a/255f;
 if(alpha>.05f)coverage[i]+=(1-coverage[i])*Mathf.Min(1,alpha);
 }
 }
 // Rebuild local sprite orientation from mesh UVs, including rotated atlas entries.
 static void SampleMesh(Sprite s,Vector2 min,Vector2 max,Color32[] pixels,byte[] dest){
 var uv=s.uv;var v=s.vertices;var tr=s.triangles;var bounds=s.bounds;
 for(int i=0;i<v.Length;i++)v[i]=new Vector2((v[i].x-bounds.min.x)*N/bounds.size.x,(v[i].y-bounds.min.y)*N/bounds.size.y);
 for(int k=0;k<tr.Length;k+=3){
 int ia=tr[k],ib=tr[k+1],ic=tr[k+2];Vector2 a=v[ia],b=v[ib],c=v[ic];
 Vector2 u=b-a,w=c-a;float det=u.x*w.y-u.y*w.x;
 if(Mathf.Abs(det)<.00001f)continue;
 int x0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.x,Mathf.Min(b.x,c.x)))),x1=Mathf.Min(N,Mathf.CeilToInt(Mathf.Max(a.x,Mathf.Max(b.x,c.x))));
 int y0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.y,Mathf.Min(b.y,c.y)))),y1=Mathf.Min(N,Mathf.CeilToInt(Mathf.Max(a.y,Mathf.Max(b.y,c.y))));
 for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){
 float dx=x+.5f-a.x,dy=y+.5f-a.y;
 float f=(dx*w.y-dy*w.x)/det,g=(dy*u.x-dx*u.y)/det;
 if(f<-.0001f||g<-.0001f||f+g>1.0001f)continue;
 Vector2 tex=uv[ia]*(1-f-g)+uv[ib]*f+uv[ic]*g;
 int tx=Mathf.Clamp(Mathf.FloorToInt(N*(tex.x-min.x)/(max.x-min.x)),0,N-1);
 int ty=Mathf.Clamp(Mathf.FloorToInt(N*(tex.y-min.y)/(max.y-min.y)),0,N-1);
 dest[x+y*N]=pixels[tx+ty*N].a;
 }
 }
 }
 // Sample the sprite on the GPU because most imported textures are not CPU-readable.
 const int N=96;
 class Mask {public byte[] a=new byte[N*N];public float aspect;public bool usable;}
 Dictionary<Sprite,Mask> masks=new Dictionary<Sprite,Mask>();
 Mask Silhouette(Sprite s){
 Mask data;if(masks.TryGetValue(s,out data))return data;
 if(masks.Count>=256)masks.Clear();
 data=new Mask();masks[s]=data;
 
 var uv=s.uv;Vector2 min=Vector2.one,max=Vector2.zero;
 foreach(var v in uv){min=Vector2.Min(min,v);max=Vector2.Max(max,v);}
 if(max.x<=min.x||max.y<=min.y)return data;
 RenderTexture prev=RenderTexture.active,rt=RenderTexture.GetTemporary(N,N,0,RenderTextureFormat.ARGB32);
 Texture2D tmp=null;
 try{
 Graphics.Blit(s.texture,rt,max-min,min);RenderTexture.active=rt;
 tmp=new Texture2D(N,N,TextureFormat.RGBA32,false);tmp.ReadPixels(new Rect(0,0,N,N),0,0,false);
 var pixels=tmp.GetPixels32();SampleMesh(s,min,max,pixels,data.a);int left=N,right=0,top=0,bot=N,solid=0;
 for(int i=0;i<pixels.Length;i++){
 byte a=data.a[i];if(a<80)continue;
 int x=i%N,y=i/N;left=Math.Min(left,x);right=Math.Max(right,x);bot=Math.Min(bot,y);top=Math.Max(top,y);solid++;
 }
 if(solid>30){
 data.usable=true;
 data.aspect=(top-bot+1f)/(right-left+1f)*s.bounds.size.y/s.bounds.size.x;
 }
 }finally{RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);if(tmp)Destroy(tmp);}
 return data;
 }
 Dictionary<string,Vector2> range=new Dictionary<string,Vector2>();
 bool Spread(SpriteRenderer sr,string id){
 Mask m=Silhouette(sr.sprite);if(!m.usable)return false;
 float aspect=m.aspect;
 Vector2 mm;
 if(!range.TryGetValue(id,out mm))mm=new Vector2(aspect,aspect);
 mm.x=Mathf.Min(mm.x,aspect);mm.y=Mathf.Max(mm.y,aspect);range[id]=mm;
 return mm.y>mm.x*1.25f&&aspect>=mm.y*.94f&&aspect>.68f;
 }
}













