using UnityEngine;

namespace Echoes
{
    public sealed partial class EchoesView
    {
        private readonly StarInkSpace starInk = new StarInkSpace();

        internal int StarInkRevision => starInk.Revision;
        internal StarInkFrame StarArtwork => starInk.Frame;
        internal Rect StarWindow { get; set; } = StarProjection.DefaultWindow;

        internal void RestoreStarArtwork(Journey journey, JourneyCheckpoint checkpoint) =>
            starInk.Restore(journey, checkpoint);

        private void DrawStarStage(Journey j, SpiritFrame frame, bool spatial, bool split, bool calibrating)
        {
            Vector2 center = spatial ? Vector2.Scale(world.ActorScreen, new Vector2(Width, Height)) :
                new Vector2(Width * .5f, Height * .56f);
            float effects = (split ? .36f : .62f) * ProjectionOverlayGain;
            if (!spatial && !split)
                DrawCharacter(frame, center, center, 142, false, 0, 1, true, frame.releaseAge >= 0 ? effects : 0);
            else DrawReleaseRings(frame.releaseAge, center, center, 1, palette[2], effects);
            if (split && calibrating && starInk.Frame.window.width > 0)
                DrawStarWindowGuide(starInk.Frame.window);
            if (j.StarMode == StarDrawingMode.Choosing) return;
            PrepareInterface();
            if (j.StarMode == StarDrawingMode.Guided) DrawStarGuide(j);
            var plate = new Rect(917, 91, 300, 43);
            Paint(plate, new Color(.025f, .041f, .087f, .86f));
            Color color = GUI.contentColor;
            GUI.contentColor = j.StarPointer.Valid ? new Color(.70f, .97f, 1) : new Color(.80f, .83f, .98f);
            string steering = j.StarMode == StarDrawingMode.Guided
                ? EchoesLocale.T("紫光引导", "Violet guide") + $"  ·  {j.Progress:P0}"
                : EchoesLocale.Text(j.StarPointer.Valid ? "食指引导" : "持续巡航") + "  ·  " + j.StarSpeed.ToString("0.00") + " m/s";
            GUI.Label(new Rect(931, 99, 273, 25), steering, body);
            GUI.contentColor = color;
        }

        private void DrawStarGuide(Journey journey)
        {
            StarTip target = journey.StarGuideTarget;
            if (!target.Valid) return;
            Rect canvas = StarProjection.GuideCanvas(starInk.Frame.window);
            Vector2 ScreenPoint(StarTip tip) =>
                Vector2.Scale(StarProjection.GuideStagePoint(tip, canvas), new Vector2(Width, Height));
            Vector2 at = ScreenPoint(target);
            var violet = new Color(.66f, .32f, 1);
            Vector2 preceding = at;
            for (int step = 1; step <= 4; step++)
            {
                Vector2 ahead = ScreenPoint(journey.StarGuideAhead(step * .041f));
                if ((ahead - preceding).sqrMagnitude < 4) break;
                Orb(ahead.x, ahead.y, 7.5f - step * .65f, violet, .50f - step * .078f);
                preceding = ahead;
            }
            float breath = .5f + .5f * Mathf.Sin(journey.Time * 4.5f);
            Orb(at.x, at.y, 25 + 7 * breath, violet, .54f);
            Ripple(at.x, at.y, 17 + 4 * breath, violet, journey.StarGuideReady ? .43f : .81f);
            Orb(at.x, at.y, 8, new Color(.91f,.77f,1), .96f);
        }

        private static void DrawStarWindowGuide(Rect window)
        {
            var area = new Rect(window.x * Width, window.y * Height, window.width * Width, window.height * Height);
            var color = new Color(.57f, .84f, .98f, .58f);
            Paint(new Rect(area.xMin, area.yMin, area.width, 1), color);
            Paint(new Rect(area.xMin, area.yMax, area.width, 1), color);
            Paint(new Rect(area.xMin, area.yMin, 1, area.height), color);
            Paint(new Rect(area.xMax, area.yMin, 1, area.height), color);
        }

        private void DrawStarProjection(SpiritFrame frame, StarInkFrame artwork, Rect area, Vector2 center,
            float size, bool mirror, bool sideways, float extent)
        {
            if (artwork.finaleAge >= FinaleWorldEnd) return;
            float rotation = sideways ? -90 : 0;
            Vector2 tip = default;
            if (artwork.guided || artwork.penMark >= 0 && artwork.marks != null)
            {
                tip = StarProjection.PortraitPoint(artwork.cursor - artwork.Eye, artwork.window, area, mirror, sideways);
                Vector2 hand = PortraitOffset(HandPosition, mirror, rotation);
                var half = sideways ? new Vector2(SpiritRig.HeightScale, SpiritRig.WidthScale) * .5f
                    : new Vector2(SpiritRig.WidthScale, SpiritRig.HeightScale) * .5f;
                size = StarProjection.FitWriter(size, hand, tip, area, half);
                center = tip - hand * size;
            }
            float opacity = 1 - OpeningStoryboard.Ease(1.75f, FinaleWorldEnd, artwork.finaleAge);
            Texture ink = starInk.DrawPortrait(artwork, area, mirror, sideways);
            if (ink != null) Paint(area, new Color(1,1,1,opacity), ink);
            DrawCharacter(frame, center, center, size, mirror, rotation, extent, true, .72f * opacity, opacity);
            if (artwork.guided || artwork.penMark >= 0)
                DrawFinaleFingertip(tip, artwork.finaleAge, Mathf.Min(area.width, area.height) / 620f);
        }
    }
}
