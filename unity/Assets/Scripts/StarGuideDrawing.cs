using System;

namespace Echoes
{
    // Shapes are authored on a square. The raw hand input covers a wider area, so
    // both axes are converted to the same physical scale before measuring the route.
    internal sealed class StarGuideStroke
    {
        private const float XScale = .0041f, YScale = .0084f;
        private readonly StarTip[] points;
        private readonly float[] lengths;
        public float Length => lengths[lengths.Length - 1];

        private StarGuideStroke(StarTip[] points)
        {
            this.points = points;
            lengths = new float[points.Length];
            for (int i = 1; i < points.Length; i++)
                lengths[i] = lengths[i - 1] + (float)Math.Sqrt(DistanceSquared(points[i], points[i - 1]));
        }

        public static float DistanceSquared(StarTip a, StarTip b)
        {
            float x = (a.X - b.X) * (YScale / XScale), y = a.Y - b.Y;
            return x * x + y * y;
        }

        public StarTip At(float distance)
        {
            if (distance <= 0) return points[0];
            if (distance >= Length) return points[points.Length - 1];
            int right = Array.BinarySearch(lengths, distance);
            if (right >= 0) return points[right];
            right = ~right;
            int left = right - 1;
            float t = (distance - lengths[left]) / (lengths[right] - lengths[left]);
            return new StarTip(points[left].X + (points[right].X - points[left].X) * t,
                points[left].Y + (points[right].Y - points[left].Y) * t);
        }

        public static StarGuideStroke Oval(float x, float y, float rx, float ry)
        {
            int segments = rx > 10 ? 64 : 18;
            var samples = new StarTip[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                double angle = -Math.PI * .5 + Math.PI * 2 * i / segments;
                samples[i] = ToTip(x + rx * (float)Math.Cos(angle), y + ry * (float)Math.Sin(angle));
            }
            return new StarGuideStroke(samples);
        }

        public static StarGuideStroke Path(params int[] coordinates)
        {
            const int segments = 6;
            int count = coordinates.Length / 2;
            var samples = new StarTip[(count - 1) * segments + 1];
            bool closed = coordinates[0] == coordinates[coordinates.Length - 2] &&
                coordinates[1] == coordinates[coordinates.Length - 1];
            for (int i = 0; i < count - 1; i++)
            {
                int before = i > 0 ? i - 1 : closed ? count - 2 : 0;
                int after = i + 2 < count ? i + 2 : closed ? 1 : count - 1;
                for (int j = 0; j < segments; j++)
                {
                    float t = j / (float)segments;
                    samples[i * segments + j] = ToTip(Axis(0), Axis(1));
                    float Axis(int offset)
                    {
                        float a = coordinates[before * 2 + offset], b = coordinates[i * 2 + offset];
                        float c = coordinates[(i + 1) * 2 + offset], d = coordinates[after * 2 + offset];
                        return .5f * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t
                            + (3 * b - a - 3 * c + d) * t * t * t);
                    }
                }
            }
            samples[samples.Length - 1] = ToTip(coordinates[coordinates.Length - 2], coordinates[coordinates.Length - 1]);
            return new StarGuideStroke(samples);
        }

        private static StarTip ToTip(float x, float y) => new StarTip(.5f + (x - 50) * XScale, .5f + (y - 50) * YScale);
    }

    internal sealed class StarGuideDrawing
    {
        public StarGuideStroke[] Strokes { get; }
        public float Length { get; }

        private StarGuideDrawing(params StarGuideStroke[] strokes)
        {
            Strokes = strokes;
            foreach (var stroke in strokes) Length += stroke.Length;
        }

        public float Progress(int stroke, float offset)
        {
            for (int i = 0; i < stroke; i++) offset += Strokes[i].Length;
            return offset / Length;
        }

        // The array order is part of the save format. Append new designs at the end.
        private static readonly StarGuideDrawing[] Drawings =
        {
            // Smile
            new StarGuideDrawing(Oval(50, 50, 38, 38), Oval(36, 42, 2, 3), Oval(64, 42, 2, 3),
                Path(31,59, 38,66, 50,70, 62,66, 69,59)),
            // Wink
            new StarGuideDrawing(Oval(50, 50, 38, 38), Oval(35, 42, 2, 3),
                Path(57,44, 64,39, 72,43), Path(34,62, 46,70, 59,67, 70,57)),
            // Whale with a spout
            new StarGuideDrawing(Path(13,49, 17,39, 29,32, 44,30, 59,35, 71,43, 79,45, 86,36, 95,34,
                    92,44, 85,50, 92,56, 96,64, 86,64, 77,55, 69,57, 60,67, 46,73, 30,71, 18,64, 13,49),
                Oval(31, 46, 2, 2.5f), Path(15,55, 22,59, 30,57), Path(44,27, 39,19, 30,17),
                Path(45,26, 47,16, 54,13)),
            // Cat
            new StarGuideDrawing(Path(33,34, 21,16, 16,14, 16,26, 19,43, 15,57, 18,70, 31,80, 50,84,
                    69,80, 82,70, 85,57, 81,43, 84,26, 84,14, 79,16, 67,34, 50,29, 33,34),
                Oval(34, 53, 2, 3), Oval(66, 53, 2, 3), Path(44,63, 50,67, 56,63, 44,63),
                Path(17,65, 6,62), Path(83,65, 94,62)),
            // Rabbit
            new StarGuideDrawing(Path(34,43, 27,28, 26,13, 32,8, 40,12, 45,25, 46,38, 54,38, 55,25, 60,12,
                    68,8, 74,13, 73,28, 66,43, 77,50, 82,64, 76,78, 63,86, 50,88, 37,86, 24,78, 18,64, 23,50, 34,43),
                Oval(36, 60, 2, 3), Oval(64, 60, 2, 3), Path(44,71, 50,75, 56,71)),
            // Fish
            new StarGuideDrawing(Path(11,52, 20,42, 34,34, 50,34, 66,40, 75,46, 91,35, 92,43, 88,52,
                    92,61, 91,69, 75,58, 66,64, 50,70, 34,70, 20,62, 11,52),
                Oval(29, 50, 2, 3), Path(42,41, 48,52, 42,63)),
            // Apple
            new StarGuideDrawing(Path(50,31, 40,26, 26,30, 17,42, 18,60, 26,78, 39,86, 50,82,
                    61,86, 74,78, 82,60, 83,42, 74,30, 60,26, 50,31),
                Path(50,32, 48,19, 51,13), Path(50,23, 58,13, 71,12, 64,23, 50,23)),
            // Pear
            new StarGuideDrawing(Path(50,21, 61,25, 67,39, 74,51, 82,64, 82,75, 74,84, 61,89,
                    50,91, 37,89, 24,83, 17,74, 18,63, 26,50, 33,38, 39,25, 50,21),
                Path(50,22, 52,13, 57,8), Path(52,17, 43,10, 34,10, 41,18, 52,17)),
            // Strawberry
            new StarGuideDrawing(Path(50,30, 39,24, 27,26, 17,34, 16,46, 24,62, 35,76, 45,87,
                    50,90, 55,87, 65,76, 76,62, 84,46, 83,34, 73,26, 61,24, 50,30),
                Path(32,29, 28,18, 38,19, 46,25, 50,13, 54,25, 62,19, 72,18, 68,29),
                Path(34,46, 36,50), Path(50,43, 50,48), Path(66,46, 64,50),
                Path(44,61, 45,65), Path(56,61, 55,65), Path(50,72, 50,75))
        };

        public static int Count => Drawings.Length;
        public static StarGuideDrawing Get(int id) => (uint)id < Drawings.Length ? Drawings[id] : null;
        private static StarGuideStroke Oval(float x, float y, float rx, float ry) => StarGuideStroke.Oval(x, y, rx, ry);
        private static StarGuideStroke Path(params int[] points) => StarGuideStroke.Path(points);
    }
}
