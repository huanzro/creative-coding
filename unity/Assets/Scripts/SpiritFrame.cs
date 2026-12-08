using System;
using System.Collections.Generic;

namespace Echoes
{
    [Serializable]
    public struct ForestFlyView
    {
        public int id;
        public bool red;
        public float lane, depth, height, visibility;

        public static ForestFlyView Read(ForestFeature feature, float time)
        {
            return new ForestFlyView {
                id = feature.Id, red = feature.Kind == ForestFeatureKind.Scarlet,
                lane = feature.LaneAt(time), depth = feature.DepthAt(time), height = feature.AltitudeAt(time)
            };
        }

        public static ForestFlyView RelativeTo(ForestFeature feature, Journey journey)
        {
            ForestFlyView fly = Read(feature, journey.Time);
            if (feature.InMaze)
            {
                double yaw = journey.ForestMazeHeading * Math.PI / 180;
                float x = feature.WorldX + (fly.lane - feature.Lane) * 2.1f - journey.ForestMazeX;
                float z = feature.WorldZ + fly.depth - feature.Depth - journey.ForestMazeZ;
                fly.lane = (float)(x*Math.Cos(yaw)-z*Math.Sin(yaw))/2.1f;
                fly.depth = (float)(x*Math.Sin(yaw)+z*Math.Cos(yaw));
                fly.height += (feature.WorldY - journey.ForestMazeY - .54f)/5.2f - feature.Altitude - journey.Flight.Height;
            }
            else
            {
                fly.depth -= journey.Distance;
                fly.lane -= journey.ForestLane;
                fly.height -= journey.Flight.Height;
            }
            float speed = journey.ForestMazeActive ? journey.ForestMazeSpeed : journey.ForestFlightSpeed;
            fly.visibility = Approach(fly.depth, fly.lane, fly.height, speed);
            return fly;
        }

        public static float Approach(float depthGap, float laneGap, float heightGap, float velocity)
        {
            float far = Math.Max(2.3f, velocity * 1.23f);
            if (depthGap < -2.5f || depthGap > far || Math.Abs(laneGap) > 1.7f || Math.Abs(heightGap) > .63f) return 0;
            float edge = Math.Min(1, Math.Min((far - depthGap) / Math.Max(1.5f, far * .33f), (depthGap + 2.5f) / 1.5f));
            return edge * edge * (3 - 2 * edge);
        }

        public float ScarletPulse(float time)
        {
            float cycle = time + id * .11f;
            cycle -= (float)Math.Floor(cycle);
            return Flash(cycle,.085f,.083f) + Flash(cycle,.31f,.083f);
        }

        private static float Flash(float cycle,float center,float width)
        {
            float shape = Math.Max(0,1-Math.Abs(cycle-center)/width);
            return shape*shape*(3-2*shape);
        }
    }

    [Serializable]
    public struct RuinFindView
    {
        public RuinObjectKind kind;
        public float lane, height, depth, visibility, open;
    }

    [Serializable]
    public struct ForestDoorEcho
    {
        internal const float PredictionStart = .57f;
        public float Lane;
        public bool Fist;

        private ForestDoorEcho(float lane, Hand hand)
        { Lane = lane; Fist = hand == Hand.Fist; }

        internal static ForestDoorEcho Prediction(Journey journey)
        {
            float latest = journey.ForestEchoLane(0);
            return new ForestDoorEcho(latest + (latest - journey.ForestEchoLane(.55f)) * .93f,
                journey.ForestEchoHand(0));
        }

        internal static ForestDoorEcho Trace(Journey journey, int index) =>
            new ForestDoorEcho(journey.ForestEchoLane(.19f + index * .091f),
                journey.ForestEchoHand(.25f + index * .081f));
    }

    [Serializable]
    public struct SpiritFrame
    {
        public int chapter, touch, cast, lesson;
        public Hand hand;
        public FireflyKind fireflyResponse;
        public float fireflyPulse;
        public float time, motionTime, phase, voice, light, charge, releaseAge, turnAge, touchAge;
        public float altitude, verticalSpeed, glide, openingTime, releaseAltitude;
        public bool forest, forestAirborne, forestRescue;
        public bool forestMaze;
        public float forestMazeSpeed, forestMazeHeading, forestHeightCeiling;
        public bool forestMachineShaft, forestMachineHeart;
        public float forestShaftProgress;
        public ForestTrapKind forestTrap;
        public float forestLane, forestSteering, forestSnareAge, forestDescent, forestPlant;
        public int forestReserve, forestEvent, forestDoor;
        public float forestEventAge, forestFall, forestDoorAge;
        public ForestDoorEcho firstEcho, secondEcho, thirdEcho, fourthEcho;
        public float forestContactLane, forestContactDepth, forestContactHeight;
        public ForestFlyView[] forestFlies;
        public bool ruins;
        public RuinRetryPhase ruinRetryPhase;
        public float ruinRetryAge, ruinLookYaw, ruinLookPitch;
        public float ruinLane, ruinSteering, ruinHeartAge, ruinTransfer, ruinUnlock;
        public RuinFindView[] ruinFinds;
        public float starTipX, starTipY, starThrust;
        public bool starPointing;
        public bool closed, practiceOpening;

        public static SpiritFrame Read(Journey journey, int cast = 0)
        {
            var frame = ReadFrame(journey,cast);
            if (frame.forestDoor == 2)
            {
                if (journey.Progress >= ForestDoorEcho.PredictionStart)
                    frame.firstEcho = frame.secondEcho = frame.thirdEcho = frame.fourthEcho = ForestDoorEcho.Prediction(journey);
                else
                {
                    frame.firstEcho = ForestDoorEcho.Trace(journey,0);
                    frame.secondEcho = ForestDoorEcho.Trace(journey,1);
                    frame.thirdEcho = ForestDoorEcho.Trace(journey,2);
                    frame.fourthEcho = ForestDoorEcho.Trace(journey,3);
                }
            }
            return frame;
        }

        internal ForestDoorEcho ForestDoorEchoAt(int index)
        {
            switch (index)
            {
                case 1: return secondEcho;
                case 2: return thirdEcho;
                case 3: return fourthEcho;
                default: return firstEcho;
            }
        }

        private static SpiritFrame ReadFrame(Journey journey, int cast) => new SpiritFrame {
            chapter = journey.Chapter, time = journey.Time, motionTime = journey.PoseTime, phase = journey.DancePhase,
            cast = cast, lesson = journey.Lesson, fireflyResponse = journey.FireflyResponse, fireflyPulse = journey.FireflyPulse,
            voice = journey.PoseVoice, light = journey.Light, charge = journey.Charge,
            touch = journey.TouchOption, hand = journey.Gesture,
            altitude = journey.Flight.Height, verticalSpeed = journey.Flight.Speed, glide = journey.Flight.Glide,
            releaseAltitude = journey.ReleaseAltitude,
            openingTime = journey.IsOpening ? journey.OpeningTime : -1,
            practiceOpening = journey.IsOpening && journey.OpeningFromPractice,
            closed = journey.Gesture == Hand.Fist,
            forest = journey.InForest, forestAirborne = journey.ForestAirborne || journey.PracticeAirborne,
            forestMaze = journey.ForestMazeActive, forestMazeSpeed = journey.LeftMazeApproach ? journey.ForestFlightSpeed : journey.ForestMazeSpeed,
            forestMazeHeading = journey.ForestMazeHeading, forestHeightCeiling = journey.ForestHeightLimit,
            forestMachineShaft = journey.InForest && journey.Section==ForestSection.Shaft,
            forestMachineHeart = journey.InForest && journey.Section==ForestSection.Heart,
            forestShaftProgress = journey.ForestShaftProgress,
            forestRescue = journey.ForestHasRescue,
            forestLane = journey.ForestLane, forestSteering = journey.ForestSteering, forestTrap = journey.ForestTrap,
            forestSnareAge = journey.Phase == Stage.ForestTrapped ? journey.ForestRescueAuthoredAge : -1,
            forestDescent = journey.Phase == Stage.ForestTransition ? journey.Progress : -1,
            forestPlant = journey.Cue == JourneyCue.Plant && journey.InForest
                ? PlantAge(journey.CueAge) : 0,
            forestReserve = journey.InForest ? journey.ForestLights : 0, forestEvent = (int)journey.Cue,
            forestEventAge = Math.Min(journey.CueAge, 10),
            forestFall = journey.Phase == Stage.ForestFalling ? journey.Progress : -1,
            forestDoor = journey.Phase == Stage.ForestDoor ? journey.ForestDoor : -1,
            forestDoorAge = journey.Phase == Stage.ForestDoor ? journey.Age : -1,
            forestContactLane = journey.ForestContactLane - journey.ForestLane,
            forestContactDepth = journey.ForestContactDepth - journey.Distance,
            forestContactHeight = journey.ForestContactAltitude - journey.Flight.Height,
            forestFlies = NearbyFlies(journey),
            ruins = journey.InRuins,
            ruinRetryPhase = journey.RuinRetryState,
            ruinRetryAge = journey.Phase == Stage.RuinRetry ? journey.Age : -1,
            ruinLookYaw = journey.RuinLookYaw, ruinLookPitch = journey.RuinLookPitch,
            ruinLane = journey.RuinLane, ruinSteering = journey.RuinSteering,
            ruinHeartAge = journey.RuinHeartAge,
            ruinTransfer = journey.Phase == Stage.RuinTransfer ? journey.Progress : -1,
            ruinUnlock = journey.RuinDoorOpening,
            ruinFinds = NearbyRuinFinds(journey),
            starTipX = journey.StarPointer.X, starTipY = journey.StarPointer.Y,
            starThrust = journey.StarSpeed / Journey.StarMaxSpeed, starPointing = journey.StarPointer.Valid,
            releaseAge = Age(journey.PoseTime, journey.LastRelease, 2.2f),
            turnAge = journey.ShowFlightTurn ? Age(journey.PoseTime, journey.LastSpin, SpiritFlight.TurnDuration+.10f) : -1,
            touchAge = Age(journey.PoseTime, journey.LastTouch, .95f)
        };

        private static RuinFindView[] NearbyRuinFinds(Journey journey)
        {
            if (!journey.InRuins || journey.Phase == Stage.RuinTransfer) return null;
            List<RuinFindView> nearby = null;
            foreach (RuinObject item in journey.RuinObjects)
            {
                bool chest = item.Kind == RuinObjectKind.Chest;
                bool showing = chest && item == journey.RuinLootDisplaySource;
                if (item.Collected && !showing && (!chest || journey.RuinChestRemaining(item) == 0 && item.OpenAge > 1.92f)) continue;
                if (!showing && item.Reveal <= (chest ? .16f : .30f)) continue;
                float depth = item.Depth - journey.Distance;
                float lane = item.Lane - journey.RuinLane;
                float height = item.Altitude - journey.Flight.Height;
                float visible = showing ? 1 : (chest ? Math.Min(1, item.Reveal * 1.78f) : item.Reveal) *
                    ForestFlyView.Approach(depth, lane, height, 5.2f);
                if (visible <= .025f) continue;
                if (nearby == null) nearby = new List<RuinFindView>(3);
                float open = chest && (showing || item.Collected && journey.RuinChestRemaining(item) == 0)
                    ? Math.Max(0, Math.Min(1, item.OpenAge / .64f)) : 0;
                nearby.Add(new RuinFindView { kind = item.Kind, lane = lane, height = height, depth = depth, visibility = visible, open = open });
            }
            return nearby?.ToArray();
        }

        private static ForestFlyView[] NearbyFlies(Journey journey)
        {
            if (!journey.InForest) return null;
            List<ForestFlyView> nearby = null;
            foreach (ForestFeature feature in journey.ForestFeatures)
            {
                if (feature.Collected || feature.InMaze != journey.ForestMazeActive ||
                    (feature.Kind != ForestFeatureKind.Amber && feature.Kind != ForestFeatureKind.Scarlet)) continue;
                if (journey.Section == ForestSection.Vestibule && journey.SectionAt(feature.Depth)==ForestSection.Brain) continue;
                ForestFlyView fly = ForestFlyView.RelativeTo(feature, journey);
                if (fly.visibility <= 0) continue;
                if (nearby == null) nearby = new List<ForestFlyView>(3);
                nearby.Add(fly);
            }
            return nearby?.ToArray();
        }

        private static float PlantAge(float time) => time >= 0 && time < 1.35f ? time + .001f : 0;

        private static float Age(float now, float start, float lifetime)
        {
            float age = now - start;
            return age >= 0 && age < lifetime ? age : -1;
        }
    }
}
