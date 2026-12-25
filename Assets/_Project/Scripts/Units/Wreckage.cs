using UnityEngine;
using YellowFront.Buildings;
using YellowFront.Core;

namespace YellowFront.Units
{
    /// <summary>What is left behind: burning tank and truck hulks, fallen soldiers, rubble and fire for buildings.</summary>
    public static class Wreckage
    {
        static MaterialPropertyBlock burnt;

        /// <summary>Weapon down across the chest (a shouldered rifle would point at the sky) and limbs sprawled.</summary>
        static void Slump(Transform corpse)
        {
            var parts = corpse.GetComponentsInChildren<Transform>(true);
            foreach (var t in parts)
            {
                if (t.name.EndsWith("Aim") && t.gameObject.activeSelf)
                {
                    t.gameObject.SetActive(false);
                    var carried = t.name[..^3];   // bodyAim -> body, bodyBAim -> bodyB
                    foreach (var o in parts) if (o.name == carried) o.gameObject.SetActive(true);
                }
                else if (t.name is "legL" or "legR")
                    t.localRotation = Quaternion.Euler(Random.Range(-25f, 10f), 0f, (t.name == "legL" ? -1f : 1f) * Random.Range(4f, 18f));
                else if (t.name is "kneeL" or "kneeR")
                    t.localRotation = Quaternion.Euler(Random.Range(0f, 40f), 0f, 0f);
            }
        }

        public static void Spawn(Health victim)
        {
            var pos = victim.transform.position;
            if (victim.TryGetComponent<Building>(out var building))
            {
                BuildingStates.SpawnRuin(building);
                float r = Mathf.Max(building.Data.footprint.x, building.Data.footprint.y) * 0.3f;
                for (int i = 0; i < 4; i++)
                {
                    var o = new Vector3(Random.Range(-r, r), 1.5f, Random.Range(-r, r));
                    Fx.Play("Explosion", pos + o, Quaternion.identity);
                    var fire = Fx.Play("Fire", pos + o * 0.8f, Quaternion.identity, false);
                    if (fire != null) Object.Destroy(fire, 45f);
                }
                return;
            }

            if (!victim.TryGetComponent<Unit>(out var unit)) return;
            var model = victim.transform.Find("Model");
            bool infantry = unit.Data.armor == ArmorType.Infantry;
            if (!infantry) Fx.Play("Explosion", pos + Vector3.up, Quaternion.identity);
            if (model == null) return;
            if (victim.TryGetComponent<Targetable>(out var target) && target.Airborne) { FallingWreck.Drop(model); return; }

            var hulk = Object.Instantiate(model.gameObject, model.position, model.rotation);
            hulk.name = infantry ? "Body" : "Wreck";
            hulk.transform.localScale = model.lossyScale;
            foreach (var c in hulk.GetComponentsInChildren<Collider>()) Object.Destroy(c);

            if (infantry)
            {
                Slump(hulk.transform);
                hulk.transform.rotation = Quaternion.Euler(-88f, Random.Range(0f, 360f), 0f);
                hulk.transform.position = pos + Vector3.up * 0.25f;
                Object.Destroy(hulk, 20f);
            }
            else
            {
                burnt ??= new MaterialPropertyBlock();
                burnt.SetColor("_BaseColor", new Color(0.2f, 0.17f, 0.15f));
                foreach (var r in hulk.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(burnt);
                var fire = Fx.Play("Fire", pos + Vector3.up * 1.4f, Quaternion.identity, false);
                if (fire != null) Object.Destroy(fire, 30f);
                Object.Destroy(hulk, 60f);
            }
        }
    }
}
