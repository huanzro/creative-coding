/* ARTISTIC RATIONALE
 * The visitor steers a continuous line with their index finger. A touch grows a pattern from the line.
 * Voice carries the brush farther into the scene. Violet fireflies mark sparse destinations
 * in depth while the visitor's detours stay in the drawing.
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
        private const float GuideEarlyContact = .11f, GuideReach = .050f;
        private const int MaxGuideSamples = 13500;
        private static readonly StarTip StarCenter = new StarTip(.5f, .5f);
        public const float StarMaxSpeed = MaximumStarCruiseSpeed + StarAudioBoost;
        public const float StarFinaleDistance = StarMaxSpeed * 30f;
        public const float StarFinaleDuration = 14f;
        public const float StarGuideDuration = 40f;
        private readonly Queue<int> starStamps = new Queue<int>(12);
        private readonly int[] lastStarMotif = { -1, -1 };
        private readonly float[] lastStampAt = new float[2];
        private float starCruiseSpeed = DefaultStarCruiseSpeed;
        private float starFinaleAge = -1;
        private readonly List<StarGuideSample> starGuideInk = new List<StarGuideSample>();
        private int starGuideId = -1, starGuideWaypoint;
        private float starGuideDepth, starGuideLitAt;
        private double starGuideElapsed;
        private bool starGuideTracking, starGuideReconnecting;

        public bool InStars => Chapter == 2 && Lesson < 0;
        public int StarPaper { get; private set; }
        public StarTip StarPointer { get; private set; }
        public float StarSpeed { get; private set; }
        public StarDrawingMode StarMode { get; private set; }
        internal bool StarAllowsTouch => !InStars || !StarFinaleActive && StarMode != StarDrawingMode.Guided;
        internal StarGuideDrawing StarGuide => StarMode == StarDrawingMode.Guided ? StarGuideDrawing.Get(starGuideId) : null;
        private StarGuideWaypoint GuideGoal => !StarFinaleActive && StarGuide != null && starGuideWaypoint < StarGuide.Waypoints.Length
            ? StarGuide.Waypoints[starGuideWaypoint] : default;
        public StarTip StarGuideTarget => GuideGoal.Tip;
        public float StarGuideTargetDepth => starGuideDepth;
        internal StarTip StarGuideAim { get; private set; }
        internal bool StarGuidePenDown => StarGuideTarget.Valid && !GuideGoal.StartsStroke;
        internal IReadOnlyList<StarGuideSample> StarGuideInk => starGuideInk;
        internal int StarGuideSamplesRemoved { get; private set; }
        internal float StarGuideArrivalAt { get; private set; }
        internal StarGuideSample StarGuideArrival { get; private set; }
        private float GuideLateContact => Math.Max(.29f, StarSpeed * .21f);
        internal float StarGuideLight => Clamp((Time - starGuideLitAt) / .27f) *
            Clamp((starGuideDepth + GuideLateContact - Distance) / .22f);
        public bool StarFinaleActive => InStars && starFinaleAge >= 0;
        public float StarFinaleAge => StarFinaleActive ? starFinaleAge : -1;
        public float StarCruiseSpeed
        {
            get => starCruiseSpeed;
            set => starCruiseSpeed = TuningValue(value, MinimumStarCruiseSpeed, MaximumStarCruiseSpeed, DefaultStarCruiseSpeed);
        }
        public int StarLastStamp { get; private set; }
        internal string StarLeftLabel => StarMode == StarDrawingMode.Choosing ? "自由作画" :
            StarMode == StarDrawingMode.Free ? "放出流线" : "";
        internal string StarRightLabel => StarMode == StarDrawingMode.Choosing ? "跟随紫光" :
            StarMode == StarDrawingMode.Free ? "放出星纹" : "";

        public string StarInstruction
        {
            get
            {
                if (StarMode == StarDrawingMode.Choosing) return "触碰左侧感应区自由作画，触碰右侧感应区跟随紫光绘图。";
                if (StarMode == StarDrawingMode.Guided)
                {
                    if (!StarPointer.Valid) return "伸出食指，引导精灵飞向紫色萤火。";
                    return StarGuidePenDown ? "飞向下一只紫萤。发声可加速。" : "飞到紫萤旁，从那里落笔。";
                }
                if (StarLastStamp > 0 && PoseTime - LastTouch < 1.35f)
                    return StarLastStamp <= StarMotifs.PerGroup ? "流线正在展开" : "星纹正在展开";
                return StarPointer.Valid ? "用指尖引导光迹。轻触左侧放流线，轻触右侧放星纹。"
                    : "伸出食指改变光迹走向。轻触两侧感应区可放出图案。";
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

        private void StartStar()
        {
            StarPaper++;
            starFinaleAge = -1;
            StarSpeed = 0;
            StarMode = StarDrawingMode.Choosing;
            ResetStarGuide();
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

        private void ResetStarGuide()
        {
            starGuideWaypoint = 0;
            starGuideDepth = starGuideLitAt = 0;
            starGuideElapsed = 0;
            starGuideTracking = starGuideReconnecting = false;
            StarGuideAim = StarCenter;
            StarGuideArrivalAt = float.NegativeInfinity;
            StarGuideSamplesRemoved = 0;
            starGuideInk.Clear();
        }

        private bool StarsTouch(int option)
        {
            if (!StarAllowsTouch) return false;
            if (StarMode == StarDrawingMode.Choosing)
            {
                StarMode = option == 0 ? StarDrawingMode.Free : StarDrawingMode.Guided;
                StarSpeed = starCruiseSpeed;
                if (StarMode == StarDrawingMode.Guided)
                {
                    int next = forestRandom.Next(starGuideId < 0 ? StarGuideDrawing.Count : StarGuideDrawing.Count - 1);
                    starGuideId = starGuideId >= 0 && next >= starGuideId ? next + 1 : next;
                    PlaceStarGuide();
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
            bool guided = StarMode == StarDrawingMode.Guided;
            if (guided)
            {
                double drawingStep = Math.Min(dt, StarGuideDuration - starGuideElapsed);
                starGuideElapsed += drawingStep;
                dt = (float)drawingStep;
            }
            float pressure = Clamp((Voice - StarVoiceFloor) / (1 - StarVoiceFloor));
            float target = starCruiseSpeed + StarAudioBoost * (float)Math.Pow(pressure, .80);
            float difference = target - StarSpeed;
            float step = dt * (difference >= 0 ? 4.8f : 7.6f);
            StarSpeed += Math.Max(-step, Math.Min(step, difference));
            Distance += StarSpeed * dt;
            if (guided)
            {
                FollowStarGuide(dt);
                if (!StarFinaleActive && starGuideElapsed >= StarGuideDuration) BeginStarGuideFinale();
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

        private void PlaceStarGuide()
        {
            var goal = GuideGoal;
            float lateral = (float)Math.Sqrt(StarGuideDrawing.DistanceSquared(StarGuideAim, goal.Tip));
            float timeToSteer = (goal.StartsStroke ? .74f : .58f) + 1.55f * lateral;
            float pace = .73f + .56f * Math.Max(0, StarSpeed - .73f);
            starGuideDepth = Distance + Math.Max(.42f, timeToSteer * pace);
            starGuideLitAt = Time;
        }

        private void FollowStarGuide(float dt)
        {
            if (StarPointer.Valid)
            {
                float gap = StarGuideDrawing.DistanceSquared(StarGuideAim, StarPointer);
                if (!starGuideTracking && gap > .045f * .045f) starGuideReconnecting = true;
                float mix = starGuideReconnecting ? 1 - (float)Math.Exp(-37f * dt) : 1;
                StarGuideAim = new StarTip(StarGuideAim.X + (StarPointer.X - StarGuideAim.X) * mix,
                    StarGuideAim.Y + (StarPointer.Y - StarGuideAim.Y) * mix);
                if (gap < .012f * .012f) starGuideReconnecting = false;
            }
            starGuideTracking = StarPointer.Valid;

            var goal = GuideGoal;
            float delta = Distance - starGuideDepth;
            float reach = (goal.IsDot ? .043f : GuideReach) + .014f * Clamp(delta / GuideLateContact);
            bool reached = StarPointer.Valid && delta >= -GuideEarlyContact && delta <= GuideLateContact &&
                StarGuideDrawing.DistanceSquared(StarGuideAim, goal.Tip) <= reach * reach;
            if (!goal.StartsStroke || reached) RecordStarGuide(goal.Stroke, reached);
            if (!reached)
            {
                if (delta > GuideLateContact) PlaceStarGuide();
                return;
            }

            StarGuideArrivalAt = Time;
            StarGuideArrival = starGuideInk[starGuideInk.Count - 1];
            starGuideWaypoint++;
            Progress = starGuideWaypoint / (float)StarGuide.Waypoints.Length;
            if (starGuideWaypoint < StarGuide.Waypoints.Length) PlaceStarGuide();
            else BeginStarGuideFinale();
        }

        private void BeginStarGuideFinale()
        {
            starFinaleAge = 0;
            StarSpeed = 0;
            Revision++;
        }

        private void RecordStarGuide(int stroke, bool reached)
        {
            if (!reached && starGuideInk.Count > 0)
            {
                var last = starGuideInk[starGuideInk.Count - 1];
                if (Distance - last.depth < .076f &&
                    StarGuideDrawing.DistanceSquared(StarGuideAim, new StarTip(last.x, last.y)) < .009f * .009f) return;
            }
            if (starGuideInk.Count >= MaxGuideSamples)
            {
                // Reduce sampling density near the oldest part of a very long drawing. Keep stroke ends.
                int early = starGuideInk.Count / 3, kept = 1;
                for (int i = 1; i < early; i++)
                {
                    var point = starGuideInk[i];
                    if ((i & 1) == 0 || point.stroke != starGuideInk[i - 1].stroke || point.stroke != starGuideInk[i + 1].stroke)
                        starGuideInk[kept++] = point;
                }
                int removed = early - kept;
                starGuideInk.RemoveRange(kept, removed);
                StarGuideSamplesRemoved += removed;
            }
            starGuideInk.Add(new StarGuideSample(StarGuideAim, Distance, stroke));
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
                starGuideId = checkpoint.starGuideId;
                StarSpeed = starCruiseSpeed;
                // Older guides recorded a position on an authored curve, so there is no hand-drawn ink to restore.
                if (checkpoint.version < 13 || !RestoreStarGuide(checkpoint, guide))
                {
                    ResetStarGuide();
                    Distance = Time = PoseTime = 0;
                    PlaceStarGuide();
                }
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

        private bool RestoreStarGuide(JourneyCheckpoint checkpoint, StarGuideDrawing guide)
        {
            int visited = checkpoint.starGuideWaypoint;
            var ink = checkpoint.starGuideInk;
            var aim = new StarTip(checkpoint.starGuideAimX, checkpoint.starGuideAimY);
            float depth = checkpoint.starDepth, anchor = checkpoint.starGuideDepth;
            if ((uint)visited > guide.Waypoints.Length || !aim.Valid ||
                !(checkpoint.starGuideElapsed >= 0 && checkpoint.starGuideElapsed <= StarGuideDuration) ||
                !(anchor >= 0 && anchor <= depth + 6) || visited < guide.Waypoints.Length && anchor < depth - 1 ||
                (ink?.Length ?? 0) > MaxGuideSamples) return false;
            int expected = visited > 0 ? guide.Waypoints[visited - 1].Stroke : -1;
            int stroke = -1;
            float previousDepth = 0;
            if (ink != null)
                foreach (var point in ink)
                {
                    if (!(point.depth >= previousDepth && point.depth <= depth && new StarTip(point.x, point.y).Valid) ||
                        point.stroke < 0 || point.stroke < stroke || point.stroke > stroke + 1) return false;
                    stroke = point.stroke;
                    previousDepth = point.depth;
                }
            if (stroke != expected) return false;

            Distance = depth;
            StarGuideAim = aim;
            starGuideWaypoint = visited;
            starGuideDepth = anchor;
            starGuideLitAt = Time;
            starGuideElapsed = checkpoint.starGuideElapsed;
            if (ink != null) starGuideInk.AddRange(ink);
            Progress = visited / (float)guide.Waypoints.Length;
            if (visited == guide.Waypoints.Length || starGuideElapsed >= StarGuideDuration)
            {
                starFinaleAge = 0;
                StarSpeed = 0;
            }
            return true;
        }
    }
}
