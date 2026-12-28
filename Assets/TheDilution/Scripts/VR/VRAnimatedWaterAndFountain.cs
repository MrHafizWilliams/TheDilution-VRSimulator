using UnityEngine;

namespace TheDilution.VR
{
    /// <summary>
    /// Animates the exterior Hospital Healing Courtyard Reflection Pool water ripples
    /// and arching fountain jets so the landscaped campus feels bright and alive in VR.
    /// </summary>
    public class VRAnimatedWaterAndFountain : MonoBehaviour
    {
        public Renderer waterSurfaceRenderer;
        public Transform[] fountainJetColumns = new Transform[0];
        public Transform[] rippleRings = new Transform[0];
        public float scrollSpeedU = 0.025f;
        public float scrollSpeedV = 0.018f;

        private Vector3[] _jetBaseScales;
        private Vector3[] _ringBaseScales;

        private void Awake()
        {
            if (fountainJetColumns != null)
            {
                _jetBaseScales = new Vector3[fountainJetColumns.Length];
                for (int i = 0; i < fountainJetColumns.Length; i++)
                {
                    if (fountainJetColumns[i] != null) _jetBaseScales[i] = fountainJetColumns[i].localScale;
                }
            }
            if (rippleRings != null)
            {
                _ringBaseScales = new Vector3[rippleRings.Length];
                for (int i = 0; i < rippleRings.Length; i++)
                {
                    if (rippleRings[i] != null) _ringBaseScales[i] = rippleRings[i].localScale;
                }
            }
        }

        private void Update()
        {
            float t = Time.time;
            if (waterSurfaceRenderer != null && waterSurfaceRenderer.sharedMaterial != null)
            {
                Vector2 offset = new Vector2(Mathf.Repeat(t * scrollSpeedU, 1f), Mathf.Repeat(t * scrollSpeedV, 1f));
                waterSurfaceRenderer.material.SetTextureOffset("_BaseMap", offset);
                waterSurfaceRenderer.material.SetTextureOffset("_BumpMap", offset * 1.4f);
            }

            if (fountainJetColumns != null && _jetBaseScales != null)
            {
                for (int i = 0; i < fountainJetColumns.Length; i++)
                {
                    var jt = fountainJetColumns[i];
                    if (jt == null) continue;
                    float pulse = 0.88f + 0.16f * Mathf.Sin(t * 5.2f + i * 1.7f);
                    Vector3 bs = _jetBaseScales[i];
                    jt.localScale = new Vector3(bs.x, bs.y * pulse, bs.z);
                }
            }

            if (rippleRings != null && _ringBaseScales != null)
            {
                for (int i = 0; i < rippleRings.Length; i++)
                {
                    var rr = rippleRings[i];
                    if (rr == null) continue;
                    float cycle = Mathf.Repeat(t * 0.55f + i * 0.33f, 1f);
                    Vector3 bs = _ringBaseScales[i];
                    float s = Mathf.Lerp(0.55f, 1.45f, cycle);
                    rr.localScale = new Vector3(bs.x * s, bs.y, bs.z * s);
                }
            }
        }
    }
}
