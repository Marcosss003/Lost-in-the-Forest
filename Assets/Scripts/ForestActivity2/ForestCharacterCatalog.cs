using UnityEngine;

namespace Magasa.Forest
{
    // El editor guarda estas referencias; la partida usa el mismo catálogo al cargar la escena.
    public sealed class ForestCharacterCatalog : ScriptableObject
    {
        public GameObject caballero;

        // Las dos variantes mantienen su propio prefab, rig y clips.
        public GameObject explorador;
        public GameObject guardian;
    }
}
