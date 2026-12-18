using UnityEngine;

namespace Magasa.Forest
{
    // Piezas del caballero y los goblins construidas con geometría simple.
    internal static class ForestBlockout
    {
        private static readonly Color Steel = new Color(.53f, .65f, .73f);
        private static readonly Color Edge = new Color(.72f, .81f, .86f);
        private static readonly Color Iron = new Color(.14f, .20f, .25f);
        private static readonly Color Red = new Color(.45f, .085f, .13f);
        private static readonly Color Gold = new Color(.83f, .62f, .27f);
        private static readonly Color Bone = new Color(.94f, .87f, .62f);

        internal static Transform Knight(Transform parent, Material material)
        {
            var r = Root(parent, "Caballero del Bosque");
            Part(r, material, "Coraza", 0, 1.19f, 0, .62f, .53f, .40f, Steel, PrimitiveType.Sphere);
            Part(r, material, "Cuello", 0, 1.48f, 0, .36f, .12f, .33f, Iron);
            Part(r, material, "Cinturon", 0, .89f, 0, .51f, .11f, .41f, Iron);
            Part(r, material, "Hebilla", 0, .89f, .222f, .13f, .095f, .035f, Gold);
            var cape = Root(r, "Manto");
            cape.localPosition = new Vector3(0, 1.39f, -.218f);
            Plate(cape, material, "Capa", new Vector3(0, 0f, 0f), .055f, Red,
                new Vector2(-.22f, 0), new Vector2(.22f, 0), new Vector2(.31f, -.80f), new Vector2(-.31f, -.80f));
            Part(cape, material, "Bordado de la capa", 0, -.35f, -.042f, .155f, .155f, .024f, Gold, PrimitiveType.Cube, 0, 0, 45);
            Part(cape, material, "Cuartel interior", 0, -.35f, -.059f, .086f, .086f, .015f, Iron, PrimitiveType.Cube, 0, 0, 45);
            Part(cape, material, "Franja del manto", 0, -.68f, -.041f, .54f, .023f, .016f, Gold);
            Part(cape, material, "Ribete del manto", 0, -.764f, -.032f, .578f, .043f, .044f, Gold);
            Plate(cape, material, "Pliegue izquierdo", new Vector3(-.143f, -.04f, -.033f), .016f, new Color(.31f, .044f, .092f),
                new Vector2(-.063f, 0), new Vector2(.057f, 0), new Vector2(-.013f, -.688f), new Vector2(-.138f, -.688f));
            Plate(cape, material, "Pliegue derecho", new Vector3(.144f, -.04f, -.032f), .016f, new Color(.52f, .097f, .147f),
                new Vector2(-.054f, 0), new Vector2(.062f, 0), new Vector2(.139f, -.688f), new Vector2(.015f, -.688f));
            Part(cape, material, "Costura dorsal", 0, -.57f, -.039f, .031f, .30f, .018f, new Color(.31f, .055f, .08f));
            Part(r, material, "Broche izquierdo", -.162f, 1.402f, .114f, .091f, .091f, .057f, Gold, PrimitiveType.Sphere);
            Part(r, material, "Broche derecho", .162f, 1.402f, .114f, .091f, .091f, .057f, Gold, PrimitiveType.Sphere);
            Part(r, material, "Placa del pecho", 0, 1.28f, .190f, .18f, .155f, .050f, Edge, PrimitiveType.Cube, 0, 0, 45);
            Part(r, material, "Caida del tabardo", 0, .77f, .191f, .26f, .34f, .045f, Red);
            Part(r, material, "Casco", 0, 1.67f, 0, .41f, .43f, .40f, Steel, PrimitiveType.Sphere);
            Part(r, material, "Barbote", 0, 1.575f, .073f, .31f, .18f, .31f, Steel);
            Part(r, material, "Visera oscura", 0, 1.68f, .188f, .295f, .085f, .062f, Iron);
            Part(r, material, "Nervio de la visera", 0, 1.675f, .224f, .041f, .097f, .027f, Edge);
            Part(r, material, "Arista del casco", 0, 1.79f, .142f, .053f, .14f, .09f, Edge);
            Part(r, material, "Rejilla inferior", 0, 1.569f, .231f, .19f, .064f, .015f, Iron);
            for (int i = -2; i <= 2; i++)
                Part(r, material, "Barra de rejilla", i * .039f, 1.569f, .243f, .014f, .061f, .014f, Edge);
            Part(r, material, "Cresta carmesi", 0, 1.89f, -.025f, .105f, .17f, .34f, Red, PrimitiveType.Sphere);
            foreach (float s in new[] {-1f, 1f})
            {
                Part(r, material, "Hombrera", s * .36f, 1.32f, 0, .29f, .22f, .33f, Steel, PrimitiveType.Sphere);
                Part(r, material, "Reborde de hombrera", s * .372f, 1.264f, -.015f, .283f, .066f, .32f, Iron, PrimitiveType.Sphere);
                Part(r, material, "Perno dorado", s * .397f, 1.277f, -.15f, .058f, .058f, .058f, Gold, PrimitiveType.Sphere);
                Part(r, material, "Brazo bajo armadura", s * .43f, 1.14f, .01f, .16f, .32f, .18f, Iron, PrimitiveType.Cube, 0, 0, s * 7);
                Part(r, material, "Brazal", s * .45f, .99f, .105f, .19f, .24f, .20f, Steel, PrimitiveType.Cube, -23);
                Part(r, material, "Guantelete", s * .46f, .90f, .17f, .15f, .14f, .16f, Iron, PrimitiveType.Sphere);
                Part(r, material, "Muslo", s * .145f, .64f, 0, .215f, .37f, .24f, Iron);
                Part(r, material, "Rodillera", s * .145f, .48f, .108f, .215f, .19f, .12f, Steel, PrimitiveType.Sphere);
                Part(r, material, "Greba", s * .152f, .265f, .015f, .18f, .32f, .20f, Steel);
                Part(r, material, "Resalte de greba", s * .152f, .265f, .119f, .04f, .26f, .028f, Edge);
                Part(r, material, "Bota", s * .152f, .086f, .082f, .235f, .16f, .35f, Iron);
            }
            var shield = Root(r, "Escudo heráldico");
            shield.localPosition = new Vector3(-.50f, 1.015f, .19f);
            shield.localRotation = Quaternion.Euler(-10, -24, -10);
            Vector2[] motif={new Vector2(-.23f, .27f), new Vector2(.23f, .27f), new Vector2(.21f, -.07f), new Vector2(0, -.31f), new Vector2(-.21f, -.07f)};
            Plate(shield, material, "Borde de acero", Vector3.zero, .095f, Edge, motif);
            Vector2[] field = new Vector2[motif.Length];
            for (int i = 0;i<field.Length;i++)field[i] = motif[i]*.83f;
            Plate(shield, material, "Campo carmesi", Vector3.forward * .056f, .025f, Red, field);
            Part(shield, material, "Insignia", 0, .032f, .076f, .115f, .115f, .019f, Gold, PrimitiveType.Cube, 0, 0, 45);
            Part(shield, material, "Espiga vertical", 0, .016f, .088f, .034f, .28f, .019f, Gold);
            foreach (float side in new[] { -1f, 1f })
                Part(shield, material, "Espiga lateral", side * .06f, .026f, .088f, .03f, .123f, .019f,
                    Gold, PrimitiveType.Cube, 0, 0, side * 38f);

            var sword = Root(r, "Espada de entrenamiento");
            sword.localPosition = new Vector3(.46f, .88f, .18f);
            sword.localRotation = Quaternion.Euler(22, -7, -24);
            Part(sword, material, "Pomo", 0, -.106f, 0, .085f, .065f, .078f, Gold, PrimitiveType.Sphere);
            Part(sword, material, "Empunadura", 0, -.029f, 0, .076f, .16f, .073f, Iron);
            Part(sword, material, "Guarda", 0, .081f, 0, .24f, .062f, .092f, Gold);
            Plate(sword, material, "Hoja", Vector3.up * .103f, .042f, Edge,
                new Vector2(-.063f, 0), new Vector2(.063f, 0), new Vector2(.046f, .54f), new Vector2(0, .66f), new Vector2(-.046f, .54f));
            r.gameObject.AddComponent<ForestWalkCycle>().Bind(true);
            return r;
        }

        internal static Renderer Goblin(Transform parent, Material material, bool scout)
        {
            var r = Root(parent, scout?"Goblin explorador":"Goblin guardián");
            Color skin = scout?new Color(.49f, .65f, .26f):new Color(.36f, .53f, .22f);
            Color shadow = new Color(.20f, .32f, .12f);
            Color tunic = scout?new Color(.26f, .19f, .35f):new Color(.25f, .15f, .10f);
            Color trim = scout?new Color(.42f, .31f, .49f):new Color(.55f, .29f, .14f);
            float width = scout?.48f:.64f;
            float faceY = scout?.29f:.38f;
            var surface = Part(r, material, "Tunica (muestra alerta)", 0, -.145f, 0, width, .59f, .42f, tunic, PrimitiveType.Sphere, 11);
            Part(r, material, "Joroba", 0, .075f, -.09f, width * .8f, .32f, .33f, tunic, PrimitiveType.Sphere);
            Part(r, material, "Cinturon", 0, -.35f, .036f, width * .83f, .103f, .31f, Iron);
            Part(r, material, "Hebilla", 0, -.34f, .203f, .11f, .088f, .04f, Gold);
            Part(r, material, "Cabeza", 0, faceY, .092f, .47f, .40f, .42f, skin, PrimitiveType.Sphere);
            Part(r, material, "Mandibula", 0, faceY-.114f, .184f, .324f, .161f, .262f, shadow, PrimitiveType.Sphere);
            Part(r, material, "Hocico", 0, faceY-.019f, .307f, .126f, .123f, .20f, skin, PrimitiveType.Sphere, -20);
            Part(r, material, "Boca", 0, faceY - .108f, .315f, .19f, .045f, .025f, Iron);
            for (int i = -1; i <= 1; i++)
                Part(r, material, "Diente", i * .039f, faceY - .105f, .331f, .024f, .026f, .012f, Bone);
            foreach(float s in new[] {-1f, 1f})
            {
                var ear = Root(r, "Oreja");
                ear.localPosition = new Vector3(s * .183f, faceY+.025f, .084f);
                ear.localScale = new Vector3(s, 1, 1);
                Plate(ear, material, "Oreja puntiaguda", Vector3.zero, .06f, skin,
                    new Vector2(0, -.069f), new Vector2(.07f, .065f), new Vector2(.29f, .143f), new Vector2(.13f, -.059f));
                if (!scout)
                    Part(ear, material, "Pendiente", .17f, -.034f, .028f, .055f, .085f, .03f, Gold,
                        PrimitiveType.Sphere);
                Part(ear, material, "Interior", .121f, .025f, .035f, .138f, .054f, .015f, shadow, PrimitiveType.Sphere, 0, 0, 24);
                Part(r, material, "Cuenca oscura", s * .091f, faceY+.045f, .271f, .104f, .069f, .072f, shadow, PrimitiveType.Sphere, 0, 0, -s * 18);
                Part(r, material, "Ceja prominente", s * .095f, faceY+.084f, .296f, .112f, .037f, .067f, shadow, PrimitiveType.Cube, 0, 0, s * 13);
                Part(r, material, "Ojo ambar", s * .091f, faceY+.044f, .307f, .060f, .037f, .024f, Gold);
                Part(r, material, "Pómulo", s * .139f, faceY-.024f, .244f, .107f, .065f, .093f, skin, PrimitiveType.Sphere);
                Part(r, material, "Pupila", s * .089f, faceY+.044f, .322f, .019f, .029f, .014f, Iron);
                Part(r, material, "Colmillo", s * .093f, faceY-.099f, .302f, .04f, .092f, .046f, Bone, PrimitiveType.Sphere, 0, 0, -s * 12);
                Part(r, material, "Hombro", s * (width * .47f+.027f), -.015f, .015f, .19f, .24f, .21f, trim, PrimitiveType.Sphere);
                Part(r, material, "Brazo", s * (width * .54f+.068f), -.21f, .06f, .147f, .405f, .159f, skin, PrimitiveType.Cube, -17, s * 6, s * 11);
                Part(r, material, "Mano", s * (width * .53f+.09f), -.393f, .146f, .158f, .146f, .16f, skin, PrimitiveType.Sphere);
                Part(r, material, "Pierna", s * .135f, -.64f, .004f, .17f, .45f, .21f, tunic, PrimitiveType.Cube, s * 9, 0, s * 7);
                Part(r, material, "Vendas", s * .143f, -.784f, .012f, .185f, .094f, .226f, trim,
                    PrimitiveType.Cube, 0, 0, s * 12f);
                Part(r, material, "Aro del brazo", s * (width * .53f + .085f), -.318f, .115f,
                    .172f, .062f, .179f, trim, PrimitiveType.Cube, -17f);
                Part(r, material, "Pezuña", s * .153f, -.91f, .098f, .208f, .15f, .295f, shadow);
            }
            if (scout)
            {
                Part(r, material, "Capucha violeta", 0, faceY+.173f, .017f, .397f, .145f, .414f, trim, PrimitiveType.Sphere);
                Part(r, material, "Bolsa", .188f, -.331f, -.128f, .178f, .203f, .16f, tunic, PrimitiveType.Sphere);
                Part(r, material, "Pañuelo explorador", 0, faceY-.208f, .092f, .302f, .100f, .313f, trim, PrimitiveType.Sphere);
                Part(r, material, "Cinta de la capucha", 0, faceY+.128f, .194f, .295f, .05f, .077f, Gold);
                var tool = Root(r, "Cuchilla del explorador");
                tool.localPosition = new Vector3(.347f, -.396f, .158f);
                tool.localRotation = Quaternion.Euler(12, 0, -12);
                Part(tool, material, "Mango", 0, -.011f, .023f, .061f, .147f, .069f, Iron);
                Plate(tool, material, "Punta", Vector3.up * .04f, .039f, Edge, new Vector2(-.048f, 0), new Vector2(.071f, 0),
                     new Vector2(.043f, .205f), new Vector2(-.04f, .284f), new Vector2(-.064f, .14f));
                Part(r, material, "Colgante de hueso", .052f, -.046f, .226f, .065f, .095f, .04f, Bone, PrimitiveType.Cube, 0, 0, 32);
            }
            else
            {
                Part(r, material, "Hombrera del guardián", -.331f, .073f, -.019f, .27f, .207f, .30f, Iron, PrimitiveType.Sphere);
                Part(r, material, "Cresta del guardián", 0, faceY+.186f, -.02f, .093f, .168f, .247f, trim, PrimitiveType.Sphere);
                Part(r, material, "Correa del guardián", .025f, -.126f, .207f, .104f, .40f, .035f, trim, PrimitiveType.Cube, 0, 0, -37);
                Part(r, material, "Guardabrazo", .396f, -.286f, .106f, .182f, .167f, .195f, Iron, PrimitiveType.Cube, -16, 0, 12);
                var tool = Root(r, "Garrote del guardián");
                tool.localPosition = new Vector3(.423f, -.385f, .16f);
                tool.localRotation = Quaternion.Euler(18, 0, -15);
                Part(tool, material, "Empuñadura de madera", 0, .03f, 0, .094f, .25f, .089f, tunic);
                Part(tool, material, "Cabeza reforzada", 0, .213f, 0, .162f, .27f, .15f, trim, PrimitiveType.Cube, 0, 12, 4);
                Part(tool, material, "Aro de la maza", 0, .279f, 0, .175f, .041f, .163f, Iron);
                Part(r, material, "Placa del guardián", -.195f, -.059f, -.173f, .242f, .28f, .052f, trim, PrimitiveType.Cube, 0, 16, -12);
            }
            r.gameObject.AddComponent<ForestWalkCycle>().Bind(false);
            return surface;
        }

        private static Transform Root(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static Renderer Part(Transform parent, Material material, string name, float x, float y, float z, float w, float h, float d,
            Color tint, PrimitiveType type = PrimitiveType.Cube, float rx = 0, float ry = 0, float rz = 0)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localRotation = Quaternion.Euler(rx, ry, rz);
            go.transform.localScale = new Vector3(w, h, d);
            go.GetComponent<Collider>().enabled = false;
            return Paint(go.GetComponent<Renderer>(), material, tint);
        }

        private static void Plate(Transform parent, Material material, string name, Vector3 position, float depth, Color tint, params Vector2[] points)
        {
            var tr = Root(parent, name);
            tr.localPosition = position;
            int count = points.Length;
            var vertices = new Vector3[count * 2];
            var triangles = new System.Collections.Generic.List<int>();
            float halfDepth = depth * .5f;

            // Cada punto tiene dos copias, una por cada cara de la placa.
            for (int i = 0; i < count; i++)
            {
                vertices[i] = new Vector3(points[i].x, points[i].y, -halfDepth);
                vertices[i + count] = new Vector3(points[i].x, points[i].y, halfDepth);
            }

            float signedArea = 0f;
            for (int i = 0; i < count; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[(i + 1) % count];
                signedArea += a.x * b.y - b.x * a.y;
            }
            bool counterClockwise = signedArea > 0f;
            void AddTriangle(int a, int b, int c)
            {
                triangles.Add(a);
                triangles.Add(counterClockwise ? b : c);
                triangles.Add(counterClockwise ? c : b);
            }

            for (int i = 1; i < count - 1; i++)
            {
                AddTriangle(count, count + i, count + i + 1);
                AddTriangle(0, i + 1, i);
            }
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                AddTriangle(i, next, next + count);
                AddTriangle(i, next + count, i + count);
            }

            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            tr.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            Paint(tr.gameObject.AddComponent<MeshRenderer>(), material, tint);
        }

        private static Renderer Paint(Renderer r, Material material, Color tint)
        {
            if(material)r.sharedMaterial = material;
            else if(!r.sharedMaterial)r.sharedMaterial = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.defaultMaterial;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", tint);
            block.SetColor("_Color", tint);
            r.SetPropertyBlock(block);
            return r;
        }
    }
}
