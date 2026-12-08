using UnityEngine;

namespace Echoes
{
    public sealed partial class EchoesView
    {
        private static readonly Color Mint = new Color(.46f,.95f,.79f);
        private static readonly Color Iris = new Color(.76f,.58f,1);
        private static readonly Color InkGlass = new Color(.018f,.037f,.059f,.78f);

        private void DrawForestHud(Journey j)
        {
            if (j.Phase == Stage.ForestTransition || j.Phase == Stage.ForestDoor || j.Phase == Stage.ForestFalling) return;
            PrepareInterface();
            Paint(new Rect(997, 79, 254, 130), InkGlass);
            LocaleGui.Label(new Rect(1013, 88, 220, 26), $"随行萤火  {j.ForestLights}", body);
            if (j.Phase == Stage.ForestPlanting)
                LocaleGui.Label(new Rect(1013, 118, 220, 26), $"种下根光  {j.Plants}/{j.ForestPlantsRequired}", body);
            if (!j.ForestMazeWalkArea)
            {
                float x = Mathf.Lerp(1025, 1222, (j.ForestLane + 1) * .5f);
                Paint(new Rect(1025,160,197,3),new Color(.33f,.49f,.44f,.75f));
                Orb(x,162,15,Amber,.83f);
                GUI.Label(new Rect(1017,172,86,24), EchoesLocale.T("← 向左", "← Left"), body);
                GUI.Label(new Rect(1153,172,86,24), EchoesLocale.T("向右 →", "Right →"), body);
            }
            if (j.ForestPlantCharge > 0)
                Paint(new Rect(1014, 198, 218 * Mathf.Clamp01(j.ForestPlantCharge), 3), Amber);
        }

        private void DrawChapterFeedback(Journey j)
        {
            PrepareInterface();
            switch (j.Phase)
            {
                case Stage.Tutorial:
                    DrawPractice(j);
                    break;
                case Stage.ForestRoute:
                case Stage.ForestPlant:
                case Stage.ForestWind:
                case Stage.ForestCrossing:
                    DrawForestClues(j);
                    break;
                case Stage.RuinGather:
                case Stage.RuinVoice:
                case Stage.RuinRelease:
                case Stage.RuinMisread:
                case Stage.RuinRepair:
                case Stage.RuinSide:
                case Stage.RuinCrossing:
                    DrawRuinClues(j);
                    break;
            }
        }

        private void DrawPractice(Journey j)
        {
            var guide = PracticeGuide(j);
            float opacity = j.PracticeStep == PracticeAction.Spin && j.PracticeActionComplete
                ? 1-OpeningStoryboard.Ease(.16f,Journey.PracticeOutro,j.PracticeCompletionAge) : 1;
            Color Fade(Color tint)
            {
                tint.a *= opacity;
                return tint;
            }
            // A soft shade improves contrast without covering the road or the character.
            Paint(new Rect(-316,-131,1280,395),Fade(new Color(.018f,.043f,.039f,.80f)),glow);
            string step = EchoesLocale.T($"动作 {j.Lesson + 1}/{Journey.PracticeActionCount}  ·  ",
                $"Action {j.Lesson + 1}/{Journey.PracticeActionCount}  ·  ");
            DrawStageText(new Rect(40,24,765,41),step+guide.Title,stageTitle,Fade(Color.white));
            DrawStageText(new Rect(40,67,820,54),guide.Instruction,stageBody,Fade(j.PracticeActionComplete ? Mint : Color.white));
            for (int i = 0; i < Journey.PracticeActionCount; i++)
            {
                float x = 40+i*47;
                float fill = i < j.Lesson ? 1 : i == j.Lesson ? j.Progress : 0;
                Paint(new Rect(x,132,41,4),Fade(new Color(.82f,.92f,.79f,i==j.Lesson?.40f:.22f)));
                if(fill>0) Paint(new Rect(x,132,41*fill,4),Fade(i==j.Lesson && !j.PracticeActionComplete ? Amber : Mint));
            }
            string volume=EchoesLocale.T("声音能量","Voice energy")+$" {j.PoseVoice:P0}";
            if (!j.PracticeActionComplete)
            {
                string target = j.PracticeStep switch
                {
                    PracticeAction.SoftVoice => $"{Journey.PracticeSoftVoiceMin:P0}–{Journey.PracticeSoftVoiceMax:P0}",
                    PracticeAction.StrongVoice or PracticeAction.Spin => $"≥ {Journey.SpinVoice:P0}",
                    _ => ""
                };
                if (target.Length>0) volume += EchoesLocale.T("   目标 ","   Target ") + target;
            }
            DrawStageText(new Rect(382,119,420,29),volume,stageBody,Fade(Color.white));
        }

        internal static (string Title, string Instruction) PracticeGuide(Journey j)
        {
            string T(string zh,string en) => EchoesLocale.T(zh,en);
            string relaunch=T("如果已经落地，先握拳，再张手起跳。","If you have landed, make a fist and open your hand to take off again.");
            (string Title, string Instruction) guide = j.PracticeStep switch
            {
                PracticeAction.Jump => (T("起跳向前","Take off"),
                    T("先张开手掌，握拳片刻，再张手起跳。","Show an open palm, make a fist briefly, then open your hand to take off.")),
                PracticeAction.Glide => (T("滑翔","Glide"),
                    T("保持张手，等精灵展开双臂滑翔。","Keep your palm open as the spirit spreads their arms and glides down.") + "\n" + relaunch),
                PracticeAction.SoftVoice => (T("轻声","Use a soft voice"),
                    T("在空中保持张手，轻声哼唱约半秒。","Keep your palm open in the air and hum softly for half a second.") + "\n" + relaunch),
                PracticeAction.StrongVoice => (T("发声加速","Speed up"),
                    T("在空中保持张手，把哼唱声提高到舒适的音量。","Keep your palm open in the air and hum a little louder to fly faster.") + "\n" + relaunch),
                PracticeAction.Left => (T("向左移动","Move left"),
                    j.ForestLane < -.96f
                        ? T("先触碰右侧感应区，回到路中再试。","Touch the right sensor to move back toward the center, then try again.")
                        : T("持续触碰左侧感应区，向左移动。","Keep touching the left sensor to move left.")),
                PracticeAction.Right => (T("向右移动","Move right"),
                    j.ForestLane > .96f
                        ? T("先触碰左侧感应区，回到路中再试。","Touch the left sensor to move back toward the center, then try again.")
                        : T("持续触碰右侧感应区，向右移动。","Keep touching the right sensor to move right.")),
                _ => (T("旋转一圈","Make a full turn"),
                    T("持续哼唱并握拳蓄光。蓄好后保持哼唱，张开手掌。","Hum steadily and hold a fist. Once charged, open your hand while humming."))
            };
            if (j.PracticeActionComplete)
                return (guide.Title,T("动作完成","Action complete"));
            if (j.PracticeIsTurning)
                return (guide.Title,T("正在旋转。等精灵转完一整圈。","Turning. Watch the spirit complete the full circle."));
            if (j.PracticeTurnReady)
                return (guide.Title,T("光已蓄好。保持哼唱，张开手掌。","Charged. Keep humming and open your palm."));
            if (j.Started && j.Gesture == Hand.Missing && j.PracticeStep != PracticeAction.Left && j.PracticeStep != PracticeAction.Right)
                return (guide.Title,T("请把手放回画面，张开手后继续。","Bring your hand back into view and open your palm to continue."));
            return guide;
        }

        private void DrawForestClues(Journey j)
        {
            for (int i=0;i<2;i++)
            {
                float x=i==0?400:884;
                float y=541-i*44;
                bool planted=j.Plants>i;
                float pending=j.Phase==Stage.ForestPlant && i==j.Plants?j.Progress:0;
                Knot(x,y,Amber,planted?1:pending,0);
                if (!planted) continue;
                Vector2 from=new Vector2(x,y+7);
                Vector2 to =new Vector2(i==0?511:770,579-i*13);
                Stroke(from,Vector2.Lerp(from,to,.52f)+new Vector2(6,-12),5,Amber,.54f,glow);
                Stroke(Vector2.Lerp(from,to,.52f)+new Vector2(6,-12),to,4,Amber,.69f,glow);
            }
            if (j.Phase==Stage.ForestPlant)
                Meter(new Rect(484,600,312,5),j.Progress,Amber,"把光种在根边");
            if (j.Phase==Stage.ForestCrossing)
                Meter(new Rect(484,600,312,5),j.Progress,Amber,"穿过光桥");
            if (j.Phase!=Stage.ForestWind) return;
            float warning=j.GustWarning;
            if (warning>.01f)
            {
                float blink=Mathf.Pow(Mathf.Max(0,Mathf.Sin(warning*4*Mathf.PI)),.62f);
                Vector2 flash=new Vector2(Mathf.Lerp(1110,708,warning),221+warning*111);
                DrawFirefly(flash,j.PoseTime,true,1.15f,.52f+.40f*blink);
                for (int i=0;i<5;i++)
                {
                    Vector2 a=new Vector2(927+i*39-warning*149, 290+i*23);
                    Stroke(a,a+new Vector2(-87,20),4,Scarlet,(.24f+.15f*blink)*warning,glow);
                }
            }
            Meter(new Rect(484,600,312,5),j.Progress,warning>.10f?Scarlet:Mint,"风廊");
        }

        private void DrawRuinClues(Journey j)
        {
            if (j.Phase==Stage.RuinMisread || j.Phase==Stage.RuinRepair)
            {
                DrawHandEcho(new Vector2(385,345),true,Mint);
                DrawHandEcho(new Vector2(895,345),false,Scarlet);
                LocaleGui.Label(new Rect(310,419,180,32),"你做的 · 张手",body);
                LocaleGui.Label(new Rect(820,419,206,32),"门记成 · 握拳",body);
                if (j.Phase==Stage.RuinRepair)
                    Meter(new Rect(480,592,320,6),j.Progress,Mint,"安静片刻");
                return;
            }

            if (j.Phase==Stage.RuinSide)
            {
                for (int i=0;i<3;i++)
                    Knot(485+155*i,408+Mathf.Sin(i*Mathf.PI*.5f)*21,i==1?Iris:Mint,
                        i<j.ReflectionIndex?1:0,i==j.ReflectionIndex?.81f:0);
                BeatMeter(j,j.Beat,j.TimingWindow,Iris);
                return;
            }

            if (j.Phase==Stage.RuinRelease) BeatMeter(j,j.Beat,j.TimingWindow,j.FastEcho?Iris:Mint);
            else if (j.Phase==Stage.RuinVoice) BeatMeter(j,1.28f,.90f,Amber,2.28f);
            else if (j.Phase==Stage.RuinGather)
                Meter(new Rect(470,574,340,6),j.Progress,Amber,"把光握稳");
            else if (j.Phase==Stage.RuinCrossing)
                Meter(new Rect(470,586,340,6),j.Progress,Mint,"石板正在对齐");
        }

        private void DrawHandEcho(Vector2 center,bool open,Color color)
        {
            SoftLight(center.x,center.y,92,color,.26f);
            Vector2 palm=center+new Vector2(0,22);
            for (int f=0;f<5;f++)
            {
                float offset=f-2;
                Vector2 basis=palm+new Vector2(offset*13,-13-Mathf.Sin(f*.61f)*12);
                Vector2 bent=basis+new Vector2(offset*3,-(open?26:10));
                Vector2 tip=bent+new Vector2(offset*(open?9:1),-(open?35-Mathf.Abs(offset)*5:-4));
                Stroke(basis,bent,9,color,.81f,glow);
                Stroke(bent,tip,8,color,.73f,glow);
                SoftLight(tip.x,tip.y,8,color,.56f);
            }
            Paint(new Rect(palm.x-36,palm.y-29,72,62),Opacity(color,.61f),glow);
            Stroke(palm,palm+new Vector2(-9,39),19,color,.56f,glow);
        }

        private void BeatMeter(Journey j,float beat,float room,Color tint,float window=0)
        {
            float duration=window>0?window:beat+room+.53f;
            Rect outer=new Rect(407,552,466,50);
            Rect bar=new Rect(423,578,434,6);
            Paint(outer,InkGlass);
            string caption=j.Phase==Stage.RuinVoice?"琥珀音窗亮起时发声":j.Phase==Stage.RuinSide?"光碰到缺口时张手":"回声抵达亮区时张手";
            LocaleGui.Label(new Rect(422,553,422,27),caption,body);
            Paint(bar,new Color(.70f,.88f,.90f,.23f));
            float low=Mathf.Clamp01((beat-room)/duration);
            float high=Mathf.Clamp01((beat+room)/duration);
            Paint(new Rect(bar.x+low*bar.width,bar.y-4,(high-low)*bar.width,14),Opacity(tint,.64f));
            SoftLight(bar.x+Mathf.Clamp01(j.Age/duration)*bar.width,bar.center.y,11,tint,.9f);
            Paint(new Rect(bar.x+Mathf.Clamp01(j.Age/duration)*bar.width-1.5f,bar.y-5,3,17),Color.white);
        }

        private void Knot(float x,float y,Color tint,float fill,float emphasis)
        {
            SoftLight(x,y,18+fill*15,tint,.28f+.38f*fill+emphasis);
            Ripple(x,y,13+fill*3,tint,.41f+.46f*fill);
            if (fill>.02f) Orb(x,y,5+5*fill,tint,.74f);
        }

        private void DottedPath(Vector2 a,Vector2 b,Color tint,float strength)
        {
            for(int i=1;i<=13;i++)
            {
                var point=Vector2.Lerp(a,b,i/14f)+new Vector2(0,-11*Mathf.Sin(i*Mathf.PI/14));
                SoftLight(point.x,point.y,3.8f,tint,strength*.72f);
            }
        }

        private void Meter(Rect bar,float fill,Color tint,string label)
        {
            Paint(new Rect(bar.x-10,bar.y-28,bar.width+20,bar.height+38),InkGlass);
            Paint(bar,new Color(.71f,.88f,.90f,.22f));
            Paint(new Rect(bar.x,bar.y,bar.width*Mathf.Clamp01(fill),bar.height),Opacity(tint,.88f));
            LocaleGui.Label(new Rect(bar.x,bar.y-25,bar.width,24),label,body);
        }
    }
}
