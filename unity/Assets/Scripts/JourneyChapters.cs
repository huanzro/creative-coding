using System;

namespace Echoes
{
    public enum PracticeAction { Jump, Glide, SoftVoice, StrongVoice, Left, Right, Spin }

    public sealed partial class Journey
    {
        public const int PracticeActionCount = (int)PracticeAction.Spin + 1;
        internal const float PracticeSoftVoiceMin = .12f, PracticeSoftVoiceMax = .46f;
        internal const float PracticeOutro = .54f;
        private const float PracticeFeedbackTime = .34f;
        private float practiceWork, practiceCompletedAt = -1;
        private bool practiceJumped, practiceTurning;
        private int practiceSteer;
        public int Plants { get; private set; }
        public int ForestRoute { get; private set; }
        public RuinPath RuinResult { get; private set; }
        public int ReflectionIndex => 0;
        public bool FastEcho => false;
        public float Beat => 1.38f;
        public float TimingWindow => .53f;
        public bool InPractice => Lesson >= 0;
        public PracticeAction PracticeStep => (PracticeAction)Lesson;
        public bool PracticeActionComplete => InPractice && practiceCompletedAt >= 0;
        internal float PracticeCompletionAge => PracticeActionComplete ? PoseTime - practiceCompletedAt : 0;
        public bool PracticeIsTurning => InPractice && practiceTurning;
        public bool PracticeTurnReady => InPractice && PracticeStep == PracticeAction.Spin &&
            Gesture == Hand.Fist && FlightTurnCharged;
        public bool PracticeAirborne => InPractice && (Flight.Height > .002f || Flight.Speed > .02f);

        private void StartSection()
        {
            if (InPractice) StartPracticeRoad();
            else if (Chapter == 0) StartForest();
            else if (Chapter == 1) StartRuins();
            else StartStar();
        }

        private void StartPracticeRoad()
        {
            Flight.Reset(0);
            ForestLane = ForestTargetLane = ForestSteering = forestLaneSpeed = 0;
            forestLateralInput = forestLateralTap = 0;
            BeginPracticeAction();
        }

        private void BeginPracticeAction()
        {
            practiceWork = 0;
            practiceCompletedAt = -1;
            practiceJumped = practiceTurning = false;
            practiceSteer = 0;
            Change(Stage.Tutorial, "");
        }

        private void PracticeRelease()
        {
            if (PracticeStep == PracticeAction.Jump) practiceJumped = true;
            if (PracticeStep == PracticeAction.Spin && LastSpin == PoseTime) practiceTurning = true;
        }

        private void AdvancePractice(float dt, bool inputReady)
        {
            bool hasHand = (inputReady || PracticeIsTurning) && Started && Gesture != Hand.Missing;
            if (hasHand)
            {
                Time += dt;
                Age += dt;
                Voice = inputReady ? PoseVoice : 0;
                ChargeHeldGesture(dt);
                Flight.StepForest(dt, Gesture, ForestHeightLimit);
                if (PracticeAirborne)
                    Distance += AirTravelPace * dt;
            }
            else Voice = 0;

            float lane = ForestLane;
            int requested = forestLateralInput != 0 ? forestLateralInput : forestLateralTap;
            StepForestLateral(dt);
            if (requested != 0) practiceSteer = requested;

            if (PracticeActionComplete)
            {
                bool finalAction = PracticeStep == PracticeAction.Spin;
                if (PracticeCompletionAge < (finalAction ? PracticeOutro : PracticeFeedbackTime)) return;
                if (finalAction) StartOpening(fromPractice: true);
                else
                {
                    Lesson++;
                    Revision++;
                    BeginPracticeAction();
                }
                return;
            }

            switch (PracticeStep)
            {
                case PracticeAction.Jump:
                    Progress = practiceJumped ? Clamp(Flight.Height / .18f) : .52f * Clamp(Held / .46f);
                    break;
                case PracticeAction.Glide:
                    Progress = PracticeHold(hasHand && Gesture == Hand.Open && Flight.Glide >= .48f, dt, .42f);
                    break;
                case PracticeAction.SoftVoice:
                    Progress = PracticeHold(PracticeAirborne && Gesture == Hand.Open &&
                        Voice >= PracticeSoftVoiceMin && Voice <= PracticeSoftVoiceMax, dt, .55f);
                    break;
                case PracticeAction.StrongVoice:
                    Progress = PracticeHold(PracticeAirborne && Gesture == Hand.Open && Voice >= SpinVoice, dt, .55f);
                    break;
                case PracticeAction.Left:
                case PracticeAction.Right:
                    int side = PracticeStep == PracticeAction.Left ? -1 : 1;
                    if (practiceSteer == side) practiceWork += Math.Max(0, side * (ForestLane - lane));
                    Progress = Clamp(practiceWork / .20f);
                    break;
                case PracticeAction.Spin:
                    Progress = practiceTurning ? Clamp((PoseTime - LastSpin) / SpiritFlight.TurnDuration) : 0;
                    break;
            }
            if (Progress < 1) return;
            practiceCompletedAt = PoseTime;
            Notify(PracticeStep == PracticeAction.Spin ? JourneyCue.Seal : JourneyCue.Gate);
        }

        private float PracticeHold(bool matched, float dt, float duration)
        {
            practiceWork = Math.Max(0, practiceWork + dt * (matched ? 1 : -2));
            return Clamp(practiceWork / duration);
        }
    }
}
