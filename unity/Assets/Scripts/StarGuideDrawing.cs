/* ARTISTIC RATIONALE
 * The machine suggests a few places to visit. The visitor supplies every line between them.
 * A route climbs through depth, and the same hand-drawn lines meet again in the final projection.
 */
using System;
using System.Collections.Generic;

namespace Echoes
{
    [Serializable]
    public struct StarGuideSample
    {
        public float x, y, depth;
        public int stroke;

        internal StarGuideSample(StarTip tip, float depth, int stroke)
        {
            x = tip.X;
            y = tip.Y;
            this.depth = depth;
            this.stroke = stroke;
        }
    }

    internal readonly struct StarGuideWaypoint
    {
        public readonly StarTip Tip;
        public readonly int Stroke;
        public readonly bool StartsStroke, IsDot;

        public StarGuideWaypoint(StarTip tip, int stroke, bool startsStroke, bool isDot)
        {
            Tip = tip;
            Stroke = stroke;
            StartsStroke = startsStroke;
            IsDot = isDot;
        }
    }

    internal sealed class StarGuideDrawing
    {
        private const float XScale = .0041f, YScale = .0084f;

        public StarGuideWaypoint[] Waypoints { get; }

        private StarGuideDrawing(params StarTip[][] strokes)
        {
            var waypoints = new List<StarGuideWaypoint>();
            for (int stroke = 0; stroke < strokes.Length; stroke++)
                for (int i = 0; i < strokes[stroke].Length; i++)
                    waypoints.Add(new StarGuideWaypoint(strokes[stroke][i], stroke, i == 0, strokes[stroke].Length == 1));
            Waypoints = waypoints.ToArray();
        }

        public static float DistanceSquared(StarTip a, StarTip b)
        {
            float x = (a.X - b.X) * (YScale / XScale), y = a.Y - b.Y;
            return x * x + y * y;
        }

        // Only landmarks are authored. Every point between them comes from the player's hand.
        // The ordering of the nine drawings is used by existing saved games.
        private static readonly StarGuideDrawing[] Drawings =
        {
            // Smile
            new StarGuideDrawing(Oval(50, 50, 38, 38), Path(36,42), Path(64,42),
                Path(31,59, 39,67, 50,71, 61,67, 69,59)),
            // Wink
            new StarGuideDrawing(Oval(50, 50, 38, 38), Path(35,42),
                Path(56,44, 64,39, 73,43), Path(33,61, 45,70, 59,67, 71,57)),
            // Whale with a spout
            new StarGuideDrawing(Path(13,49, 22,35, 42,29, 61,35, 77,45, 89,35, 96,34, 86,50,
                    96,64, 86,64, 77,55, 63,65, 46,73, 27,70, 17,61, 13,49),
                Path(31,45), Path(16,55, 23,59, 32,56), Path(44,27, 39,19, 30,17), Path(46,26, 48,17, 56,13)),
            // Cat
            new StarGuideDrawing(Path(33,34, 16,14, 19,43, 15,59, 22,74, 36,81, 50,84, 65,81, 79,74,
                    85,59, 81,43, 84,14, 67,34, 50,29, 33,34),
                Path(34,53), Path(66,53), Path(44,63, 50,68, 56,63, 44,63), Path(17,65, 6,62), Path(83,65, 94,62)),
            // Rabbit
            new StarGuideDrawing(Path(34,43, 27,26, 28,12, 36,8, 44,23, 46,38, 54,38, 56,23, 64,8,
                    72,12, 73,26, 66,43, 79,54, 81,68, 70,82, 50,88, 30,82, 19,68, 21,54, 34,43),
                Path(36,60), Path(64,60), Path(43,70, 50,76, 57,70)),
            // Fish
            new StarGuideDrawing(Path(11,52, 25,38, 47,33, 65,39, 75,46, 92,34, 89,52,
                    92,70, 75,58, 64,66, 47,71, 25,66, 11,52), Path(29,50), Path(42,41, 48,52, 42,63)),
            // Apple
            new StarGuideDrawing(Path(50,31, 38,25, 25,30, 17,44, 21,65, 30,81, 42,86, 50,82,
                    59,86, 71,81, 79,65, 83,44, 75,30, 62,25, 50,31),
                Path(50,32, 48,20, 51,12), Path(51,23, 60,14, 72,11, 65,22, 51,23)),
            // Pear
            new StarGuideDrawing(Path(50,21, 61,26, 67,41, 79,58, 82,74, 72,86, 50,92,
                    28,86, 18,74, 21,58, 33,41, 39,26, 50,21),
                Path(50,22, 52,13, 58,7), Path(52,17, 44,10, 34,10, 41,18, 52,17)),
            // Strawberry
            new StarGuideDrawing(Path(50,30, 36,24, 23,28, 16,39, 19,54, 34,75, 50,90,
                    66,75, 81,54, 84,39, 77,28, 64,24, 50,30),
                Path(32,29, 28,18, 40,23, 50,13, 60,23, 72,18, 68,29),
                Path(35,48), Path(50,43), Path(65,48), Path(44,62), Path(57,62), Path(50,74))
        };

        public static int Count => Drawings.Length;
        public static StarGuideDrawing Get(int id) => (uint)id < Drawings.Length ? Drawings[id] : null;

        private static StarTip[] Oval(float x, float y, float rx, float ry)
        {
            const int landmarks = 12;
            var points = new StarTip[landmarks + 1];
            for (int i = 0; i < landmarks; i++)
            {
                double angle = 2 * Math.PI * i / landmarks - Math.PI / 2;
                points[i] = ToTip(x + rx * (float)Math.Cos(angle), y + ry * (float)Math.Sin(angle));
            }
            points[landmarks] = points[0];
            return points;
        }

        private static StarTip[] Path(params int[] coordinates)
        {
            var points = new StarTip[coordinates.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = ToTip(coordinates[2 * i], coordinates[2 * i + 1]);
            return points;
        }

        private static StarTip ToTip(float x, float y) => new StarTip(.5f + (x - 50) * XScale, .5f + (y - 50) * YScale);
    }
}
