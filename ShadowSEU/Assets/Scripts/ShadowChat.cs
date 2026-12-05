using System;
using System.Collections.Generic;
using System.Threading;
using System.Text.RegularExpressions;
using UnityEngine;

namespace ShadowSEU
{
    public sealed class ShadowChat : MonoBehaviour
    {
        private const string InputName="ShadowMessage";
        private readonly List<ShadowTurn> history=new List<ShadowTurn>();
        private readonly List<string> pages=new List<string>();
        private readonly CancellationTokenSource lifetime=new CancellationTokenSource();
        private IShadowDialogue dialogue;
        private ShadowCompanion companion;
        private CampusVisits visits;
        private Camera orderCamera;
        private Ray orderAim;
        private bool awaitingReply,awaitingOrder,verifiedLive,open,showHelp,focusInput,settingsOpen,settingsDirty,orderCaption;
        private string retryMessage,failureMessage;
        private Ray retryAim;
        private static readonly Regex ActionClaim = new Regex(
            @"(?:我(?:这就|马上|现在|会|会先|先|帮你)?(?:去|过去|前往|走到|上去|查看|检查|执行|照办)|我(?:已经|刚才)(?:到达|看过|查看过|完成了)|(?:这就|马上)(?:过去|去看|出发|照办|执行))");
        private string draft="";
        private int page,openedFrame,captionVersion;
        private float captionUntil;
        private Font font;
        private GUIStyle captionStyle,speakerStyle,smallStyle,titleStyle,inputStyle,buttonStyle;
        private Texture2D shade;
        public ShadowWorldContext WorldContext { get; set; }
        public bool BlocksMovement=>open || settingsOpen;
        internal bool DialogueOpen => open;
        public bool FreeLook { private get; set; }
        public string TourHint { private get; set; }
        private string BrainStatus=>dialogue is LocalShadowPreview?"离线示例":awaitingOrder?"影子正在确认指令……":awaitingReply?"影子正在想……":
            failureMessage!=null?"暂未收到回应":verifiedLive?"已收到真实回答":"按 T 与影子交谈";
        public void SetDialogue(IShadowDialogue provider)
        {dialogue=provider;history.Clear();pages.Clear();verifiedLive=false;failureMessage=retryMessage=null;}
        internal void InitializeOrders(ShadowCompanion actor, Camera view, CampusVisits campusVisits)
        {
            companion = actor;
            orderCamera = view;
            visits = campusVisits;
            companion.OrderReport += ShowOrderReport;
        }
        internal void ShowEncounter(string line)
        {
            if (!awaitingReply && pages.Count == 0) ShowReply(line);
        }
        private void Awake()=>font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},20);
        private void OnDestroy()
        {
            if (companion != null) companion.OrderReport -= ShowOrderReport;
            lifetime.Cancel();lifetime.Dispose();if(shade!=null)Destroy(shade);
        }
        private void OnDisable()
        {
            if (open) Input.imeCompositionMode=IMECompositionMode.Auto;
            SaveSettings();
        }
        private void Update()
        {
            if(open&&Input.GetKeyDown(KeyCode.Escape)&&string.IsNullOrEmpty(Input.compositionString))SetOpen(false);
            if (orderCamera != null && (Input.GetKeyDown(KeyCode.F2) || !open && Input.GetKeyDown(KeyCode.N) ||
                settingsOpen && Input.GetKeyDown(KeyCode.Escape)))
                SetSettings(!settingsOpen);
            if(!BlocksMovement)
            {
                if(Input.GetKeyDown(KeyCode.T))SetOpen(true);
                if(Input.GetKeyDown(KeyCode.H))showHelp=!showHelp;
                if(Input.GetKeyDown(KeyCode.Y)&&!awaitingReply&&retryMessage!=null)Ask(retryMessage, retryAim);
                if(orderCamera!=null&&Input.GetKeyDown(KeyCode.X))
                    ShowOrderReport(companion.InspectPoint(orderCamera.ViewportPointToRay(new Vector3(.5f,.5f))));
            }
            if(pages.Count>0&&!open&&Time.unscaledTime>captionUntil)
            {if(page+1<pages.Count){page++;captionUntil=Time.unscaledTime+ReadingTime(pages[page]);}else pages.Clear();}
        }
        private static float ReadingTime(string line)=>Mathf.Max(7,line.Length*.12f);
        private void SetOpen(bool visible)
        {
            if (visible && settingsOpen) SetSettings(false);
            if (visible && orderCamera != null) orderAim = orderCamera.ViewportPointToRay(new Vector3(.5f, .5f));
            open=visible;focusInput=visible;openedFrame=Time.frameCount;
            if(visible)captionUntil=Time.unscaledTime+12;
            Input.imeCompositionMode=visible?IMECompositionMode.On:IMECompositionMode.Auto;
        }
        private void SetSettings(bool visible)
        {
            if (visible && open) SetOpen(false);
            if (!visible) SaveSettings();
            settingsOpen = visible;
        }
        private void SaveSettings()
        {
            if (!settingsDirty || companion == null) return;
            companion.Personality.Save();
            settingsDirty = false;
        }
        private void OnGUI()
        {
            EnsureStyles();captionStyle.fontSize=Screen.width<700?18:23;float margin=Screen.width<700?14:28;
            GUI.Label(new Rect(margin,18,300,30),"影迹 · 东南",titleStyle);
            GUI.Label(new Rect(margin,51,Mathf.Min(420,Screen.width-margin*2),22),BrainStatus,smallStyle);
            var actor=companion!=null?companion:GetComponent<ShadowCompanion>();
            if(actor!=null)GUI.Label(new Rect(margin,75,Mathf.Min(460,Screen.width-margin*2),22),actor.Status,smallStyle);
            if(GUI.Button(new Rect(margin,101,100,26),open?"Esc  返回":"T  交谈",buttonStyle))SetOpen(!open);
            if(GUI.Button(new Rect(margin+112,101,100,26),"H  操作",buttonStyle))showHelp=!showHelp;
            if(orderCamera!=null && GUI.Button(new Rect(margin+224,101,100,26),"F2  性格",buttonStyle))SetSettings(!settingsOpen);
            if(settingsOpen) { DrawSettings(); return; }
            if(orderCamera!=null && !open)
            {
                float centerX=Screen.width*.5f,centerY=Screen.height*.5f;
                var oldColor=GUI.color;
                GUI.color=new Color(0,0,0,.62f);
                GUI.DrawTexture(new Rect(centerX-3,centerY-3,6,6),Texture2D.whiteTexture);
                GUI.color=new Color(.96f,.97f,.88f,.88f);
                GUI.DrawTexture(new Rect(centerX-1,centerY-1,2,2),Texture2D.whiteTexture);
                GUI.color=oldColor;
            }
            if(showHelp)GUI.Label(new Rect(margin,136,Mathf.Min(500,Screen.width-margin*2),130),
                "WASD 移动  ·  空格跳跃  ·  Ctrl 加速\n右键环顾 / 低头  ·  Q / E 调光\nShift 分离 / 收回  ·  X 查看准星位置\nF 进出建筑  ·  M 纪念馆  ·  F2 / N 性格\nL 林荫道  ·  P 喷泉  ·  R 礼堂\nG 南大门  ·  J 中大院鼎区  ·  K 前工院",smallStyle);
            if(TourHint!=null)GUI.Label(new Rect(margin,showHelp?274:136,Mathf.Min(440,Screen.width-margin*2),52),TourHint,smallStyle);
            float width=Mathf.Min(820,Screen.width-margin*2),left=(Screen.width-width)*.5f;
            float inputTop=Screen.height-(Screen.width<700?66:76),bottom=open?inputTop-18:Screen.height-45;
            if(pages.Count>0)
            {
                string line=pages[page];float height=captionStyle.CalcHeight(new GUIContent(line),width-40);
                var rect=new Rect(left,bottom-height-47,width,height+47);
                var old=GUI.color;GUI.color=new Color(1,1,1,open?1:Mathf.Clamp01((captionUntil-Time.unscaledTime)*1.5f));
                GUI.DrawTexture(rect,shade);
                GUI.Label(new Rect(left+20,rect.y+8,width-40,23),!orderCaption&&dialogue is LocalShadowPreview?"影子 · 离线示例":"影子",speakerStyle);
                GUI.Label(new Rect(left+20,rect.y+34,width-40,height+4),line,captionStyle);GUI.color=old;
            }
            else if(awaitingReply||failureMessage!=null)
                GUI.Label(new Rect(left,bottom-34,width,34),awaitingOrder?"影子正在确认指令……":awaitingReply?"影子正在想……":failureMessage+"  [Y 重试]",smallStyle);
            if(!open)return;
            var current=Event.current;
            if(current.type==EventType.KeyDown&&current.keyCode==KeyCode.T&&Time.frameCount==openedFrame)current.Use();
            bool submit=current.type==EventType.KeyDown&&(current.keyCode==KeyCode.Return||current.keyCode==KeyCode.KeypadEnter)&&
                GUI.GetNameOfFocusedControl()==InputName&&string.IsNullOrEmpty(Input.compositionString);
            if(submit)current.Use();
            GUI.DrawTexture(new Rect(left,inputTop,width,42),shade);
            GUI.Label(new Rect(left+12,inputTop+10,30,24),"你",speakerStyle);GUI.SetNextControlName(InputName);
            draft=GUI.TextField(new Rect(left+46,inputTop+7,width-132,30),draft,300,inputStyle);
            Input.compositionCursorPos=new Vector2(left+50,inputTop+38);
            bool enabled=GUI.enabled;GUI.enabled=!string.IsNullOrWhiteSpace(draft);
            if(GUI.Button(new Rect(left+width-78,inputTop+7,66,30),"发送 ↵",buttonStyle))submit=true;GUI.enabled=enabled;
            GUI.Label(new Rect(left,inputTop+45,width,22),awaitingReply?"等待聊天回复时仍可发行动指令 · Esc 收起":
                orderCamera!=null?"试试“去舞台上看看”或“原地等我”  ·  Enter 发送  ·  Esc 收起":"Enter 发送  ·  Esc 收起输入",smallStyle);
            if(submit)SubmitDraft();
            if(focusInput&&current.type==EventType.Repaint){GUI.FocusControl(InputName);focusInput=false;}
        }
        private void DrawSettings()
        {
            float width = Mathf.Min(446, Screen.width - 28);
            float x = (Screen.width - width) * .5f;
            float y = Mathf.Max(135, (Screen.height - 250) * .45f);
            GUI.DrawTexture(new Rect(x, y, width, 244), shade);
            GUI.Label(new Rect(x+20,y+16,width-40,32),"影子的性格",titleStyle);
            ShadowPersonality personality = companion.Personality;
            int caution = DrawWeight(x,y+65,width,"胆小",personality.Caution,"在暗处会先确认脚下，走得更慢。");
            int curiosity = DrawWeight(x,y+114,width,"好奇",personality.Curiosity,"到达后观察得更久，视线扫得更广。");
            int rebellion = DrawWeight(x,y+163,width,"叛逆",personality.Rebellion,"更愿意自己找路，跟随时会站得稍远。");
            if (GUI.Button(new Rect(x+18,y+211,101,24), "恢复默认", buttonStyle))
            {
                caution = ShadowPersonality.Default.Caution;
                curiosity = ShadowPersonality.Default.Curiosity;
                rebellion = ShadowPersonality.Default.Rebellion;
            }
            if (caution != personality.Caution || curiosity != personality.Curiosity || rebellion != personality.Rebellion)
            {
                companion.Personality = new ShadowPersonality(caution, curiosity, rebellion);
                settingsDirty = true;
            }
            if (GUI.Button(new Rect(x+width-118,y+211,100,24), "完成", buttonStyle)) SetSettings(false);
        }
        private int DrawWeight(float x, float y, float width, string label, int value, string help)
        {
            GUI.Label(new Rect(x+20,y,width-40,20), label, speakerStyle);
            int adjusted = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(x+74,y+4,width-139,18), value, 0, 100));
            GUI.Label(new Rect(x+width-57,y,38,20), adjusted.ToString(), speakerStyle);
            GUI.Label(new Rect(x+20,y+20,width-40,19), help, smallStyle);
            return adjusted;
        }
        private void EnsureStyles()
        {
            if(captionStyle!=null)return;
            captionStyle=new GUIStyle(GUI.skin.label){font=font,fontSize=Screen.width<700?18:23,wordWrap=true,richText=false,
                normal={textColor=new Color(.97f,.97f,.94f)},padding=new RectOffset(0,0,0,0)};
            speakerStyle=new GUIStyle(captionStyle){fontSize=16,fontStyle=FontStyle.Bold,normal={textColor=new Color(.78f,.84f,.70f)}};
            smallStyle=new GUIStyle(captionStyle){fontSize=14,normal={textColor=new Color(.87f,.89f,.86f)}};
            titleStyle=new GUIStyle(captionStyle){fontSize=23,fontStyle=FontStyle.Bold};
            inputStyle=new GUIStyle(GUI.skin.textField){font=font,fontSize=18,normal={textColor=Color.white}};
            buttonStyle=new GUIStyle(GUI.skin.button){font=font,fontSize=14};
            shade=new Texture2D(1,1);shade.SetPixel(0,0,new Color(.035f,.045f,.05f,.76f));shade.Apply();
        }
        private void SubmitDraft()
        {
            if (string.IsNullOrWhiteSpace(draft)) return;
            string message = draft.Trim();
            string orderReply = null;
            bool likelyOrder = orderCamera != null && ShadowOrders.MightBeOrder(message);
            bool interpret = likelyOrder && dialogue is IShadowOrderInterpreter;
            bool handled = orderCamera != null && ShadowOrders.TryExecute(message, companion, orderAim, out orderReply, visits, !interpret);
            if (!handled && likelyOrder && !interpret)
            {
                orderReply = ShadowOrders.UnknownTarget(visits);
                handled = true;
            }
            if (!handled && awaitingReply) return;
            draft = "";
            SetOpen(false);
            if (handled)
            {
                if (!awaitingReply) failureMessage = retryMessage = null;
                ShowOrderReport(orderReply);
            }
            else
            {
                pages.Clear();
                Ask(message, orderAim);
            }
        }
        private void ShowOrderReport(string reply)
        {
            ShowReply(reply);
            orderCaption = true;
        }
        private void ShowReply(string reply)
        {
            captionVersion++;
            orderCaption = false;
            pages.Clear();page=0;
            // Keep long replies in subtitle-sized pages rather than covering the scene.
            while(reply.Length>0)
            {
                int take=Math.Min(72,reply.Length);
                if(take<reply.Length)for(int i=take-1;i>=36;i--)if("。！？；，.!?; ".IndexOf(reply[i])>=0){take=i+1;break;}
                pages.Add(reply.Substring(0,take).Trim());reply=reply.Substring(take).TrimStart();
            }
            if(pages.Count>0)captionUntil=Time.unscaledTime+ReadingTime(pages[0]);
        }
        private async void Ask(string message, Ray aim)
        {
            var interpreter = dialogue as IShadowOrderInterpreter;
            bool interpret = interpreter != null && orderCamera != null && ShadowOrders.MightBeOrder(message);
            awaitingReply=true;awaitingOrder=interpret;failureMessage=null;retryMessage=message;retryAim=aim;var token=lifetime.Token;
            int previousCaption = captionVersion;
            int previousOrder = companion?.OrderRevision ?? 0;
            try
            {
                if(dialogue is DeepSeekShadowDialogue live)
                {
                    var current = WorldContext;
                    if (companion != null && current != null)
                    {
                        current.caution = companion.Personality.Caution;
                        current.curiosity = companion.Personality.Curiosity;
                        current.rebellion = companion.Personality.Rebellion;
                        current.companion_state = companion.DialogueState;
                        current.cautious = current.caution * .01f;
                        current.curious = current.curiosity * .01f;
                        current.rebellious = current.rebellion * .01f;
                        current.order = current.companion_state > 1 ? companion.Status : null;
                    }
                    live.WorldContext=current;
                }
                else if (dialogue is LocalShadowPreview preview && companion != null)
                    preview.Personality = companion.Personality;
                if (interpret)
                {
                    string command = await interpreter.InterpretOrderAsync(message, token);
                    if (token.IsCancellationRequested) return;
                    retryMessage = null;
                    verifiedLive = dialogue is DeepSeekShadowDialogue;
                    if (companion.OrderRevision != previousOrder) return;
                    ShowOrderReport(ShadowOrders.TryExecuteProposal(command, companion, aim, visits, out string result)
                        ? result : "这条指令还没执行。我可以去查看、前往等候、原地等待或回来。" + ShadowOrders.UnknownTarget(visits));
                    return;
                }
                string reply=await dialogue.ReplyAsync(message,history.ToArray(),token);
                if(token.IsCancellationRequested)return;
                if(string.IsNullOrWhiteSpace(reply)){failureMessage="没有收到有效回答，可以重试。";return;}
                verifiedLive=dialogue is DeepSeekShadowDialogue;retryMessage=null;
                if (ActionClaim.IsMatch(reply)) reply = "你可以告诉我要去的地点或要我做的动作。";
                if (captionVersion == previousCaption) ShowReply(reply);
                history.Add(new ShadowTurn(message,reply));if(history.Count>6)history.RemoveAt(0);
            }
            catch(ShadowDialogueException error){if(!token.IsCancellationRequested)failureMessage=(interpret?"指令还没执行。":"")+error.Message;}
            catch(Exception){if(!token.IsCancellationRequested)failureMessage=interpret?"指令还没执行，可以重试。":"影子暂时无法回答，可以重试。";}
            finally{awaitingReply=awaitingOrder=false;}
        }
    }
}
