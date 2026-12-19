using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace YellowFront.EditorTools
{
    /// <summary>Opens a map and checks that the baked NavMesh still connects bases, supply piles and flanks.</summary>
    public static class NavCheck
    {
        public static string Run(string map)
        {
            EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Skirmish_{map}.unity", OpenSceneMode.Single);
            var t = Terrain.activeTerrain;
            Vector3 G(float x, float z) { var p = new Vector3(x, 0f, z); p.y = t.SampleHeight(p) + t.transform.position.y; return p; }
            var def = map == "Kursk" ? Kursk.Def : null;
            var pts = new System.Collections.Generic.List<(string, Vector3)> { ("PlayerHQ", MapBuilder.PlayerHq), ("EnemyHQ", MapBuilder.EnemyHq) };
            if (def != null) foreach (var s in def.supplies) pts.Add((s.name, G(s.pos.x, s.pos.z)));
            pts.Add(("WestFlank", G(-100f, -10f))); pts.Add(("EastFlank", G(100f, 10f))); pts.Add(("Hill252", G(0f, 0f)));
            pts.Add(("BetweenBerms", G(0f, -35f))); pts.Add(("RavineEast", G(150f, 40f))); pts.Add(("RavineWest", G(-150f, -40f)));
            var sb = new System.Text.StringBuilder();
            int bad = 0, n = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                if (!NavMesh.SamplePosition(pts[i].Item2, out var a, 6f, NavMesh.AllAreas)) { sb.AppendLine($"{pts[i].Item1}: OFF NAVMESH"); bad++; continue; }
                for (int j = i + 1; j < pts.Count; j++)
                {
                    if (!NavMesh.SamplePosition(pts[j].Item2, out var b, 6f, NavMesh.AllAreas)) continue;
                    var path = new NavMeshPath();
                    NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
                    n++;
                    if (path.status != NavMeshPathStatus.PathComplete) { sb.AppendLine($"{pts[i].Item1} -> {pts[j].Item1}: {path.status}"); bad++; }
                }
            }
            sb.Insert(0, $"{map}: {n} routes checked, {bad} problems\n");
            return sb.ToString();
        }
    }
}
