using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echoes
{
    public sealed partial class EchoesView : IDisposable
    {
        private const float Width = 1280, Height = 720, CenterX = 640;
        private readonly Texture2D far, arches, flowers, ruins, stars, glow, ring;
        private readonly SpiritRig spirit;
        private EchoesWorld world;
        private readonly List<Vector3> traces = new List<Vector3>(140);
        private readonly List<Vector4> flightTrace = new List<Vector4>(70);
        private float flightAt = float.NegativeInfinity;
        private int trailScene = -1;
        private readonly AtmosphereMotion atmosphere = new AtmosphereMotion();
        private readonly Color[] palette = {
            new Color(1f, .76f, .38f), new Color(.58f, .78f, 1f), new Color(.84f, .74f, 1f)
        };
        private float traceAt, lastDistance, lastJourneyDistance;
        private float lastTime;
        private float verticalPan;
        private int lastChapter = -1;
        private GUIStyle title, body, button, stageTitle, stageBody;
        private Font interfaceFont;
        private static bool projectionColors;
        public int TimeOfDay { get; set; }
        public float ScrollSpeed { get; set; } = 1;
        public const float MinimumStageScale = .50f;
        private float stageScale = 1;
        public float StageScale
        {
            get => stageScale;
            set => stageScale = float.IsNaN(value) ? 1 : Mathf.Clamp(value, MinimumStageScale, 1);
        }
        private float screenBrightness = ProjectionLighting.DefaultValue, projectionFalloff = ProjectionLighting.DefaultValue;
        private float backgroundBrightness = ProjectionLighting.DefaultValue;
        private float forestSpiderBrightness = ProjectionLighting.DefaultValue;
        private float forestMawBrightness = ProjectionLighting.DefaultValue;
        public float ScreenBrightness
        {
            get => screenBrightness;
            set => screenBrightness = ProjectionLighting.ClampBrightness(value);
        }
        public float BackgroundBrightness
        {
            get => backgroundBrightness;
            set => backgroundBrightness = ProjectionLighting.ClampLayerBrightness(value);
        }
        public float ForestSpiderBrightness
        {
            get => forestSpiderBrightness;
            set => forestSpiderBrightness = ProjectionLighting.ClampLayerBrightness(value);
        }
        public float ForestMawBrightness
        {
            get => forestMawBrightness;
            set => forestMawBrightness = ProjectionLighting.ClampLayerBrightness(value);
        }
        public float ProjectionFalloff
        {
            get => projectionFalloff;
            set => projectionFalloff = ProjectionLighting.ClampFalloff(value);
        }
        public bool ProjectionGradient { get; set; } = true;
        internal float ProjectionCoreRadius => ProjectionLighting.CoreRadius(world?.ActorBody ?? 162);
        private static readonly Color[] Sky = {
            new Color32(35,26,46,255), new Color32(18,33,62,255),
            new Color32(8,14,37,255), new Color32(70,40,52,255)
        };
        private static readonly float[] Tint = { .12f, .16f, .23f, .10f };
        public EchoesView()
        {
            far = Load("chapter1-1");
            arches = Load("chapter1-0");
            flowers = Load("chapter1-2");
            ruins = Load("chapter2-0");
            stars = Load("chapter3-0");
            spirit = new SpiritRig(Load("forest-sylph-long-dress"));
            glow = MakeMask(false);
            ring = MakeMask(true);
            openingVignette = MakeVignette();
            grassBlade = MakeBlade();
            PreparePlates();
        }

        private static Texture2D Load(string name) => Resources.Load<Texture2D>("OriginalArt/" + name);

        private static Texture2D MakeMask(bool outline)
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            var colors = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = new Vector2(x - (size - 1) * .5f, y - (size - 1) * .5f).magnitude / (size * .5f);
                float alpha = outline ? Mathf.Clamp01(1 - Mathf.Abs(distance - .83f) * 34) :
                    Mathf.Pow(Mathf.Clamp01(1 - distance), 2.3f);
                colors[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
            }
            texture.SetPixels32(colors);
            texture.Apply(false, true);
            return texture;
        }

        private static Color Opacity(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private Color BackgroundTint(Color color) => new Color(
            color.r * BackgroundBrightness, color.g * BackgroundBrightness, color.b * BackgroundBrightness, color.a);

        private static void Paint(Rect rect, Color color, Texture texture = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (projectionColors)
            {
                float maximum = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
                if (maximum > .10f)
                {
                    float middle = Vector3.Dot(new Vector3(color.r,color.g,color.b),new Vector3(.2126f,.7152f,.0722f));
                    color.r = Mathf.Clamp01((middle + (color.r-middle)*1.27f)*1.32f);
                    color.g = Mathf.Clamp01((middle + (color.g-middle)*1.27f)*1.32f);
                    color.b = Mathf.Clamp01((middle + (color.b-middle)*1.27f)*1.32f);
                    color.a = Mathf.Min(1,color.a*1.28f);
                }
            }
            GUI.color = color;
            GUI.DrawTexture(rect, texture == null ? Texture2D.whiteTexture : texture);
            GUI.color = Color.white;
        }

        private static Matrix4x4 BeginFrame(Rect viewport)
        {
            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Min(viewport.width / Width, viewport.height / Height);
            GUI.matrix = previous * Matrix4x4.TRS(new Vector3(viewport.x + (viewport.width - Width * scale) / 2,
                viewport.y + (viewport.height - Height * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            GUI.BeginGroup(new Rect(0, 0, Width, Height));
            return previous;
        }

        private static void EndFrame(Matrix4x4 previous)
        {
            GUI.EndGroup();
            GUI.matrix = previous;
        }

        private static Rect ScreenViewport => new Rect(0, 0, Screen.width, Screen.height);

        internal Rect StageViewport
        {
            get
            {
                Rect screen = ScreenViewport;
                Vector2 size = screen.size * stageScale;
                return new Rect(screen.center - size * .5f, size);
            }
        }

        public void Advance(Journey journey)
        {
            if (journey.World != lastChapter || journey.Time < lastTime)
            {
                traces.Clear();
                atmosphere.Reset();
                lastTime = journey.Time;
                lastDistance = 0;
                lastJourneyDistance = journey.Distance;
                traceAt = 0;
                lastChapter = journey.World;
                verticalPan = 0;
            }
            float dt = journey.Time - lastTime;
            atmosphere.Step(dt, journey.Gesture, journey.Voice, journey.Started, ScrollSpeed);
            lastDistance += (journey.Distance - lastJourneyDistance) * ScrollSpeed * .042f;
            lastJourneyDistance = journey.Distance;
            lastTime = journey.Time;
            verticalPan = Mathf.Lerp(verticalPan, Mathf.Lerp(-.085f, .10f, journey.Flight.Height),
                1 - Mathf.Exp(-Mathf.Max(0, dt) * 3));
            if (journey.Time - traceAt < .05f) return;
            traceAt = journey.Time;
            traces.Add(new Vector3(lastDistance, CharacterY(journey.Flight.Height), journey.Voice));
            if (traces.Count > 120) traces.RemoveAt(0);
        }

        private static float CharacterY(float altitude) => Height * EchoesWorld.CentrePerformer(new Vector2(.5f,SpiritFlight.ScreenY(altitude))).y;

        private float ProjectionOverlayGain => ProjectionGradient ?
            ProjectionLighting.CenterGain(ProjectionFalloff) / ProjectionLighting.DefaultCenterGain : 1;

        public void DrawStage(Journey journey, SpiritFrame frame, bool splitProjection, bool previewWorld = false)
        {
            if (Event.current.type != EventType.Repaint && !journey.StarFinaleActive) return;
            Matrix4x4 matrix = BeginFrame(StageViewport);
            if (journey.StarFinaleActive)
            {
                DrawStarFinale(journey, splitProjection);
                EndFrame(matrix);
                return;
            }
            if (journey.IsOpening)
            {
                if (world != null && world.Ready) DrawSpatialOpening(frame, splitProjection);
                else DrawOpening(frame, splitProjection);
                DrawOpeningTitle(frame.openingTime);
                EndFrame(matrix);
                return;
            }
            var color = palette[journey.Chapter];
            bool spatial = world != null && world.Ready;
            if (spatial) Paint(new Rect(0,0,Width,Height),Color.white,world.Texture);
            else DrawLegacyBackground(journey, frame, color);
            if (journey.InStars)
            {
                DrawStarStage(journey, frame, spatial, splitProjection, previewWorld);
                EndFrame(matrix);
                return;
            }
            if (!frame.forest && !frame.ruins) DrawChapterFeedback(journey);
            if (splitProjection && !spatial)
                Paint(new Rect(100, -100, 1080, 940), new Color(0, 0, 0, .35f), glow);
            float overlayGain = spatial ? ProjectionOverlayGain : 1;
            float strength = (splitProjection ? .38f : .87f) * overlayGain;
            var center = spatial ? Vector2.Scale(world.ActorScreen,new Vector2(Width,Height)) : new Vector2(CenterX, CharacterY(frame.altitude));
            var origin = new Vector2(CenterX, CharacterY(frame.releaseAltitude));
            float actorSize = 162;
            if ((frame.forest || frame.ruins || journey.InPractice) && spatial)
            {
                origin = center + Vector2.up * Mathf.Clamp(frame.altitude - frame.releaseAltitude, -.7f, .7f) * 92;
                actorSize = world.ActorBody;
                strength *= frame.forestDescent < 0 && frame.ruinTransfer < 0 ? .62f : .34f;
            }
            else
            {
                DrawTrace(journey, color, (splitProjection ? .20f : .72f) * overlayGain);
                DrawFlightTrail(frame, color, strength, 1, new Rect(0, 0, Width, Height));
                if (overlayGain > 0) DrawActiveFirefly(journey, splitProjection, overlayGain);
            }
            DrawCharacter(frame, center, origin, actorSize, false, 0, 1, !splitProjection && !spatial, strength);
            if (frame.forest)
                DrawForestSwarm(frame, center, actorSize, false, 0, (splitProjection ? .33f : .94f) * overlayGain, !spatial);
            else if (!frame.ruins && !journey.InPractice)
                DrawLiveHandoff(frame, center, actorSize, false, 0, 1, (splitProjection ? .24f : 1) * overlayGain);
            if (frame.forest)
            {
                if (spatial && journey.ForestMazeGuideActive) DrawMazeGuide(journey);
                DrawForestHud(journey);
            }
            if (frame.ruins) DrawRuinHud(journey);
            EndFrame(matrix);
        }

        private void DrawLegacyBackground(Journey journey, SpiritFrame frame, Color color)
        {
            float distance = lastDistance + atmosphere.Drift;
            Paint(new Rect(0, 0, Width, Height), BackgroundTint(new Color(.025f, .045f, .08f)));
            if (journey.Chapter == 0)
            {
                Tiles(far, distance, .20f, 1.55f, -.26f + verticalPan * .35f, 1);
                Tiles(arches, distance, .48f, 1.42f, -.19f + verticalPan * .60f, .86f);
                Tiles(flowers, distance, .90f, 1.37f, -.14f + verticalPan, .91f);
            }
            else Tiles(journey.Chapter == 1 ? ruins : stars, distance, .60f, 1.48f, -.22f + verticalPan, 1);
            float period = TimeOfDay > 0 ? TimeOfDay - 1 : Mathf.Clamp01(journey.Time / 90) * 3;
            int index = Mathf.Min(2, Mathf.FloorToInt(period));
            float mix = Mathf.SmoothStep(0, 1, period - index);
            Paint(new Rect(0, 0, Width, Height), BackgroundTint(Opacity(Color.Lerp(Sky[index], Sky[index + 1], mix),
                Mathf.Lerp(Tint[index], Tint[index + 1], mix))));
            Paint(new Rect(0, 0, Width, Height), BackgroundTint(new Color(.012f, .039f, .094f, .33f * (1 - atmosphere.Wake))));
            color = BackgroundTint(color);
            Paint(new Rect(-300, -30, 1200, 980), Opacity(color, .04f + atmosphere.Wake * .28f), glow);
            Paint(new Rect(540, -330, 1040, 1060), Opacity(color, atmosphere.Wake * .22f + atmosphere.Energy * .15f), glow);
            for (int i = 0; i < 27; i++)
            {
                float x = Mathf.Repeat(i * 157.7f - distance * Height * (.2f + i % 3 * .15f), Width);
                float y = Mathf.Repeat(i * 91.3f + Mathf.Sin(journey.Time * .6f + i) * (13 + atmosphere.Energy * 15), Height);
                float alpha = (.12f + atmosphere.Wake * .49f) * (.48f + .52f * Mathf.Pow(Mathf.Sin(i + journey.Time * .7f), 2));
                Orb(x, y, 4 + i % 3 + atmosphere.Wake * 2, Color.Lerp(color, BackgroundTint(new Color(.64f, .77f, .83f)), .72f),
                    alpha * .58f);
            }
            if (journey.EnteredFromOpening && frame.motionTime < 2.4f)
                DrawOpeningArrival(1 - OpeningStoryboard.Ease(.15f, 2.4f, frame.motionTime));
        }

        private void Tiles(Texture2D texture, float distance, float speed, float zoom, float y, float opacity)
        {
            if (texture == null || Event.current.type != EventType.Repaint) return;
            float height = Height * zoom;
            float width = height * texture.width / texture.height;
            float offset = distance * Height * speed + width * .22f;
            int start = Mathf.FloorToInt(offset / width);
            GUI.color = BackgroundTint(Opacity(Color.white,opacity));
            for (int i = start; i * width - offset < Width; i++)
            {
                Rect uv = i % 2 == 0 ? new Rect(.0006f, 0, .9988f, 1) : new Rect(.9994f, 0, -.9988f, 1);
                GUI.DrawTextureWithTexCoords(new Rect(i * width - offset - .96f, y * Height, width + 1.92f, height),
                    texture, uv, true);
            }
            GUI.color = Color.white;
        }

        private void DrawTrace(Journey journey, Color color, float strength)
        {
            for (int i = 0; i < traces.Count; i++)
            {
                var point = traces[i];
                float alpha = (i + 1f) / traces.Count * (.14f + point.z * .5f) * strength;
                float x = CenterX - (lastDistance - point.x) * Width;
                Orb(x, point.y + Mathf.Sin(i * .5f + journey.Time) * 10, 7 + point.z * 20, color, alpha);
            }
        }


        private void Orb(float x, float y, float radius, Color color, float alpha)
        {
            Paint(new Rect(x - radius, y - radius, radius * 2, radius * 2), Opacity(color, alpha), glow);
            if (radius < 45) Paint(new Rect(x - 1, y - 1, 2, 2), Opacity(color, alpha));
        }

        private void Ripple(float x, float y, float radius, Color color, float alpha) =>
            Paint(new Rect(x - radius, y - radius, radius * 2, radius * 2), Opacity(color, alpha), ring);

        public void UpdateSpirit(SpiritFrame frame)
        {
            spirit.Render(frame);
            int scene = frame.openingTime >= 0 ? 4 : frame.forest ? 0 : frame.lesson >= 0 ? 3 : frame.chapter;
            if (scene != trailScene || frame.motionTime < flightAt)
            {
                flightTrace.Clear();
                flightAt = float.NegativeInfinity;
                trailScene = scene;
            }
            if (frame.openingTime >= 0 || frame.motionTime - flightAt < .035f) return;
            flightAt = frame.motionTime;
            float power = frame.forest && !frame.forestAirborne ? 0 :
                Mathf.Clamp01(frame.glide * .78f + Mathf.Abs(frame.verticalSpeed) * .41f);
            flightTrace.Add(new Vector4(frame.altitude, frame.motionTime, power, frame.voice));
            while (flightTrace.Count > 0 && frame.motionTime - flightTrace[0].y > 2.05f)
                flightTrace.RemoveAt(0);
        }

        private static Matrix4x4 RotateAbout(Matrix4x4 parent, Vector2 center, float degrees) =>
            parent * Matrix4x4.Translate(center) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, degrees))
                * Matrix4x4.Translate(-center);

        private void DrawCharacter(SpiritFrame frame, Vector2 center, Vector2 ringOrigin, float size,
            bool mirror, float rotation, float extent,
            bool showPortrait, float effects, float visibility = 1)
        {
            var color = palette[Mathf.Clamp(frame.chapter, 0, 2)];
            Orb(center.x, center.y, (128 + frame.light * 74) * extent, color,
                (.13f + frame.charge * .14f + frame.light * .20f) * effects);
            DrawReleaseRings(frame.releaseAge, center, ringOrigin, extent, color, effects);
            if (frame.closed) Ripple(center.x, center.y, (75 + frame.charge * 27) * extent,
                color, (.20f + frame.charge * .26f) * effects);
            Matrix4x4 before = GUI.matrix;
            if (rotation != 0) GUI.matrix = RotateAbout(before, center, rotation);
            if (spirit.Articulated && frame.openingTime < 0 && frame.chapter != 2)
                DrawGestureTrails(frame.motionTime, center, size, color, mirror, effects);
            if (showPortrait)
            {
                Texture texture = spirit.Texture;
                if (texture == null) Orb(center.x, center.y, 42, color, .65f);
                else
                {
                    float width = size * (spirit.Articulated ? SpiritRig.WidthScale : 2f / 3);
                    float height = size * (spirit.Articulated ? SpiritRig.HeightScale : 1);
                    Color beforeColor = GUI.color;
                    GUI.color = Opacity(beforeColor, visibility * beforeColor.a);
                    GUI.DrawTextureWithTexCoords(new Rect(center.x - width / 2, center.y - height / 2, width, height),
                        texture, mirror ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1), true);
                    GUI.color = beforeColor;
                }
            }
            GUI.matrix = before;
        }

        private void DrawReleaseRings(float age, Vector2 center, Vector2 origin, float extent, Color color, float effects)
        {
            if (age < 0 || age >= 2.2f || effects <= 0) return;
            float progress = age / 2.2f;
            float strength = Mathf.Pow(1 - progress, 1.45f) * effects;
            Vector2 lifted = Vector2.Lerp(origin, center, .62f);
            Ripple(lifted.x, lifted.y, (76 + progress * 230) * extent, color, strength * .56f);
            Ripple(origin.x, origin.y, (124 + progress * 660) * extent, color, strength * .27f);
        }

        private void DrawGestureTrails(float time, Vector2 center, float size, Color color, bool mirror, float strength)
        {
            Vector2 scale = new Vector2(mirror ? -size : size, size);
            for (int anchor = 0; anchor < 4; anchor++)
            {
                var trace = spirit.Trace(anchor);
                Color tint = anchor % 2 == 0 ? color : Color.Lerp(color, new Color(.64f, .87f, .74f), .5f);
                for (int index = 1; index < trace.Count; index++)
                {
                    var point = trace[index];
                    float fade = Mathf.Pow(Mathf.Clamp01(1 - (time - point.Time) / .48f), 1.5f)
                        * point.Energy * strength;
                    if (fade < .015f) continue;
                    Vector2 a = center + Vector2.Scale(trace[index - 1].Position, scale);
                    Vector2 b = center + Vector2.Scale(point.Position, scale);
                    Vector2 direction = b - a;
                    if (direction.sqrMagnitude < .09f) continue;
                    Matrix4x4 previous = GUI.matrix;
                    GUI.matrix = RotateAbout(previous, a, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
                    float thickness = Mathf.Clamp(size / (anchor < 2 ? 92 : 145), .65f, 3.2f);
                    Paint(new Rect(a.x, a.y - thickness / 2, direction.magnitude, thickness),
                        Opacity(tint, fade * .55f));
                    GUI.matrix = previous;
                }
            }
        }

        private static readonly string[] ChapterButtons = { "试玩", "森林", "遗迹", "星海" };
        private readonly int[] screenTouchFrame = { -100, -100 };

        internal bool ScreenTouchHeld(int option) => Input.GetMouseButton(0) && Time.frameCount - screenTouchFrame[option] <= 1;

        private void DrawTouchControl(Rect rect, string text, int option, bool continuous, Action<int> choose)
        {
            if (!continuous)
            {
                if (LocaleGui.Button(rect,text,button)) choose(option);
                return;
            }
            if (!LocaleGui.RepeatButton(rect,text,button)) return;
            if (Time.frameCount - screenTouchFrame[option] > 1) choose(option);
            screenTouchFrame[option] = Time.frameCount;
        }

        public void DrawControls(string heading, string message, string left, string right, float volume,
            Action<int> choose, Action<string> select, Action retry, Action restore, Action pause, bool paused,
            bool characterOnly, bool mazeWalking, bool continuousTouch, bool stars, bool touchAvailable,
            bool ruinEnding, bool ruinSurvey,
            Action toggleSettings, Action<GUIStyle, GUIStyle> settings, bool practice)
        {
            PrepareInterface();
            Matrix4x4 matrix = BeginFrame(StageViewport);
            if (characterOnly && settings == null) { EndFrame(matrix); return; }
            if (settings == null && LocaleGui.Button(new Rect(1065, 27, 186, 36), practice ? "游戏设置" : "游戏设置 · F1", button))
                toggleSettings();
            if (!ruinEnding && !practice)
            {
                Paint(new Rect(26, 22, 689, 100), new Color(.02f, .05f, .09f, .85f));
                DrawStageText(new Rect(44, 30, 630, 40), heading, stageTitle);
                DrawStageText(new Rect(44, 73, 650, 48), message, stageBody);
            }
            Paint(new Rect(26, 650, 1228, 50), new Color(.02f, .05f, .09f, .86f));
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && settings == null && touchAvailable;
            if (!ruinEnding || touchAvailable)
            {
                DrawTouchControl(new Rect(42, 658, 164, 34), left, 0, continuousTouch, choose);
                DrawTouchControl(new Rect(213, 658, 164, 34), right, 1, continuousTouch, choose);
            }
            GUI.enabled = enabled && settings == null;
            if (!practice)
            {
                string hint = ruinEnding && !ruinSurvey ? "" : PlayerActionHint(mazeWalking, stars, ruinSurvey);
                GUI.Label(new Rect(393, 651, 282, 34), hint, body);
                Paint(new Rect(396, 688, 270, 4), new Color(1, 1, 1, .2f));
                Paint(new Rect(396, 688, volume * 270, 4), new Color(.81f, .85f, 1));
            }
            if (LocaleGui.Button(new Rect(687, 658, 76, 34), paused ? "继续" : "暂停", button)) pause();
            if (LocaleGui.Button(new Rect(770, 658, 76, 34), "重试", button)) retry();
            if (LocaleGui.Button(new Rect(853, 658, 76, 34), "恢复", button)) restore();
            for (int i = 0; i < ChapterButtons.Length; i++)
                if (LocaleGui.Button(new Rect(935 + i * 78, 658, 72, 34), ChapterButtons[i], button)) select((i - 1).ToString());
            GUI.enabled = enabled;
            EndFrame(matrix);
            if (settings == null) return;

            matrix = BeginFrame(ScreenViewport);
            string closeSettings = practice ? EchoesLocale.T("关闭设置", "Close settings") : "关闭设置 · F1";
            if (LocaleGui.Button(new Rect(1065, 27, 186, 36), closeSettings, button)) toggleSettings();
            var panel = new Rect(724, 72, 527, 568);
            Paint(panel, new Color(.02f, .05f, .09f, .96f));
            GUI.BeginGroup(panel);
            settings(body, button);
            GUI.EndGroup();
            EndFrame(matrix);
        }

        private static string RuinSurveyActionHint => EchoesLocale.T("触碰两侧转头 · 张手仰视 · 发声俯视",
            "Touch to turn · Palm up · Voice down");

        private static string PlayerActionHint(bool maze, bool stars, bool survey)
        {
            if (survey) return RuinSurveyActionHint;
            if (maze) return EchoesLocale.T("触碰两侧感应区转向 · 张手前进 · 握拳停下",
                "Touch to turn · Palm to walk · Fist to stop");
            if (stars) return EchoesLocale.T("伸出食指引导 · 发声加速", "Point to steer · Hum to speed up");
            return EchoesLocale.T("握拳再张手起飞 · 发声加速", "Open a fist to fly · Hum to speed up");
        }

#if UNITY_EDITOR
        internal void DrawEditorHud(string heading, string message, float voice, bool maze, bool stars, bool ending, bool survey)
        {
            if (ending && !survey) return;
            PrepareInterface();
            Matrix4x4 matrix = BeginFrame(StageViewport);
            if (!ending)
            {
                DrawStageText(new Rect(40, 26, 675, 40), heading, stageTitle);
                DrawStageText(new Rect(40, 68, 790, 54), message, stageBody);
            }
            string energy = EchoesLocale.T("声音能量", "Voice energy") + $" {Mathf.Clamp01(voice):P0}";
            DrawStageText(new Rect(40, ending ? 30 : 123, 880, 29),
                PlayerActionHint(maze, stars, survey) + "  ·  " + energy, stageBody);
            EndFrame(matrix);
        }

        internal void DrawEditorOperator(Rect viewport, ref Vector2 scroll, string left, string right, bool allowTouch,
            bool continuous, Action<int> hold, Action release, Action<int> choose, bool paused, Action pause,
            Action retry, Action restore, Action<string> select, Action skip, Action<GUIStyle, GUIStyle> settings)
        {
            PrepareInterface();
            var pointer = Event.current;
            if (!allowTouch || pointer.rawType == EventType.MouseLeaveWindow ||
                pointer.rawType == EventType.MouseUp && pointer.button == 0) release();
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && allowTouch;
            DrawEditorTouch(new Rect(12, 12, 127, 29), left, 0, continuous, hold, choose);
            DrawEditorTouch(new Rect(145, 12, 127, 29), right, 1, continuous, hold, choose);
            GUI.enabled = enabled;
            if (LocaleGui.Button(new Rect(278, 12, 81, 29), paused ? "继续" : "暂停", button)) pause();
            if (LocaleGui.Button(new Rect(365, 12, 81, 29), "重试", button)) retry();
            if (LocaleGui.Button(new Rect(452, 12, 81, 29), "恢复", button)) restore();
            for (int i = 0; i < ChapterButtons.Length; i++)
                if (LocaleGui.Button(new Rect(12 + 92 * i, 47, 86, 29), ChapterButtons[i], button)) select((i - 1).ToString());
            if (skip != null && LocaleGui.Button(new Rect(380, 47, 153, 29), "跳过 · Esc", button)) skip();
            Paint(new Rect(12, 84, viewport.width - 24, 1), new Color(.6f, .7f, .8f, .3f));
            Rect pane = new Rect(6, 89, viewport.width - 12, viewport.height - 95);
            scroll = GUI.BeginScrollView(pane, scroll, new Rect(0, 0, Mathf.Max(527, pane.width - 17), 572));
            settings(body, button);
            GUI.EndScrollView();
        }

        private void DrawEditorTouch(Rect rect, string text, int option, bool continuous, Action<int> hold, Action<int> choose)
        {
            if (!continuous)
            {
                if (LocaleGui.Button(rect, text, button)) choose(option);
                return;
            }
            var pointer = Event.current;
            if (GUI.enabled && pointer.type == EventType.MouseDown && pointer.button == 0 && rect.Contains(pointer.mousePosition))
                hold(option);
            LocaleGui.RepeatButton(rect, text, button);
        }
#endif

        private static void DrawStageText(Rect area, string text, GUIStyle style, Color? tint = null)
        {
            Color color = GUI.contentColor;
            GUI.contentColor = tint ?? Color.white;
            LocaleGui.Label(area, text, style);
            GUI.contentColor = color;
        }

        private void PrepareInterface()
        {
            if (title != null) return;
            interfaceFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "PingFang SC", "Arial" }, 22);
            title = new GUIStyle(GUI.skin.label) { font = interfaceFont, fontSize = 27 };
            body = new GUIStyle(GUI.skin.label) { font = interfaceFont, fontSize = 17, wordWrap = true };
            button = new GUIStyle(GUI.skin.button) { font = interfaceFont, fontSize = 16 };
            stageTitle = new GUIStyle(title) { fontSize = title.fontSize + 2 };
            stageBody = new GUIStyle(body) { fontSize = body.fontSize + 2 };
            stageTitle.normal.textColor = stageBody.normal.textColor = Color.white;
        }

        internal void DrawFinaleSettings(Action<GUIStyle, GUIStyle> settings, Action close)
        {
            PrepareInterface();
            Matrix4x4 matrix = BeginFrame(ScreenViewport);
            if (LocaleGui.Button(new Rect(1065,27,186,36),"关闭设置 · F1",button)) close();
            var panel = new Rect(724,72,527,568);
            Paint(panel,new Color(.02f,.05f,.09f,.97f));
            GUI.BeginGroup(panel);
            settings(body,button);
            GUI.EndGroup();
            EndFrame(matrix);
        }

        public void DrawOpeningControls(float time, Action skip)
        {
            PrepareInterface();
            Matrix4x4 matrix = BeginFrame(StageViewport);
            if (time > .75f && LocaleGui.Button(new Rect(1100, 660, 140, 29), "跳过 · Esc", button)) skip();
            EndFrame(matrix);
        }

        private void DrawOpeningTitle(float time)
        {
            float opacity=OpeningStoryboard.Window(time, 35.58f, 37.14f, 38.70f, OpeningTiming.Duration);
            if (opacity <= .001f) return;
            PrepareInterface();
            var style = new GUIStyle(title) { alignment = TextAnchor.MiddleCenter, fontSize = 53, fontStyle = FontStyle.Normal };
            var label = new Rect(130, 81, Width - 260, 89);
            Paint(new Rect(150, 55, Width-300, 137), new Color(.005f,.008f,.019f,.82f*opacity), glow);
            Color previous=GUI.contentColor;
            GUI.contentColor=new Color(1,.90f,.70f,opacity);
            LocaleGui.Label(label, EchoesLocale.GameTitle, style);
            GUI.contentColor=previous;
        }

        public void Dispose()
        {
            spirit.Dispose();
            world?.Dispose();
            ReleasePlates();
            DisposeStarFinale();
            starInk.Dispose();
            UnityEngine.Object.Destroy(glow);
            UnityEngine.Object.Destroy(ring);
            UnityEngine.Object.Destroy(openingVignette);
            UnityEngine.Object.Destroy(grassBlade);
            if (interfaceFont != null) UnityEngine.Object.Destroy(interfaceFont);
        }
    }
}
