using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    internal static class ArrivalFerryBuilder
    {
        private const string ArtFolder = "Assets/_Project/Art/Island";
        private const float LampPostX = -4.46f;
        private const int HullStations = 30;

        internal static void FitDockLamp(Transform gallows)
        {
            var post = gallows.Find("Vertical Post");
            if (!post) return;
            gallows.position += Vector3.right * (LampPostX - post.position.x);
            var chimney = gallows.Find("Lantern Glass Chimney");
            if (chimney && chimney.TryGetComponent<Renderer>(out var glass))
                glass.sharedMaterial = ReferenceSurfaceLibrary.Solid("Dock Lantern Glow", new(1f, .70f, .38f), 2.4f);
        }

        internal static void ApplyCurrent(Transform boat, Material timber, Material iron, Material oilskin, Material skin)
        {
            const string groupName = "Boat Visuals";
            var speaker = Object.FindAnyObjectByType<Boatman>();
            var previous = boat.Find(groupName);
            if (previous && speaker && speaker.transform.IsChildOf(previous))
                speaker.transform.SetParent(boat, true);
            if (previous) Object.DestroyImmediate(previous.gameObject);
            var visuals = new GameObject(groupName).transform;
            visuals.SetParent(boat, false);
            var tar = Material("Ferry Tarred Larch", new(.09f, .072f, .054f), .45f);
            var paintedTrim = Material("Ferry Worn Green Trim", new(.092f, .162f, .128f), .38f);
            var rope = Material("Ferry Weathered Hemp", new(.40f, .31f, .19f), .24f);
            var brass = Material("Ferry Lantern Brass", new(.37f, .26f, .12f), .50f);
            var flame = ReferenceSurfaceLibrary.Solid("Boat Lantern Glass", new(.85f, .56f, .24f), 2.4f);

            MeshPart(visuals, "Clinker hull with lapped strakes", CreateHull(), timber);
            for (int side = -1; side <= 1; side += 2)
            {
                int edge = side;
                Curve(visuals, "Painted gunwale", HullStations, t => Hull(t, 1f, edge), .052f, paintedTrim);
                Curve(visuals, "Rub rail", HullStations, t => Hull(t, .89f, edge) + new Vector3(edge * .024f, 0, 0),
                    .026f, tar);
            }
            Curve(visuals, "Keel and stem", HullStations, t => Hull(t, 0f, 1) + Vector3.down * .032f, .048f, tar);

            for (int board = -3; board <= 3; board++)
            {
                float x = board * .176f;
                Box(visuals, "Longitudinal sole board", new(x, -.025f, -.18f),
                    new(.167f, .06f, 4.22f - Mathf.Abs(board) * .32f), timber);
            }

            for (int rib = 1; rib <= 9; rib++)
            {
                float station = rib * .1f;
                Curve(visuals, "Steam-bent oak frame", 12, t =>
                {
                    int side = t < .5f ? -1 : 1;
                    Vector3 point = Hull(station, Mathf.Abs(t * 2f - 1f) * .96f, side);
                    point.x *= .92f;
                    point.y += .04f;
                    return point;
                }, .029f, tar);
            }

            foreach (float z in new[] { -1.20f, -.32f, 1.20f })
            {
                float width = Hull((z + 2.68f) / 5.36f, .82f, 1).x;
                Box(visuals, "Oak thwart", new(0f, .32f, z), new(width * 1.95f, .085f, .36f), timber);
            }

            Box(visuals, "Stern transom cap", new(0, .51f, -2.65f), new(1.10f, .08f, .13f), tar);
            var oar = new GameObject("Stowed ash oar").transform;
            oar.SetParent(visuals, false);
            oar.localPosition = new(.47f, .43f, -.02f);
            oar.localRotation = Quaternion.Euler(0f, 5f, 0f);
            Rod(oar, "Oar shaft", new(0f, 0f, -1.55f), new(0f, 0f, 1.34f), .022f, timber);
            Rod(oar, "Leathered grip", new(0f, 0f, -.98f), new(0f, 0f, -1.54f), .026f, tar);
            Form(oar, "Carved oar blade", new(0f, 0f, 1.38f), new(.196f, .038f, .66f), timber);
            Curve(visuals, "Coil of mooring line", 112, t =>
            {
                float angle = t * Mathf.PI * 10f;
                float radius = Mathf.Lerp(.05f, .25f, t);
                return new(-.24f + Mathf.Cos(angle) * radius, .029f + t * .028f, 1.70f + Mathf.Sin(angle) * radius);
            }, .012f, rope);

            var lantern = new GameObject("Caged oil lantern").transform;
            lantern.SetParent(visuals, false);
            lantern.localPosition = new(-.49f, .46f, -.32f);
            Turned(lantern, "Oil reservoir", new(0f, -.065f, 0f), new(.168f, .046f, .168f), brass);
            Turned(lantern, "Warm chimney", Vector3.zero, new(.104f, .102f, .104f), flame);
            Turned(lantern, "Vented cap", new(0, .126f, 0), new(.154f, .026f, .154f), iron);
            for (int i = 0; i < 4; i++)
            {
                float angle = Mathf.PI * .5f * i + .78f;
                Vector3 radial = new(Mathf.Cos(angle) * .065f, 0, Mathf.Sin(angle) * .065f);
                Rod(lantern, "Chimney cage", radial + Vector3.down * .06f, radial + Vector3.up * .125f, .005f, brass);
            }
            Curve(lantern, "Bail handle", 12, t =>
                new Vector3(Mathf.Cos(t * Mathf.PI) * .061f, .128f + Mathf.Sin(t * Mathf.PI) * .063f, 0f), .005f, iron);
            var light = new GameObject("Boat Lantern Light").AddComponent<Light>();
            light.transform.SetParent(lantern, false);
            light.transform.localPosition = new(0f, .16f, .10f);
            light.color = new(1f, .71f, .43f);
            light.intensity = 1.30f;
            light.range = 3.7f;
            light.shadows = LightShadows.None;

            if (speaker)
            {
                var figure = BoatmanFigure(visuals, oilskin, skin);
                speaker.transform.SetParent(figure, false);
                speaker.transform.localPosition = new(0f, .90f, 0f);
                speaker.transform.localRotation = Quaternion.identity;
                speaker.transform.localScale = Vector3.one;
                if (speaker.TryGetComponent<Renderer>(out var placeholder)) placeholder.enabled = false;
                if (speaker.TryGetComponent<Collider>(out var hullProxy)) hullProxy.enabled = false;
                BoatmanAssets.Bind(speaker, figure);
            }

            if (boat.TryGetComponent<BoatEnding>(out _))
            {
                if (!boat.TryGetComponent<BoxCollider>(out var interaction)) interaction = boat.gameObject.AddComponent<BoxCollider>();
                interaction.center = new(.70f, .77f, .35f);
                interaction.size = new(.65f, 1.02f, 2.18f);
                interaction.enabled = true;
            }
            var oldMooring = GameObject.Find("Dock Mooring Line");
            if (oldMooring) Object.DestroyImmediate(oldMooring);
        }

        private static Mesh CreateHull()
        {
            const string path = ArtFolder + "/Ferry Clinker Hull.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved) return saved;

            var vertices = new System.Collections.Generic.List<Vector3>();
            var uv = new System.Collections.Generic.List<Vector2>();
            var triangles = new System.Collections.Generic.List<int>();

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 p, Vector2 q, Vector2 r, Vector2 s, bool flip)
            {
                int k = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                uv.AddRange(new[] { p, q, r, s });
                triangles.AddRange(flip ? new[] { k, k + 2, k + 1, k, k + 3, k + 2 } :
                    new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }

            for (int side = -1; side <= 1; side += 2)
            {
                for (int plank = 0; plank < 7; plank++)
                {
                    float low = plank / 7f, high = (plank + 1) / 7f;
                    for (int i = 0; i < HullStations; i++)
                    {
                        float a = i / (float)HullStations, b = (i + 1f) / HullStations;
                        Vector3 Outer(float u, float v) => Hull(u, v, side) + Vector3.right * (side * .021f * (1f - v));
                        Vector2 UV(float u, float v) => new(u * 2.3f, v * .18f + plank * .22f);
                        Quad(Outer(a, low), Outer(b, low), Hull(b, high, side), Hull(a, high, side),
                            UV(a, 0), UV(b, 0), UV(b, 1), UV(a, 1), side > 0);
                        Quad(Hull(a, high, side), Hull(b, high, side), Outer(b, high), Outer(a, high),
                            UV(a, 1), UV(b, 1), UV(b, .94f), UV(a, .94f), side < 0);
                    }
                }

                for (int i = 0; i < HullStations; i++)
                {
                    float a = i / (float)HullStations, b = (i + 1f) / HullStations;
                    Vector3 Inner(float t, float h) => Hull(t, h, side) - Vector3.right * (side * .034f * h) + Vector3.up * .035f;
                    for (int j = 0; j < 7; j++)
                    {
                        float low = j / 7f, high = (j + 1f) / 7f;
                        Quad(Inner(a, low), Inner(b, low), Inner(b, high), Inner(a, high),
                            new(a * 2.3f, low), new(b * 2.3f, low), new(b * 2.3f, high), new(a * 2.3f, high), side < 0);
                    }
                }
            }

            foreach (float end in new[] { 0f, 1f })
            for (int j = 0; j < 7; j++)
            {
                float low = j / 7f, high = (j + 1f) / 7f;
                Vector3 a = Hull(end, low, -1), b = Hull(end, low, 1), c = Hull(end, high, 1), d = Hull(end, high, -1);
                Quad(a, b, c, d, new(a.x,low), new(b.x,low), new(c.x,high), new(d.x,high), end == 0f);
                Quad(d, c, b, a, new(d.x,high), new(c.x,high), new(b.x,low), new(a.x,low), end == 0f);
            }

            var mesh = new Mesh { name = "Ferry Clinker Hull" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            Directory.CreateDirectory(ArtFolder);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Vector3 Hull(float station, float height, int side)
        {
            float width = Mathf.Lerp(.51f, .028f, station) +
                .83f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(station * Mathf.PI)), .78f);
            float sheer = .43f + .07f * (1f - station) + .27f * Mathf.Pow(station, 5f);
            float keel = -.40f + .20f * Mathf.Pow(1f - station, 5f) + .54f * Mathf.Pow(station, 7f);
            return new(side * width * Mathf.Pow(height, .63f), Mathf.Lerp(keel, sheer, height),
                Mathf.Lerp(-2.68f, 2.68f, station));
        }

        private static Transform BoatmanFigure(Transform parent, Material oilskin, Material skin)
        {
            var figure = new GameObject("Boatman Figure").transform;
            figure.SetParent(parent, false);
            figure.localPosition = new(0f, .34f, -1.22f);
            figure.localRotation = Quaternion.Euler(0f, 44f, 0f);

            const string texturePath = "Assets/_Project/Art/Textures/FPV/";
            oilskin.SetColor("_BaseColor", new(.72f, .73f, .58f));
            oilskin.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath + "OilskinCuff_diff.png"));
            oilskin.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath + "OilskinCuff_nor.png"));
            oilskin.EnableKeyword("_NORMALMAP");
            oilskin.SetFloat("_BumpScale", .55f);
            oilskin.SetFloat("_Smoothness", .23f);
            skin.SetColor("_BaseColor", new(.40f, .31f, .24f));
            skin.SetFloat("_Smoothness", .24f);
            EditorUtility.SetDirty(oilskin);
            EditorUtility.SetDirty(skin);

            var trousers = Material("Boatman Wool Trousers", new(.085f, .094f, .091f), .20f);
            var boots = Material("Boatman Tarred Leather", new(.044f, .033f, .027f), .45f);
            var cloth = Material("Boatman Knitted Wool", new(.048f, .068f, .074f), .16f);
            var beard = Material("Boatman Salt Grey Beard", new(.26f, .24f, .20f), .23f);
            var brass = Material("Ferry Lantern Brass", new(.37f, .26f, .12f), .50f);

            Loft(figure, "Tailored oilskin jacket", oilskin, new[] {
                (new Vector3(0,.00f,0), .23f,.145f), (new Vector3(0,.17f,0), .235f,.15f),
                (new Vector3(0,.37f,.034f), .255f,.142f), (new Vector3(0,.49f,.06f), .238f,.133f),
                (new Vector3(0,.55f,.072f), .146f,.115f), (new Vector3(0,.57f,.078f), .093f,.083f) });
            Turned(figure, "Wool collar", new(0,.557f,.08f), new(.207f,.055f,.188f), cloth);
            Form(figure, "Neck", new(0,.607f,.095f), new(.118f,.165f,.125f), skin);
            Rod(figure, "Oilskin placket", new(.014f,.09f,.150f), new(.016f,.49f,.188f), .012f, oilskin);
            for (int i = 0; i < 3; i++)
                Form(figure, "Oxidised coat snap", new(.017f,.17f + i * .115f,.158f + i * .013f), new(.024f,.023f,.012f), brass);

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 hip = new(side * .13f,.03f,.035f), knee = new(side * .19f,-.018f,.343f);
                Vector3 ankle = new(side * .19f,-.299f,.392f);
                Loft(figure, "Bent wool trouser leg", trousers, new[] { (hip,.108f,.114f),
                    (Vector3.Lerp(hip,knee,.63f),.101f,.107f), (knee,.089f,.093f),
                    (Vector3.Lerp(knee,ankle,.60f),.071f,.076f), (ankle,.060f,.063f) });
                Form(figure, "Boot upper", ankle + new Vector3(0,-.004f,.045f), new(.145f,.139f,.270f), boots);
                Form(figure, "Boot sole", ankle + new Vector3(0,-.032f,.051f), new(.153f,.038f,.283f), boots);

                Vector3 shoulder = new(side * .177f,.489f,.057f), elbow = new(side * .263f,.245f,.104f);
                Vector3 wrist = new(side * .176f,.096f,.342f);
                Loft(figure, "Bent oilskin sleeve", oilskin, new[] { (shoulder,.094f,.097f),
                    (Vector3.Lerp(shoulder,elbow,.54f),.095f,.087f), (elbow,.079f,.079f),
                    (Vector3.Lerp(elbow,wrist,.54f),.067f,.071f), (Vector3.Lerp(elbow,wrist,.82f),.057f,.064f), (wrist,.052f,.056f) });
                Form(figure, "Weathered hand", wrist + new Vector3(0,-.015f,.045f),
                    new(.082f,.059f,.135f), skin);
                Form(figure, "Hand thumb", wrist + new Vector3(-side*.035f,-.004f,.054f),
                    new(.031f,.038f,.074f), skin);
            }

            var head = new GameObject("Weathered face").transform;
            head.SetParent(figure, false);
            head.localPosition = new(0,.731f,.104f);
            head.localRotation = Quaternion.Euler(6f, -5f, 1f);
            Form(head, "Skull", new(0,.019f,-.009f), new(.176f,.220f,.177f), skin);
            Form(head, "Jaw", new(0,-.054f,.018f), new(.139f,.128f,.153f), skin);
            Form(head, "Grey stubble and chin", new(0,-.073f,.056f), new(.134f,.089f,.105f), beard);
            Form(head, "Nose bridge", new(0,-.001f,.081f), new(.037f,.071f,.057f), skin);
            Form(head, "Nose tip", new(0,-.029f,.101f), new(.043f,.028f,.040f), skin);
            Form(head, "Mouth line", new(0,-.056f,.105f), new(.061f,.009f,.012f), boots);
            for (int side = -1; side <= 1; side += 2)
            {
                Form(head, "Ear", new(side*.088f,-.011f,-.006f), new(.028f,.051f,.034f), skin);
                Form(head, "Weathered cheek", new(side*.044f,-.037f,.056f), new(.074f,.078f,.078f), skin);
                Form(head, "Heavy brow", new(side*.041f,.016f,.066f), new(.052f,.024f,.048f), skin);
                Form(head, "Shadowed eye", new(side*.041f,.005f,.088f), new(.031f,.010f,.012f), boots);
            }
            Form(head, "Fitted wool cap", new(0,.086f,-.009f), new(.199f,.114f,.201f), cloth);
            Turned(head, "Wool cap band", new(0,.064f,-.007f), new(.190f,.030f,.192f), cloth);
            Form(head, "Short cap peak", new(0,.059f,.078f), new(.171f,.024f,.113f), cloth);
            return figure;
        }

        private static void Curve(Transform parent, string name, int segments, Func<float, Vector3> center,
            float radius, Material material)
        {
            var rings = new (Vector3 center, float width, float depth)[segments + 1];
            for (int i = 0; i <= segments; i++) rings[i] = (center(i / (float)segments), radius, radius);
            Loft(parent, name, material, rings);
        }

        private static void Loft(Transform parent, string name, Material material,
            (Vector3 center, float width, float depth)[] rings)
        {
            const int sides = 12;
            const int stride = sides + 1;
            var vertices = new Vector3[rings.Length * stride];
            var uv = new Vector2[vertices.Length];
            var triangles = new System.Collections.Generic.List<int>((rings.Length - 1) * sides * 6);
            for (int i = 0; i < rings.Length; i++)
            {
                var ring = rings[i];
                Vector3 tangent = (rings[Mathf.Min(i + 1, rings.Length - 1)].center -
                    rings[Mathf.Max(i - 1, 0)].center).normalized;
                Vector3 across = Vector3.Cross(Vector3.up, tangent);
                if (across.sqrMagnitude < .01f) across = Vector3.right;
                across.Normalize();
                Vector3 normal = Vector3.Cross(tangent, across);
                for (int j = 0; j <= sides; j++)
                {
                    int k = i * stride + j;
                    float angle = Mathf.PI * 2f * j / sides;
                    vertices[k] = ring.center + across * (Mathf.Cos(angle) * ring.width) +
                        normal * (Mathf.Sin(angle) * ring.depth);
                    uv[k] = new(j / (float)sides, i / (float)(rings.Length - 1));
                    if (i < rings.Length - 1 && j < sides)
                        triangles.AddRange(new[] { k, k + 1, k + stride + 1, k, k + stride + 1, k + stride });
                }
            }
            var mesh = new Mesh { name = name, vertices = vertices, uv = uv };
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            MeshPart(parent, name, mesh, material);
        }

        private static void MeshPart(Transform parent, string name, Mesh mesh, Material material)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Material Material(string name, Color color, float smoothness)
        {
            var material = ReferenceSurfaceLibrary.Solid(name, color);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Form(Transform parent, string name, Vector3 position, Vector3 scale, Material material) =>
            Primitive(parent, name, PrimitiveType.Sphere, position, scale, material);
        private static void Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material) =>
            Primitive(parent, name, PrimitiveType.Cube, position, scale, material);
        private static void Turned(Transform parent, string name, Vector3 position, Vector3 scale, Material material) =>
            Primitive(parent, name, PrimitiveType.Cylinder, position, new(scale.x, scale.y * .5f, scale.z), material);

        private static void Rod(Transform parent, string name, Vector3 a, Vector3 b, float radius, Material material)
        {
            var part = Primitive(parent, name, PrimitiveType.Cylinder, (a + b) * .5f,
                new(radius * 2f, Vector3.Distance(a,b) * .5f, radius * 2f), material);
            part.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
        }

        private static GameObject Primitive(Transform parent, string name, PrimitiveType type, Vector3 position,
            Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }
    }
}
