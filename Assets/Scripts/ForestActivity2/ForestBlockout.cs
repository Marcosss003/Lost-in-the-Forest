using UnityEngine;

namespace Magasa.Forest
{
    // Primitive meshes only: final art and animation are reserved for Activity 3.
    internal static class ForestBlockout
    {
        internal static Transform Knight(Transform parent, Material material)
        {
            Transform root = Root(parent, "Caballero medieval (blockout)");
            Color steel = new Color(.47f, .55f, .63f);
            Color dark = new Color(.14f, .18f, .23f);
            Color cloth = new Color(.30f, .11f, .19f);
            Part(root, material, PrimitiveType.Cube, "Coraza", 0, 1.15f, 0, .66f, .59f, .38f, steel);
            Part(root, material, PrimitiveType.Cube, "Yelmo", 0, 1.65f, 0, .40f, .40f, .39f, steel);
            Part(root, material, PrimitiveType.Cube, "Visera", 0, 1.65f, .199f, .32f, .065f, .04f, dark);
            Part(root, material, PrimitiveType.Cube, "Penacho", 0, 1.91f, 0, .11f, .15f, .29f, cloth);
            Part(root, material, PrimitiveType.Cube, "Tabardo", 0, .89f, -.205f, .42f, .64f, .045f, cloth);
            foreach (float side in new [] {-1f, 1f})
            {
                Part(root, material, PrimitiveType.Cube, "Pierna", side * .17f, .42f, 0, .26f, .74f, .30f, dark);
                Part(root, material, PrimitiveType.Cube, "Bota", side * .17f, .11f, .085f, .29f, .18f, .43f, steel);
                Part(root, material, PrimitiveType.Cube, "Brazo", side * .43f, 1.07f, .03f, .20f, .52f, .21f, steel);
            }
            Part(root, material, PrimitiveType.Cube, "Escudo", -.51f, 1.08f, .20f, .40f, .64f, .12f, cloth);
            Part(root, material, PrimitiveType.Cube, "Emblema", -.51f, 1.10f, .267f, .105f, .29f, .025f, steel);
            Part(root, material, PrimitiveType.Cube, "Espada de prueba", .48f, 1.18f, .22f, .085f, .73f, .085f, steel);
            Part(root, material, PrimitiveType.Cube, "Guarda", .48f, .93f, .22f, .24f, .07f, .11f, dark);
            return root;
        }

        internal static Renderer Goblin(Transform parent, Material material, bool scout)
        {
            Transform root = Root(parent, scout ? "Goblin explorador (blockout)" : "Goblin guardián (blockout)");
            Color green = scout ? new Color(.50f, .65f, .26f) : new Color(.31f, .48f, .19f);
            Color hide = scout ? new Color(.26f, .19f, .35f) : new Color(.25f, .15f, .10f);
            float width = scout ? .44f : .65f;
            var tunic = Part(root, material, PrimitiveType.Cube, "Túnica", 0, -.12f, 0, width, .59f, .37f, hide);
            Part(root, material, PrimitiveType.Sphere, "Cabeza", 0, .34f, .06f, .46f, .40f, .41f, green);
            Part(root, material, PrimitiveType.Sphere, "Nariz", 0, .29f, .27f, .15f, .12f, .19f, green);
            foreach (float side in new [] {-1f, 1f})
            {
                Transform ear = Part(root, material, PrimitiveType.Sphere, "Oreja", side * .25f, .40f, .02f, .30f, .10f, .13f, green).transform;
                ear.localRotation = Quaternion.Euler(0, 0, side * 26f);
                Part(root, material, PrimitiveType.Cube, "Ojo", side * .085f, .38f, .246f, .064f, .038f, .04f, new Color(.91f, .74f, .21f));
                Part(root, material, PrimitiveType.Cube, "Pierna", side * .14f, -.68f, .02f, .20f, .53f, .23f, hide);
                Part(root, material, PrimitiveType.Cube, "Brazo", side * (width * .53f + .07f), -.14f, .06f, .15f, .54f, .17f, green);
            }
            return tunic;
        }

        private static Transform Root(Transform parent, string name)
        {
            Transform root = new GameObject(name).transform;
            root.SetParent(parent, false);
            return root;
        }

        private static Renderer Part(Transform parent, Material material, PrimitiveType type, string name,
            float x, float y, float z, float w, float h, float d, Color tint)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = new Vector3(x, y, z);
            part.transform.localScale = new Vector3(w, h, d);
            part.GetComponent<Collider>().enabled = false;
            Renderer mesh = part.GetComponent<Renderer>();
            if (material) mesh.sharedMaterial = material;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", tint);
            block.SetColor("_Color", tint);
            mesh.SetPropertyBlock(block);
            return mesh;
        }
    }
}
