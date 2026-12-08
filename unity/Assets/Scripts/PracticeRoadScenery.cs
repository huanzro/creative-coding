/* ARTISTIC RATIONALE
 * The road, perspective and shadows are spatial, but its scenery is built like a paper stage.
 * The first cinematic lets the light move through the paper and reveal the living forest beyond.
 */
using UnityEngine;

namespace Echoes
{
    internal sealed partial class WorldSet
    {
        private const float PracticeSpan = 54;
        private const int PracticeSlots = 6, PaperVariants = 3;
        internal const float PracticePeriod = PracticeSpan * PaperVariants;
        private Transform practiceRoad;
        private Material practicePaper;
        private readonly Transform[] practiceChunks = new Transform[PracticeSlots];
        private readonly MeshRenderer[] practiceGrounds = new MeshRenderer[PracticeSlots];
        private readonly MeshFilter[] paperFilters = new MeshFilter[PracticeSlots];
        private readonly Mesh[] paperVariants = new Mesh[PaperVariants];
        private readonly MaterialPropertyBlock practiceTexture = new MaterialPropertyBlock();
        private Vector3 practiceTextureOrigin;
        private static readonly int PaperMotion = Shader.PropertyToID("_EchoesPaperMotion");

        internal static float PracticeCenter(float depth) => .91f*Mathf.Sin(depth*(2*Mathf.PI/PracticeSpan));

        internal static float PracticeGround(float x,float depth)
        {
            float arc=depth*(2*Mathf.PI/PracticeSpan);
            float verge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.6f,14.5f,Mathf.Abs(x-PracticeCenter(depth))));
            return -.17f+.135f*Mathf.Sin(arc)+.060f*Mathf.Sin(arc*3+.22f*x)+
                verge*(.54f+.45f*Mathf.Cos(arc*2-x*.12f))+.036f*Mathf.Sin(x*.66f+4*arc);
        }

        internal static Vector3 PracticePoint(float lane,float depth,float altitude)
        {
            float x=PracticeCenter(depth)+lane*2.14f;
            return new Vector3(x,PracticeGround(x,depth)+.49f+2.64f*altitude,depth);
        }

        internal void DrawPracticeRoad(bool visible,float depth,Vector3 offset,float origin,float time,float unfold)
        {
            if (!visible)
            {
                if (practiceRoad!=null) practiceRoad.gameObject.SetActive(false);
                return;
            }
            if (practiceRoad==null) BuildPracticeRoad();
            practiceRoad.gameObject.SetActive(true);
            practiceRoad.localPosition=offset;
            Vector3 textureOrigin=offset-Vector3.forward*origin;
            if (practiceTextureOrigin!=textureOrigin)
            {
                practiceTextureOrigin=textureOrigin;
                practiceTexture.SetVector(RuinTextureOrigin,textureOrigin);
                foreach (var ground in practiceGrounds) ground.SetPropertyBlock(practiceTexture);
            }
            if (practicePaper!=null)
                practicePaper.SetVector(PaperMotion,new Vector4(time,unfold,depth,offset.z));
            int first=Mathf.FloorToInt(depth/PracticeSpan)-1;
            for (int slice=first;slice<first+PracticeSlots;slice++)
            {
                int slot=WrapPracticeIndex(slice,PracticeSlots);
                practiceChunks[slot].localPosition=Vector3.forward*(slice*PracticeSpan);
                paperFilters[slot].sharedMesh=paperVariants[WrapPracticeIndex(slice,PaperVariants)];
            }
        }

        private static int WrapPracticeIndex(int index,int count) => (index%count+count)%count;

        internal void ShowPracticeOpeningPass(bool paper)
        {
            practiceRoad.gameObject.SetActive(paper);
            lowerWorld.SetActive(!paper);
            starBackdrop.gameObject.SetActive(!paper);
            starCompass.gameObject.SetActive(!paper);
            if (openingArchive!=null) openingArchive.gameObject.SetActive(!paper);
        }

        private void BuildPracticeRoad()
        {
            practiceRoad=Group("Paper Grove · 3D road and planar scenery",root.transform);
            var floor=Geometry();
            const int rows=84;
            // Sample one hidden row on either end so adjacent tiles have the same edge normals.
            floor.Surface(66,rows+2,(column,row)=>
            {
                float x=(column-33)*.87f, z=(row-1)*(PracticeSpan/rows);
                return new Vector3(x,PracticeGround(x,z),z);
            },point=>
            {
                float arc=point.z*(2*Mathf.PI/PracticeSpan);
                float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.55f,4.5f,Mathf.Abs(point.x-PracticeCenter(point.z))));
                float grain=.94f+.10f*Mathf.Cos(arc*12-point.x*.79f)+.09f*Mathf.Sin(arc*31+point.x*1.93f);
                var path=new Color(.48f,.394f,.278f);
                var bank=new Color(.222f,.363f,.291f);
                return WorldMesh.Shade(Color.Lerp(path,bank,edge),grain);
            },point=>point.z<0 || point.z>PracticeSpan);
            Mesh road=floor.Finish("Continuous rolling soil and path");

            Shader shader=Resources.Load<Shader>("EchoesPracticePaper");
            if (shader!=null && shader.isSupported)
                practicePaper=new Material(shader) { name="Printed paper in the grove" };
            for(int i=0;i<paperVariants.Length;i++) paperVariants[i]=BuildPracticePaper(i);
            for(int i=0;i<practiceChunks.Length;i++)
            {
                var chunk=Group("Grove depth segment",practiceRoad);
                practiceChunks[i]=chunk;
                var ground=Piece("Rolling trail and leaf banks",road,soil,chunk,Vector3.zero);
                practiceGrounds[i]=ground.GetComponent<MeshRenderer>();
                practiceGrounds[i].shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var paper=Piece("Flat ink-cut trees, stones and ferns",paperVariants[0],practicePaper??leaves,chunk,Vector3.zero);
                paper.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                paperFilters[i]=paper.GetComponent<MeshFilter>();
            }
        }

        private Mesh BuildPracticePaper(int variant)
        {
            var shape=Geometry();
            var rng=new System.Random(6427+variant*439);
            float Range(float low,float high) => low+(high-low)*(float)rng.NextDouble();
            for(int side=-1;side<=1;side+=2)
            {
                for(int row=0;row<5;row++)
                {
                    for(int bank=0;bank<3;bank++)
                    {
                        float depth=4.7f+row*10.1f+Range(-3,3);
                        float x=PracticeCenter(depth)+side*(5.38f+bank*6.25f+Range(-1.36f,1.8f));
                        var foot=new Vector3(x,PracticeGround(x,depth),depth);
                        float height=Range(6.4f,11.7f)+bank*1.05f;
                        Quaternion turn=Quaternion.Euler(0,side*Range(5,32),0);
                        PaperTree(shape,foot,turn,height,Range(-.52f,.46f), bank,Range(0,6.28f));
                    }
                }

                for(int row=0;row<23;row++)
                {
                    float z=1.3f+row*2.29f+Range(-.59f,.59f);
                    float x=PracticeCenter(z)+side*Range(3.28f,8.25f);
                    var foot=new Vector3(x,PracticeGround(x,z)-.015f,z);
                    Quaternion tilt=Quaternion.Euler(0,side*Range(-12,26),0);
                    if(row%4==0)
                    {
                        float width=Range(.7f,1.53f);
                        PaperDisk(shape,foot+Vector3.up*.24f,tilt,width,Range(.23f,.45f),9,
                            new Color(.303f,.372f,.347f),Range(0,6.28f),.16f);
                    }
                    PaperFern(shape,foot,tilt,Range(.42f,1.02f),Range(.65f,1.26f));
                }
            }
            return shape.Finish("Grove ink-cut silhouettes "+variant);
        }

        private static void PaperTree(WorldMesh mesh,Vector3 foot,Quaternion heading,float height,float curl,int bank,float seed)
        {
            Color ink=Color.Lerp(new Color(.279f,.225f,.147f),new Color(.213f,.346f,.306f),.28f*bank);
            Color lit=new Color(.545f,.437f,.264f);
            Color crown=Color.Lerp(new Color(.225f,.392f,.266f),new Color(.23f,.42f,.402f),bank*.40f);
            Vector3 P(float x,float y,float layer=0) => foot+heading*new Vector3(x,y,layer);
            for(int section=0;section<5;section++)
            {
                float t=section/5f, u=(section+1)/5f;
                float x=curl*t*t,x1=curl*u*u;
                float w=height*(.058f-.047f*t),w1=height*(.058f-.047f*u);
                mesh.Quad(P(x-w,t*height),P(x-w1,u*height),P(x+w1,u*height),P(x+w,t*height),ink);
                mesh.Quad(P(x-w*.68f,t*height,-.012f),P(x-w1*.55f,u*height,-.012f),
                    P(x-w1*.19f,u*height,-.012f),P(x-w*.31f,t*height,-.012f),
                    Color.Lerp(ink,lit,.38f+.15f*Mathf.Sin(section+seed)));
            }
            for(int branch=0;branch<5;branch++)
            {
                int side=(branch&1)==0 ? -1 : 1;
                float y=height*(.49f+branch*.082f);
                float x=side*height*(.26f-branch*.024f)+curl*.67f;
                float tipY=y+height*(.19f-.018f*branch);
                mesh.Triangle(P(curl*.42f,y),P(x,tipY),P(curl*.51f,y+.29f),ink);
                PaperDisk(mesh,P(x,tipY,-.032f-branch*.014f),heading,height*(.225f-branch*.014f),
                    height*(.116f+.012f*(branch%2)),23,WorldMesh.Shade(crown,.76f+branch*.12f),seed+branch*1.8f,.12f);
                PaperDisk(mesh,P(x-side*.22f,tipY+height*.061f,-.043f-branch*.014f),heading,height*.122f,
                    height*.059f,14,Color.Lerp(crown,new Color(.532f,.622f,.365f),.26f),seed+branch*.93f,.19f);
            }
            PaperDisk(mesh,P(curl,height*.96f,-.12f),heading,height*.205f,height*.128f,24,
                WorldMesh.Shade(crown,1.19f),seed+7,.15f);
        }

        private static void PaperDisk(WorldMesh mesh,Vector3 center,Quaternion heading,float width,float height,
            int sides,Color ink,float seed,float rough)
        {
            Vector3 Point(int i)
            {
                float theta=i*(2*Mathf.PI/sides);
                float wobble=1+rough*Mathf.Sin(theta*5+seed)+rough*.54f*Mathf.Cos(theta*9-seed);
                return center+heading*new Vector3(Mathf.Cos(theta)*width*wobble,Mathf.Sin(theta)*height*wobble,0);
            }
            for(int i=0;i<sides;i++)
                mesh.Triangle(center,Point(i),Point((i+1)%sides),WorldMesh.Shade(ink,.99f+.07f*Mathf.Sin(i*.52f+seed)));
        }

        private static void PaperFern(WorldMesh mesh,Vector3 foot,Quaternion rotation,float size,float tone)
        {
            Color dark=WorldMesh.Shade(new Color(.243f,.436f,.315f),tone);
            Color light=WorldMesh.Shade(new Color(.456f,.606f,.382f),tone);
            Vector3 P(float x,float y,float layer=0) => foot+rotation*new Vector3(size*x,size*y,layer);
            for(int leaf=-2;leaf<=2;leaf++)
            {
                float bend=leaf*.32f, y=1.31f-Mathf.Abs(leaf)*.17f;
                mesh.Triangle(P(-.045f,0),P(.041f,0),P(bend,y),dark);
                for(int j=1;j<=5;j++)
                {
                    float t=j/6f, spread=.22f*Mathf.Sin(t*Mathf.PI);
                    float x=bend*t*t, h=y*t;
                    mesh.Triangle(P(x-.015f,h),P(x-spread,h+.16f),P(x-.023f,h+.075f),dark);
                    mesh.Triangle(P(x+.012f,h),P(x+spread,h+.16f),P(x+.025f,h+.070f),light);
                }
            }
        }
    }
}
