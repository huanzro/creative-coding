/* ARTISTIC RATIONALE
 * Trail signs introduce the rules where the player can use them. Wood, brass and short inscriptions
 * keep the guidance in the forest and the archive, with the machine route still inviting exploration.
 */
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoes
{
    internal sealed partial class WorldSet
    {
        private enum TrailGuide
        {
            Collect, Avoid, Creatures, EmptyReserve, Rescue, Fork, MachineWelcome, MachineQuestion, Gate,
            MazeWelcome, MazeMap, MazePlanting, HeartPlanting, RuinItems, RuinChest
        }

        private sealed class GuideSign
        {
            public Transform Root;
            public TextMesh Lettering;
            public MeshRenderer LettersRenderer;
            public Vector2 Size;
            public Vector3 LettersCenter;
        }

        private static readonly string[,] GuideCopy =
        {
            { "收集黄色萤火\n它们会一路跟随你", "Collect yellow fireflies\nThey travel with you" },
            { "躲避红色萤火\n碰到会失去一只黄萤", "Avoid red fireflies\nA hit costs one yellow light" },
            { "小心藏着的怪物\n树冠有蛛网，地底有食人花", "Beware of hidden creatures\nWebs above, hungry flowers below" },
            { "沿路补充黄色萤火\n耗尽会回到森林起点", "Collect more yellow fireflies\nRunning out sends you back" },
            { "被蜘蛛或食人花抓住时\n消耗一只黄色萤火脱困", "Caught by a spider or a hungry flower?\nSpend one yellow firefly to escape." },
            { "一片树林里分出两条路，\n而我选了人少的一条", "Two paths diverged in a forest,\nand I chose the one less traveled." },
            { "欢迎来到机械林地", "Welcome to the Machine Grove" },
            { "机器真的都是对的吗？", "Are machines always right?" },
            { "一扇门挡住了去路\n想办法过去", "A gate blocks the path\nFind a way past it" },
            { "欢迎来到森林迷宫", "Welcome to the Forest Maze" },
            { "进入三层迷宫后先看地图\n地图只显示 10 秒", "Read the map on entering the maze\nIt is visible for only 10 seconds" },
            { "给上、下两个光位种光\n靠近光位，张手持续发声", "Plant at both the high and low sites\nOpen your hand and sustain a sound" },
            { "在心脏中央种光\n靠近光位，张手持续发声", "Plant a light in the machine's heart\nOpen your hand and sustain a sound" },
            { "收集藏品，换取金币\n心脏 3 · 大脑 4\n手机 5 · 电脑 6", "Collect items worth coins\nHeart 3 · Brain 4\nPhone 5 · Computer 6" },
            { "靠近物品自动拾取\n靠近发光的宝箱\n触碰右侧感应区打开",
              "Move close to collect items\nApproach a glowing chest\nTouch the right sensor to open it" }
        };

        private readonly GuideSign[] guideSigns = new GuideSign[GuideCopy.GetLength(0)];
        private GuideSign ruinGalleryNameplate, machineDoorNameplate;
        private static readonly string[] ChineseGalleries = { "石灰岩引水廊", "靛蓝观测厅", "暖铜铸造厅", "绿水书库", "紫晶镜廊", "矿石暗室" };
        private Font guideFont;

        public void DrawGuideSigns(Journey journey, bool forest, bool ruins)
        {
            if (forest)
            {
                bool path = journey.Branch == ForestBranch.Shared;
                SetForestSign(journey, TrailGuide.Collect, 7, -2.52f, path);
                SetForestSign(journey, TrailGuide.Avoid, 13, 2.48f, path);
                SetForestSign(journey, TrailGuide.Creatures, 22, -2.48f, path);
                SetForestSign(journey, TrailGuide.EmptyReserve, 30, 2.48f, path);
                SetForestSign(journey, TrailGuide.Rescue, 33, -2.52f, path);
                SetForestSign(journey, TrailGuide.Fork, 108.5f, 0, path);
                bool right = journey.Branch == ForestBranch.Right;
                SetForestSign(journey, TrailGuide.MachineWelcome, 121, 2.10f, right);
                SetForestSign(journey, TrailGuide.MachineQuestion, 145, -2.2f, right);
                SetForestSign(journey, TrailGuide.Gate, Journey.MachineDoorDepth - 4.2f, 2.1f, right);
                if (right && machineDoorNameplate != null)
                    SetGuideCopy(machineDoorNameplate, EchoesLocale.T("选择一扇门", "Choose a door"));
                bool leftApproach = journey.LeftMazeApproach;
                SetForestSign(journey, TrailGuide.MazeWelcome, Journey.MazeEntranceDepth - 6.4f, 1.94f, leftApproach);
                SetForestSign(journey, TrailGuide.MazeMap, Journey.MazeEntranceDepth - 2.45f, -1.35f, leftApproach);
                SetForestSign(journey, TrailGuide.HeartPlanting, Journey.MachineHeartDepth + 2.2f, 1.63f,
                    right && journey.Phase == Stage.ForestPlanting);
                bool atRoots = journey.AtMazeRoots && journey.Phase == Stage.ForestPlanting;
                if (atRoots)
                {
                    Quaternion heading = Quaternion.Euler(0, journey.ForestMaze.RootHeading, 0);
                    SetGuideSign(TrailGuide.MazePlanting, MazeRootCenter(journey) + heading * new Vector3(-1.52f, 0, 2.24f), heading);
                }
                else HideGuideSign(TrailGuide.MazePlanting);
            }
            else
                for (int i = 0; i < (int)TrailGuide.RuinItems; i++) HideGuideSign((TrailGuide)i);

            bool exploring = ruins && journey.Phase == Stage.RuinExplore;
            bool arriving = ruins && RuinArrivalVisible(journey);
            int room = arriving ? journey.RuinEntrance.TargetRoom : journey.RuinRoomId;
            Vector3 offset = arriving ? ruinArrivalOffset : Vector3.zero;
            SetRuinGuide(TrailGuide.RuinItems, 2.05f, -2.18f, journey, 0, offset, room == 0 && (exploring || arriving));
            SetRuinGuide(TrailGuide.RuinChest, room == 0 ? 4.1f : 2.25f, room == 0 ? 2.13f : 2.84f,
                journey, room, offset, exploring || arriving);
            DrawRuinGalleryNameplate(journey,ruins);
        }

        private void DrawRuinGalleryNameplate(Journey journey,bool ruins)
        {
            bool arriving=ruins && RuinArrivalVisible(journey);
            int room=arriving ? journey.RuinEntrance.TargetRoom : journey.RuinRoomId;
            if(!ruins || room==0 || journey.RuinRetryState!=RuinRetryPhase.Inactive ||
                journey.Phase==Stage.RuinTransfer && !arriving)
            {
                if(ruinGalleryNameplate!=null) ruinGalleryNameplate.Root.gameObject.SetActive(false);
                return;
            }
            int style=journey.RuinRoomStyleFor(room);
            var road=RuinTrack.Frame(room,journey.RuinRoomLengthFor(room),2.25f);
            string copy=room==RuinAtlas.ExitRoom ? EchoesLocale.T("往日边缘","The Far Archive") :
                EchoesLocale.T(ChineseGalleries[style],GalleryNames[style]);
            if(ruinGalleryNameplate==null) ruinGalleryNameplate=BuildGuideSign("Gallery nameplate",new Vector2(2.52f,.78f));
            ruinGalleryNameplate.Root.SetPositionAndRotation(road.Point(-2.84f,0)+Vector3.up*RuinY+
                (arriving ? ruinArrivalOffset : Vector3.zero),road.Rotation);
            ruinGalleryNameplate.Root.gameObject.SetActive(true);
            SetGuideCopy(ruinGalleryNameplate,copy);
        }

        private GuideSign BuildRuinJunctionGuide(Transform parent, int room, float length, RuinPortal portal)
        {
            bool upper = portal.Direction == RuinDirection.Upper;
            // The climbing lights should lead on from the sign without crossing its face.
            float lead = upper ? RuinVaultLightLead + RuinTrack.DepthForMetres(room, length, 1.65f) :
                RuinTrack.DepthForMetres(room, length, 10.4f);
            float depth = portal.Depth - lead;
            var road = RuinTrack.Frame(room, length, depth);
            int side = upper ? -1 : portal.Direction == RuinDirection.Lower ? 1 : portal.Lane;
            var sign = BuildGuideSign("Passage direction guide " + portal.Id, new Vector2(2.92f, 1.16f), panelY: upper ? 3.18f : 2.58f,
                parent: parent, ownedMeshes: ruinSpatialMeshes);
            sign.Root.localPosition = road.Point(side * 3.25f, 0);
            sign.Root.localRotation = road.Rotation * Quaternion.Euler(0, side * 16, 0);
            return sign;
        }

        private void UpdateRuinJunctionGuides(RuinEnvelope envelope, int room, float length, float depth, bool show)
        {
            float hiddenReveal = RuinTrack.DepthForMetres(room, length, 20f);
            foreach (var (portal, sign) in envelope.JunctionGuides)
            {
                // Hidden routes only get a readable marker once the player reaches the nearby gallery stretch.
                bool visible = show && (!portal.Hidden || Mathf.Abs(RuinTrack.Offset(portal.Depth, depth, length)) < hiddenReveal);
                sign.Root.gameObject.SetActive(visible);
                if (!visible) continue;
                string copy = portal.Direction switch
                {
                    RuinDirection.Left => EchoesLocale.T("← 左侧子隧道\n持续触碰左侧感应区", "← Left passage\nHold the left sensor"),
                    RuinDirection.Right => EchoesLocale.T("→ 右侧子隧道\n持续触碰右侧感应区", "→ Right passage\nHold the right sensor"),
                    RuinDirection.Upper => EchoesLocale.T("↑ 上层子隧道\n握拳后张手上升", "↑ Upper passage\nOpen your fist to rise"),
                    _ => EchoesLocale.T("↓ 下层子隧道\n下降时进入", "↓ Lower passage\nDescend to enter")
                };
                SetGuideCopy(sign, copy);
            }
        }

        private void SetForestSign(Journey journey, TrailGuide guide, float depth, float side, bool show)
        {
            if (!show) { HideGuideSign(guide); return; }
            float grade = (journey.ForestCenterAt(depth + .1f) - journey.ForestCenterAt(depth - .1f)) / .2f;
            Quaternion heading = Quaternion.Euler(0, Mathf.Atan(grade) * Mathf.Rad2Deg, 0);
            Vector3 at = ForestPoint(journey, 0, depth, 0) - Vector3.up * .54f;
            at.x = journey.ForestCenterAt(depth);
            at += heading * Vector3.right * side;
            if (guide == TrailGuide.HeartPlanting) at.y = ForestPoint(journey, 0, Journey.MachineHeartDepth, 0).y - .54f;
            SetGuideSign(guide, at, heading * Quaternion.Euler(0, side * 7, 0));
        }

        private void SetRuinGuide(TrailGuide guide, float depth, float side, Journey journey, int room, Vector3 offset, bool show)
        {
            if (!show) { HideGuideSign(guide); return; }
            var road = RuinTrack.Frame(room, journey.RuinRoomLengthFor(room), depth);
            SetGuideSign(guide, road.Point(side, 0) + Vector3.up * RuinY + offset, road.Rotation);
        }

        private void HideGuideSign(TrailGuide guide)
        {
            int index = (int)guide;
            if (guideSigns[index] != null) guideSigns[index].Root.gameObject.SetActive(false);
        }

        private void SetGuideSign(TrailGuide guide, Vector3 at, Quaternion heading)
        {
            int index = (int)guide;
            Vector2 size = guide switch
            {
                TrailGuide.Fork => new Vector2(3.87f, 1.46f),
                TrailGuide.Rescue or TrailGuide.MazePlanting or TrailGuide.HeartPlanting => new Vector2(3.18f, 1.12f),
                TrailGuide.RuinItems => new Vector2(2.72f, 1.56f),
                TrailGuide.RuinChest => new Vector2(3.18f, 1.47f),
                _ => new Vector2(2.64f, 1.05f)
            };
            float height = guide switch
            {
                TrailGuide.Fork => 3.24f,
                TrailGuide.MachineWelcome => 2.12f,
                TrailGuide.RuinItems => 1.44f,
                _ => 1.76f
            };
            GuideSign sign = guideSigns[index] ?? (guideSigns[index] = BuildGuideSign("Trail guide · " + guide, size, height, guide == TrailGuide.Fork));
            sign.Root.SetPositionAndRotation(at, heading);
            sign.Root.gameObject.SetActive(true);
            string copy = GuideCopy[index, EchoesLocale.English ? 1 : 0];
            SetGuideCopy(sign,copy);
        }

        private void SetGuideCopy(GuideSign sign,string copy)
        {
            if (sign.Lettering.text == copy) return;
            guideFont.RequestCharactersInTexture(copy, sign.Lettering.fontSize, sign.Lettering.fontStyle);
            sign.Lettering.text = copy;
            Bounds measured = sign.LettersRenderer.localBounds;
            float fit = Mathf.Min((sign.Size.x - .40f) / Mathf.Max(.001f, measured.size.x),
                (sign.Size.y - .26f) / Mathf.Max(.001f, measured.size.y));
            float scale = Mathf.Min(1.35f, fit);
            sign.Lettering.transform.localScale = Vector3.one * scale;
            sign.Lettering.transform.localPosition = sign.LettersCenter - measured.center * scale;
        }

        private GuideSign BuildGuideSign(string name, Vector2 size, float panelY = 1.76f, bool fork = false,
            Transform parent = null, List<Mesh> ownedMeshes = null)
        {
            var node = Group(name, parent != null ? parent : lowerWorld.transform);
            var panel = new WorldMesh(ownedMeshes ?? meshes);
            Color board = new Color(.115f, .078f, .055f);
            Color brass = new Color(.66f, .46f, .23f);
            Vector3 face = new Vector3(0, panelY, 0);
            panel.Box(face, new Vector3(size.x, size.y, .126f), Quaternion.identity, board);
            foreach (int side in new[] { -1, 1 })
            {
                float stake = size.x * (fork ? .46f : .33f) * side;
                if (panelY > 0)
                    panel.Box(new Vector3(stake, panelY * .43f, .062f), new Vector3(.085f, panelY * 1.04f, .13f), Quaternion.identity, board);
                panel.Box(face + new Vector3(0, side * (size.y * .5f - .055f), -.068f), new Vector3(size.x - .09f, .024f, .015f), Quaternion.identity, brass);
                panel.Box(face + new Vector3(side * (size.x * .5f - .056f), 0, -.068f), new Vector3(.021f, size.y - .10f, .014f), Quaternion.identity, brass);
                if (fork)
                {
                    Vector3 arrow = face + new Vector3(side * 1.36f, -.45f, -.078f);
                    panel.Box(arrow, new Vector3(.31f, .036f, .012f), Quaternion.identity, brass);
                    Vector3 head = arrow + Vector3.right * side * .13f;
                    panel.Triangle(head + Vector3.up * .084f, head - Vector3.up * .084f,
                        head + Vector3.right * side * .125f, brass);
                }
            }
            Light(RuinPiece("Wood and brass guide", panel.Finish("Guide plaque"), glow, node).GetComponent<MeshRenderer>(),
                Color.white, .40f, excludeBloom: true);

            return BuildGuideLettering(node, new Vector2(size.x, size.y - (fork ? .32f : 0)),
                face + new Vector3(0, fork ? .13f : 0, -.109f));
        }

        private GuideSign BuildGuideLettering(Transform node, Vector2 size, Vector3 center)
        {
            var textNode = Group("Trail guide lettering", node);
            textNode.localPosition = center;
            var lettering = textNode.gameObject.AddComponent<TextMesh>();
            const int glyphSize = 88;
            if (guideFont == null)
            {
                guideFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "PingFang SC", "Arial" }, glyphSize);
                Shader ink = Resources.Load<Shader>("EchoesGuideInk");
                if (ink != null && ink.isSupported) guideFont.material.shader = ink;
            }
            lettering.font = guideFont;
            lettering.fontSize = glyphSize;
            lettering.fontStyle = FontStyle.Bold;
            lettering.characterSize = .093f * 58 / glyphSize;
            lettering.anchor = TextAnchor.MiddleCenter;
            lettering.alignment = TextAlignment.Center;
            lettering.color = new Color(1f, .98f, .90f);
            var renderer = textNode.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = guideFont.material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return new GuideSign { Root = node, Lettering = lettering, LettersRenderer = renderer, Size = size,
                LettersCenter = center };
        }
    }
}
