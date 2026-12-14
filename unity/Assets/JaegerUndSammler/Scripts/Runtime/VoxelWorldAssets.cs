using UnityEngine;

namespace JaegerUndSammler
{
    /// <summary>
    /// References to the material assets (created by the editor setup). This makes sure
    /// URP/Lit with the required keywords is included in builds.
    /// </summary>
    [CreateAssetMenu(menuName = "Jäger & Sammler/Voxel World Assets", fileName = "VoxelWorldAssets")]
    public sealed class VoxelWorldAssets : ScriptableObject
    {
        public Material opaque;
        public Material cutout;
        public Material water;
        [Tooltip("Optional: MagicaVoxel models (.bytes) that replace procedural models. Name: <PropKind>_<Variant>, e.g. TreeDeciduous_0")]
        public TextAsset[] voxModels;
    }
}
