using UnityEngine;

namespace YellowFront.Units
{
    /// <summary>
    /// Applies a team colour to renderers. Only material slots whose material name starts with "TeamColor" are replaced,
    /// so artists keep their own textures on everything else (name one material "TeamColor" in Blender).
    /// </summary>
    public static class TeamMaterials
    {
        public const string SlotPrefix = "TeamColor";

        public static void Apply(Renderer[] renderers, Material teamMaterial)
        {
            if (renderers == null || teamMaterial == null) return;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i].name.StartsWith(SlotPrefix))
                    {
                        mats[i] = teamMaterial;
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }
    }
}
