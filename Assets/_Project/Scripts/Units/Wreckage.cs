using UnityEngine;
using YellowFront.Buildings;
using YellowFront.Core;

namespace YellowFront.Units
{
    /// <summary>What is left behind: burning tank and truck hulks, fallen soldiers, rubble and fire for buildings.</summary>
    public static class Wreckage
    {
        static MaterialPropertyBlock burnt;

        public static void Spawn(Health victim)
        {
            var pos = victim.transform.position;
            if (victim.TryGetComponent<Building>(out var building))
            {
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
            bool infantry = unit.Data.fuelCapacity <= 0f;
            if (!infantry) Fx.Play("Explosion", pos + Vector3.up, Quaternion.identity);
            if (model == null) return;

            var hulk = Object.Instantiate(model.gameObject, model.position, model.rotation);
            hulk.name = infantry ? "Body" : "Wreck";
            hulk.transform.localScale = model.lossyScale;
            foreach (var c in hulk.GetComponentsInChildren<Collider>()) Object.Destroy(c);

            if (infantry)
            {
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
