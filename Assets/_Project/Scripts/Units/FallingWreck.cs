using UnityEngine;
using YellowFront.Core;

namespace YellowFront.Units
{
    /// <summary>A shot-down plane: rolls, loses height, explodes on the ground and burns for a while.</summary>
    public class FallingWreck : MonoBehaviour
    {
        Vector3 velocity;
        float spin;

        public static void Drop(Transform model)
        {
            var copy = Instantiate(model.gameObject, model.position, model.rotation);
            copy.name = "FallingWreck";
            copy.transform.localScale = model.lossyScale;
            foreach (var c in copy.GetComponentsInChildren<Collider>()) Destroy(c);
            var w = copy.AddComponent<FallingWreck>();
            w.velocity = model.forward * 12f;
            w.spin = Random.value < 0.5f ? -140f : 140f;
        }

        void Update()
        {
            velocity += Vector3.down * 11f * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            transform.Rotate(18f * Time.deltaTime, 0f, spin * Time.deltaTime, Space.Self);
            var p = transform.position;
            float ground = Terrain.activeTerrain != null ? Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y : 0f;
            if (p.y > ground + 0.5f) return;
            p.y = ground + 0.4f;
            transform.position = p;
            Fx.Play("Explosion", p, Quaternion.identity);
            Sfx.Play(SfxKind.ExplosionBig, p, 0.05f);
            var fire = Fx.Play("Fire", p + Vector3.up, Quaternion.identity, false);
            if (fire != null) Destroy(fire, 15f);
            var burnt = new MaterialPropertyBlock();
            burnt.SetColor("_BaseColor", new Color(0.2f, 0.17f, 0.15f));
            foreach (var r in GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(burnt);
            Destroy(gameObject, 20f);
            enabled = false;
        }
    }
}
