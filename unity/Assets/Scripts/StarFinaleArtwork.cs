using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoes
{
    internal sealed class StarFinaleArtwork : IDisposable
    {
        private const int Width = 1600, Height = 900;
        private static readonly Quaternion GuideSideView = Quaternion.Euler(9, -56, -4);
        private readonly Quaternion printAngle;
        private readonly Vector3 printRight, printUp, printForward;
        private readonly Material material;
        private readonly Mesh paths;
        private readonly CommandBuffer render;
        private readonly RenderTexture canvas;
        private Vector3 printCenter, guideExtents;
        private Vector2 printScale;
        private float wideDistance;
        private float lastSeconds = -1, lastBrightness;
        private bool lastPrint;

        public StarFinaleArtwork(StarInkFrame frame)
        {
            printAngle = frame.guided ? Quaternion.identity : Quaternion.Euler(8, -69, -6);
            printRight = printAngle * Vector3.right;
            printUp = printAngle * Vector3.up;
            printForward = printAngle * Vector3.forward;
            Shader shader = Resources.Load<Shader>("StarSea/FinaleArtwork");
            if (shader == null || !shader.isSupported) return;
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            render = new CommandBuffer { name = "Star Sea finale artwork" };
            canvas = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32) {
                name = "Star Sea celestial print", filterMode = FilterMode.Bilinear
            };
            paths = Build(frame);
        }

        public bool Ready => paths != null;

        private Mesh Build(StarInkFrame frame)
        {
            var locations = new List<Vector3>(4096);
            var tangents = new List<Vector3>(4096);
            var colors = new List<Color32>(4096);
            var widths = new List<Vector2>(4096);
            var indices = new List<int>(8192);
            var samples = new List<Vector3>(4096);
            var bounds = new Bounds(PrintBasis(frame.cursor), Vector3.one * .08f);

            void AddPath(StarTrailArt brush, bool primary)
            {
                if (samples.Count < 2) return;
                int start = locations.Count;
                for (int i = 0; i < samples.Count; i++)
                {
                    Vector3 point = samples[i];
                    bounds.Encapsulate(PrintBasis(point));
                    Vector3 tangent = (samples[Mathf.Min(i + 1, samples.Count - 1)] - samples[Mathf.Max(0, i - 1)]).normalized;
                    float progress = i / (float)(samples.Count - 1);
                    Color tint = primary ? Color.Lerp(new Color(.38f,.80f,1), new Color(1,.78f,.59f), progress) : brush.Pigment(progress);
                    float weight = primary ? 1 : .68f;
                    for (int side = 0; side < 2; side++)
                    {
                        locations.Add(point);
                        tangents.Add(tangent);
                        colors.Add(tint);
                        widths.Add(new Vector2(side, weight));
                    }
                    if (i == 0) continue;
                    int edge = start + (i - 1) * 2;
                    indices.Add(edge); indices.Add(edge + 1); indices.Add(edge + 2);
                    indices.Add(edge + 2); indices.Add(edge + 1); indices.Add(edge + 3);
                }
            }

            if (frame.guided && frame.guidedArtwork != null)
            {
                foreach (StarInkMark stroke in frame.guidedArtwork)
                {
                    if (stroke.points.Count == 1)
                    {
                        // A dot has the size of a nib and stays centered on the recorded touch.
                        samples.Clear();
                        for (int i = 0; i <= 12; i++)
                        {
                            float angle = i * (Mathf.PI / 6);
                            samples.Add(stroke.origin + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * .031f);
                        }
                    }
                    else StarRibbonRenderer.SampleStroke(stroke.points, null, samples);
                    AddPath(null, true);
                }
            }
            else if (frame.archive != null)
            {
                StarRibbonRenderer.SampleStroke(frame.archive, frame.cursor, samples);
                if (samples.Count < 2)
                {
                    samples.Clear();
                    samples.Add(frame.cursor - new Vector3(.12f,.016f,.06f));
                    samples.Add(frame.cursor);
                }
                AddPath(null, true);
            }
            if (frame.archiveMarks != null)
                foreach (StarInkMark mark in frame.archiveMarks)
                {
                    StarTrailArt brush = StarTrailArt.Find(mark.motif);
                    if (brush == null) continue;
                    int detail = frame.archiveMarks.Count > 250 ? 44 : 96;
                    StarRibbonRenderer.SampleBranch(mark, brush, samples, detail);
                    AddPath(brush, false);
                }

            printCenter = printAngle * bounds.center;
            if (frame.guided)
            {
                float uniform = Mathf.Min(1.65f / Mathf.Max(.08f, bounds.size.x),
                    1.40f / Mathf.Max(.08f, bounds.size.y * StarInkSpace.Aspect));
                printScale = new Vector2(uniform, uniform * StarInkSpace.Aspect);
                guideExtents = bounds.extents;
            }
            else
            {
                float width = Mathf.Max(bounds.size.x, 3);
                float height = Mathf.Max(bounds.size.y, .65f);
                printScale = new Vector2(1.72f / width, Mathf.Min(1.40f / height, 11f / width));
            }
            wideDistance = bounds.extents.z + 1.31f * Mathf.Max(bounds.extents.x / (StarInkSpace.Aspect / (2 * StarProjection.Focal)),
                bounds.extents.y * 2 * StarProjection.Focal);

            var mesh = new Mesh { name = "Complete Star Sea ink", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(locations);
            mesh.SetNormals(tangents);
            mesh.SetColors(colors);
            mesh.SetUVs(0, widths);
            mesh.SetTriangles(indices, 0);
            return mesh;
        }

        private Vector3 PrintBasis(Vector3 position) => new Vector3(Vector3.Dot(position, printRight),
            Vector3.Dot(position, printUp), Vector3.Dot(position, printForward));

        public Texture Draw(StarInkFrame frame, float seconds, float brightness, bool print = false)
        {
            if (!Ready) return null;
            if (seconds == lastSeconds && brightness == lastBrightness && print == lastPrint && canvas.IsCreated())
                return canvas;
            lastSeconds = seconds;
            lastBrightness = brightness;
            lastPrint = print;
            float orbit = print ? 1 : OpeningStoryboard.Ease(1.75f, frame.guided ? 5.45f : 7.4f, seconds);
            float paper = print ? 1 : OpeningStoryboard.Ease(frame.guided ? 7.45f : 7.05f, 9.40f, seconds);
            Quaternion rotation = Quaternion.Slerp(Quaternion.identity, printAngle, orbit);
            float distance = wideDistance;
            if (frame.guided)
            {
                float turn = print ? 0 : OpeningStoryboard.Ease(1.90f, 5.38f, seconds) *
                    (1 - OpeningStoryboard.Ease(5.60f, 8.62f, seconds));
                rotation = Quaternion.Slerp(Quaternion.identity, GuideSideView, turn);
                distance = GuideFrameDistance(rotation);
            }
            Vector3 target = Vector3.Lerp(frame.cursor, printCenter, orbit);
            float radius = Mathf.Lerp(StarInkSpace.PerformerDepth, distance, orbit);
            Vector3 forward = rotation * Vector3.forward;
            Vector3 eye = target - forward * radius;
            float gain = Mathf.Lerp(.66f, brightness, OpeningStoryboard.Ease(9.10f, 12f, seconds));
            material.SetColor("_Mood", new Color(paper, gain, orbit, print ? 1 : 0));
            material.SetVector("_Eye", eye);
            material.SetVector("_ViewRight", rotation * Vector3.right);
            material.SetVector("_ViewUp", rotation * Vector3.up);
            material.SetVector("_ViewForward", forward);
            material.SetVector("_PrintCenter", printCenter);
            material.SetVector("_PrintRight", printRight * printScale.x);
            material.SetVector("_PrintUp", printUp * printScale.y);
            float finishedWidth = frame.guided ? .0095f : .0078f;
            material.SetVector("_Ink", new Vector4(StarProjection.Focal * 2 / StarInkSpace.Aspect, StarProjection.Focal * 2,
                StarInkSpace.Aspect, Mathf.Lerp(.012f, finishedWidth, paper)));
            var previous = RenderTexture.active;
            Graphics.Blit(Texture2D.blackTexture, canvas, material, 0);
            if (paths.vertexCount > 0)
            {
                render.Clear();
                render.SetRenderTarget(canvas);
                render.DrawMesh(paths, Matrix4x4.identity, material, 0, 1);
                Graphics.ExecuteCommandBuffer(render);
            }
            RenderTexture.active = previous;
            return canvas;
        }

        private float GuideFrameDistance(Quaternion view)
        {
            float Extent(Vector3 axis) => Vector3.Dot(guideExtents,
                new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z)));
            float halfWidth = Extent(view * Vector3.right), halfHeight = Extent(view * Vector3.up);
            float safe = Extent(view * Vector3.forward) +
                1.35f * Mathf.Max(halfWidth / StarInkSpace.Aspect, halfHeight) * 2 * StarProjection.Focal;
            return Mathf.Max(StarInkSpace.PerformerDepth * 1.15f, safe);
        }

        public byte[] MakePng(StarInkFrame frame)
        {
            if (!Ready) return null;
            Draw(frame, Journey.StarFinaleDuration, 1.08f, true);
            var before = RenderTexture.active;
            var pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            RenderTexture.active = canvas;
            pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            pixels.Apply();
            RenderTexture.active = before;
            byte[] png = pixels.EncodeToPNG();
            UnityEngine.Object.Destroy(pixels);
            return png;
        }

        public void Dispose()
        {
            render?.Dispose();
            if (canvas != null) { canvas.Release(); UnityEngine.Object.Destroy(canvas); }
            if (paths != null) UnityEngine.Object.Destroy(paths);
            if (material != null) UnityEngine.Object.Destroy(material);
        }
    }
}
