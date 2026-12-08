/* ARTISTIC RATIONALE
 * The visitor steers a continuous line with their index finger. A touch grows a pattern from the line.
 * The brush travels forward at its cruising speed and picks up speed with the visitor's voice.
 */
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Echoes
{
    public readonly struct StarTip
    {
        public readonly float X, Y;
        public readonly bool Valid;

        public StarTip(float x, float y)
        {
            X = x;
            Y = y;
            Valid = x >= 0 && x <= 1 && y >= 0 && y <= 1;
        }

        // From either camera bridge. Integer coordinates are in the mirrored camera frame.
        internal static bool Decode(string packet, out string state, out StarTip tip)
        {
            tip = default;
            state = packet;
            if (string.IsNullOrEmpty(packet) || packet.Length > 40) return false;
            int separator = packet.IndexOf('/');
            if (separator < 0) return true;
            int endX = packet.IndexOf('/', separator + 1);
            if (endX <= separator + 1 ||
                !int.TryParse(packet.Substring(separator + 1, endX - separator - 1), NumberStyles.None, CultureInfo.InvariantCulture, out int x) ||
                !int.TryParse(packet.Substring(endX + 1), NumberStyles.None, CultureInfo.InvariantCulture, out int y) ||
                (uint)x > 10000 || (uint)y > 10000) return false;
            state = packet.Substring(0, separator);
            tip = new StarTip(x / 10000f, y / 10000f);
            return true;
        }
    }

    internal static class StarMotifs
    {
        public const int Count = 8, PerGroup = 4;
        public static bool Valid(int id) => id >= 1 && id <= Count;
    }

    public enum StarDrawingMode { Free, Guided, Choosing }

    public sealed partial class Journey
    {
        public const float MinimumStarCruiseSpeed = .25f, DefaultStarCruiseSpeed = .72f, MaximumStarCruiseSpeed = 1.65f;
        private const float StarVoiceFloor = .075f, StarAudioBoost = 1.50f;
        private const float GuideLead = .039f, GuideReach = .073f;
        public const float StarMaxSpeed = MaximumStarCruiseSpeed + StarAudioBoost;
        public const float StarFinaleDistance = StarMaxSpeed * 30f;
        public const float StarFinaleDuration = 14f;
        private readonly Queue<int> starStamps = new Queue<int>(12);
        private readonly int[] lastStarMotif = { -1, -1 };
        private readonly float[] lastStampAt = new float[2];
        private float starCruiseSpeed = DefaultStarCruiseSpeed;
        private float starFinaleAge = -1;
        private int starGuideId = -1, starGuideStroke;
        private float starGuideOffset;
        private bool starGuideArmed;

        public bool InStars => Chapter == 2 && Lesson < 0;
        public int StarPaper { get; private set; }
        public StarTip StarPointer { get; private set; }
        public float StarSpeed { get; private set; }
        public StarDrawingMode StarMode { get; private set; }
        internal bool StarAllowsTouch => !InStars || !StarFinaleActive && StarMode != StarDrawingMode.Guided;
        internal StarGuideDrawing StarGuide => StarMode == StarDrawingMode.Guided ? StarGuideDrawing.Get(starGuideId) : null;
        public StarTip StarGuideTarget => StarGuideAhead(0);
        internal bool StarGuideReady => StarPointer.Valid && StarGuideTarget.Valid &&
            StarGuideStroke.DistanceSquared(StarPointer, StarGuideTarget) <= GuideReach * GuideReach;
        public bool StarFinaleActive => InStars && starFinaleAge >= 0;
        public float StarFinaleAge => StarFinaleActive ? starFinaleAge : -1;
        public float StarCruiseSpeed
        {
            get => starCruiseSpeed;
            set => starCruiseSpeed = TuningValue(value, MinimumStarCruiseSpeed, MaximumStarCruiseSpeed, DefaultStarCruiseSpeed);
        }
        public int StarLastStamp { get; private set; }
        internal string StarLeftLabel => StarMode == StarDrawingMode.Choosing ? "A · 自由作画" :
            StarMode == StarDrawingMode.Free ? "A · 流线" : "";
        internal string StarRightLabel => StarMode == StarDrawingMode.Choosing ? "B · 跟随紫光" :
            StarMode == StarDrawingMode.Free ? "B · 星纹" : "";

        public string StarInstruction
        {
            get
            {
                if (StarMode == StarDrawingMode.Choosing) return "A · 自由作画　　B · 跟随紫光绘图";
                if (StarMode == StarDrawingMode.Guided)
                {
                    if (!starGuideArmed && starGuideStroke > 0) return "移向下一处紫光，继续描绘。";
                    if (!StarPointer.Valid) return "伸出食指，或按住鼠标拖到紫光。";
                    return StarGuideReady ? "沿着紫光前进，发声可加速。" : "把指尖移到紫光处，继续描绘。";
                }
                if (StarLastStamp > 0 && PoseTime - LastTouch < 1.35f)
                    return StarLastStamp <= StarMotifs.PerGroup ? "A · 流线正在展开" : "B · 星纹正在展开";
                return StarPointer.Valid ? "指尖引导光迹，发声加快飞行。按 A/B 让图案沿光迹长出。"
                    : "点按 A/B 放出图案。伸出食指可改变光迹走向。";
            }
        }

        public void SetStarPointer(StarTip pointer)
        {
            if (!StarFinaleActive) StarPointer = InStars ? pointer : default;
        }

        internal bool TryTakeStarStamp(out int motif)
        {
            motif = starStamps.Count > 0 ? starStamps.Dequeue() : 0;
            return motif != 0;
        }

        internal StarTip StarGuideAhead(float extra)
        {
            var guide = StarGuide;
            if (guide == null || starGuideStroke >= guide.Strokes.Length) return default;
            var stroke = guide.Strokes[starGuideStroke];
            float lookAhead = starGuideArmed ? GuideLead : 0;
            return stroke.At(starGuideOffset + lookAhead + extra);
        }

        internal float DrawnLength(int stroke) => stroke < starGuideStroke ? StarGuide.Strokes[stroke].Length :
            stroke == starGuideStroke ? starGuideOffset : 0;

        private void StartStar()
        {
            StarPaper++;
            starFinaleAge = -1;
            StarSpeed = 0;
            StarMode = StarDrawingMode.Choosing;
            starGuideStroke = 0;
            starGuideOffset = 0;
            starGuideArmed = false;
            StarLastStamp = 0;
            StarPointer = default;
            LastSpin = LastRelease = float.NegativeInfinity;
            starStamps.Clear();
            for (int i = 0; i < lastStarMotif.Length; i++)
            {
                lastStampAt[i] = float.NegativeInfinity;
                lastStarMotif[i] = -1;
            }
            Change(Stage.StarsCanvas, "");
            Started = true;
        }

        private bool StarsTouch(int option)
        {
            if (!StarAllowsTouch) return false;
            if (StarMode == StarDrawingMode.Choosing)
            {
                StarMode = option == 0 ? StarDrawingMode.Free : StarDrawingMode.Guided;
                if (StarMode == StarDrawingMode.Free) StarSpeed = starCruiseSpeed;
                else
                {
                    int next = forestRandom.Next(starGuideId < 0 ? StarGuideDrawing.Count : StarGuideDrawing.Count - 1);
                    starGuideId = starGuideId >= 0 && next >= starGuideId ? next + 1 : next;
                }
                Revision++;
                return true;
            }
            if (starStamps.Count >= 12 || Time - lastStampAt[option] < .115f) return false;
            int previous = lastStarMotif[option];
            int chosen = forestRandom.Next(previous < 0 ? StarMotifs.PerGroup : StarMotifs.PerGroup - 1);
            if (previous >= 0 && chosen >= previous) chosen++;
            lastStarMotif[option] = chosen;
            lastStampAt[option] = Time;
            StarLastStamp = chosen + option * StarMotifs.PerGroup + 1;
            starStamps.Enqueue(StarLastStamp);
            Notify(JourneyCue.Star);
            return true;
        }

        private void UpdateStars(float dt)
        {
            if (StarFinaleActive)
            {
                starFinaleAge = Math.Min(StarFinaleDuration, starFinaleAge + dt);
                return;
            }
            if (StarMode == StarDrawingMode.Choosing) return;
            float pressure = Clamp((Voice - StarVoiceFloor) / (1 - StarVoiceFloor));
            float target = starCruiseSpeed + StarAudioBoost * (float)Math.Pow(pressure, .80);
            bool following = StarMode == StarDrawingMode.Guided;
            bool nearGuide = following && StarGuideReady;
            if (following && !nearGuide) target = 0;
            float difference = target - StarSpeed;
            float step = dt * (difference >= 0 ? 4.8f : 7.6f);
            StarSpeed += Math.Max(-step, Math.Min(step, difference));
            Distance += StarSpeed * dt;
            if (following)
            {
                if (nearGuide) TraceStarGuide(dt);
                return;
            }
            if (Distance >= StarFinaleDistance)
            {
                starFinaleAge = (Distance - StarFinaleDistance) / Math.Max(.01f, StarSpeed);
                Distance = StarFinaleDistance;
                StarSpeed = 0;
                Revision++;
            }
            Progress = Distance / StarFinaleDistance;
        }

        private void TraceStarGuide(float dt)
        {
            StarGuideDrawing guide = StarGuide;
            if (!starGuideArmed)
            {
                starGuideArmed = true;
                return;
            }
            float length = guide.Strokes[starGuideStroke].Length;
            float pace = Math.Min(.29f, .085f + StarSpeed * .12f);
            starGuideOffset = Math.Min(length, starGuideOffset + pace * dt);
            if (starGuideOffset >= length)
            {
                starGuideStroke++;
                starGuideOffset = 0;
                starGuideArmed = false;
                Revision++;
                if (starGuideStroke == guide.Strokes.Length)
                {
                    starFinaleAge = 0;
                    StarSpeed = 0;
                }
            }
            Progress = guide.Progress(starGuideStroke, starGuideOffset);
        }

        private void RetryStar()
        {
            Distance = 0;
            LastTouch = float.NegativeInfinity;
            Voice = 0;
            StartStar();
        }

        private void RestoreStars(JourneyCheckpoint checkpoint)
        {
            if (checkpoint.version < 11)
            {
                StarMode = StarDrawingMode.Free;
                StarSpeed = starCruiseSpeed;
                return;
            }
            Distance = Math.Min(checkpoint.starDepth, StarFinaleDistance);
            Time = PoseTime = checkpoint.starTime;
            StarMode = (StarDrawingMode)checkpoint.starDrawingMode;
            if (StarMode == StarDrawingMode.Choosing)
            {
                Distance = StarSpeed = Progress = 0;
                return;
            }
            var guide = StarMode == StarDrawingMode.Guided ? StarGuideDrawing.Get(checkpoint.starGuideId) : null;
            if (guide != null)
            {
                Distance = checkpoint.starDepth;
                starGuideId = checkpoint.starGuideId;
                starGuideStroke = Math.Max(0, Math.Min(checkpoint.starGuideStroke, guide.Strokes.Length));
                float savedOffset = checkpoint.starGuideOffset;
                starGuideOffset = starGuideStroke < guide.Strokes.Length && savedOffset >= 0
                    ? Math.Min(savedOffset, guide.Strokes[starGuideStroke].Length) : 0;
                Progress = guide.Progress(starGuideStroke, starGuideOffset);
                if (starGuideStroke == guide.Strokes.Length) starFinaleAge = 0;
                return;
            }
            StarMode = StarDrawingMode.Free;
            StarSpeed = starCruiseSpeed;
            if (Distance >= StarFinaleDistance)
            {
                starFinaleAge = 0;
                StarSpeed = 0;
            }
            Progress = Distance / StarFinaleDistance;
        }
    }
}
