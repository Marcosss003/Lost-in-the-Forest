using UnityEngine;

namespace Magasa.Forest
{
    internal static class ForestScenery
    {
        private const float TrunkRadius = .40f;
        private const float TrunkHeight = 3.1f;
        private const float EntranceClearance = 1.25f;

        internal static Vector3 Prepare(Vector3 originalGoal)
        {
            AddTrunkColliders(GameObject.Find("Trees"));
            AddMeshColliders(GameObject.Find("Logs"));
            var temple = GameObject.Find("AncientTemple");
            AddMeshColliders(temple);
            var building = temple ? temple.transform.Find("Mh_Temple_Nike") : null;
            var facade = building ? building.GetComponentInChildren<MeshRenderer>() : null;
            if (!facade) return originalGoal;

            // La entrada queda al norte de la fachada, antes de tocar los escalones.
            Bounds bounds = facade.bounds;
            return new Vector3(bounds.center.x, bounds.min.y, bounds.max.z + EntranceClearance);
        }

        private static void AddTrunkColliders(GameObject trees)
        {
            if (!trees) return;
            foreach (var mesh in trees.GetComponentsInChildren<MeshFilter>())
            {
                if (!mesh.sharedMesh || mesh.GetComponent<Collider>()) continue;

                // La copa forma parte del modelo, pero solo el tronco bloquea el paso.
                Bounds bounds = mesh.sharedMesh.bounds;
                var trunk = mesh.gameObject.AddComponent<CapsuleCollider>();
                trunk.radius = TrunkRadius;
                trunk.height = TrunkHeight;
                trunk.center = Vector3.up * (bounds.min.y + TrunkHeight * .5f);
            }
        }

        private static void AddMeshColliders(GameObject group)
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
