using UnityEngine;

namespace Magasa.Forest
{
    internal static class ForestScenery
    {
        private const float TrunkHeight = 3.1f;
        private const float EntranceClearance = 1.25f;

        internal static Vector3 Prepare(Vector3 fallbackGoal)
        {
            var trees = GameObject.Find("Trees");
            if (trees)
            {
                foreach (var mesh in trees.GetComponentsInChildren<MeshFilter>())
                {
                    if (!mesh.sharedMesh || mesh.GetComponent<Collider>()) continue;

                    // El modelo incluye la copa; solo el tronco bloquea el sendero.
                    Bounds shape = mesh.sharedMesh.bounds;
                    var trunk = mesh.gameObject.AddComponent<CapsuleCollider>();
                    trunk.radius = .40f;
                    trunk.height = TrunkHeight;
                    trunk.center = Vector3.up * (shape.min.y + TrunkHeight * .5f);
                }
            }

            AddSolidMeshes(GameObject.Find("Logs"));
            var temple = GameObject.Find("AncientTemple");
            AddSolidMeshes(temple);
            var building = temple ? temple.transform.Find("Mh_Temple_Nike") : null;
            var exterior = building ? building.GetComponentInChildren<MeshRenderer>() : null;
            if (!exterior) return fallbackGoal;

            // La fachada de este templo mira al extremo norte del camino.
            // La meta queda delante de los escalones, no dentro de su pared.
            Bounds bounds = exterior.bounds;
            return new Vector3(bounds.center.x, bounds.min.y, bounds.max.z + EntranceClearance);
        }

        private static void AddSolidMeshes(GameObject group)
        {
            if (!group) return;
            foreach (var filter in group.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.sharedMesh || filter.GetComponent<Collider>()) continue;
                var solid = filter.gameObject.AddComponent<MeshCollider>();
                solid.sharedMesh = filter.sharedMesh;
            }
        }
    }
}
