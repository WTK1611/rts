using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Landschaft
{
    /// <summary>
    /// Autofokus für die Tiefenschärfe: tastet den Blickstrahl der Kamera am Gelände entlang ab und zieht
    /// die Fokusentfernung des Volumes weich dorthin, so dass der Hintergrund verschwimmt.
    /// </summary>
    public sealed class Schaerfe : MonoBehaviour
    {
        public Volume Volume;
        public float MinAbstand = 2f, MaxAbstand = 60f, Tempo = 2f;

        DepthOfField dof; float fokus = 12f;

        void Update()
        {
            if (Volume == null) return;
            if (dof == null && !Volume.profile.TryGet(out dof)) return;
            float ziel = MaxAbstand;
            var g = Gelaende.Aktiv;
            if (g != null)
            {
                var p = transform.position; var d = transform.forward;
                for (float t = 0.5f; t < MaxAbstand; t += 0.5f)
                {
                    var q = p + d * t;
                    if (q.y <= Mathf.Max(g.Hoehe(q.x, q.z), g.Wasser)) { ziel = t; break; }
                }
            }
            ziel = Mathf.Clamp(ziel, MinAbstand, MaxAbstand);
            fokus = Mathf.Lerp(fokus, ziel, 1f - Mathf.Exp(-Tempo * Time.deltaTime));
            dof.focusDistance.value = fokus;
        }
    }
}
