using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace YellowFront.Core
{
    /// <summary>Slides the sun's light cookie so cloud shadows drift across the battlefield.</summary>
    public class CloudDrift : MonoBehaviour
    {
        [SerializeField] Vector2 wind = new(2.2f, 1.1f);
        UniversalAdditionalLightData data;

        void Awake() => data = GetComponent<UniversalAdditionalLightData>();

        void Update()
        {
            if (data != null) data.lightCookieOffset += wind * Time.deltaTime;
        }
    }
}
