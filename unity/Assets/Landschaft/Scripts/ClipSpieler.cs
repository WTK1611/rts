using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Landschaft
{
    /// <summary>
    /// Spielt die Animationsclips einer FBX-Figur (Menschen, Tiere; Rig "Generic", kein Animator-Controller)
    /// über die Playables-API ab: Überblenden zwischen zwei Clips und eigene Schleife, denn die importierten
    /// Clips sind nicht als Loop markiert. Clipnamen ohne Rig-Vorsilbe ("Laufen" findet "Frau_01_Rig|Laufen").
    /// Der Szenenbauer setzt <see cref="Clips"/> aus den Sub-Assets der FBX.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class ClipSpieler : MonoBehaviour
    {
        public AnimationClip[] Clips;
        public string Start = "Stehen";
        [Tooltip("Abspielgeschwindigkeit aller Clips")] public float Tempo = 1f;
        [Tooltip("Zweite Fassung der Figur (Modellstil Low-Poly), die denselben Clip spielt, solange sie sichtbar ist")] public ClipSpieler Begleiter;

        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        readonly AnimationClipPlayable[] slot = new AnimationClipPlayable[2];
        readonly float[] laenge = new float[2];
        readonly bool[] schleife = new bool[2];
        int aktiv = -1;
        float blend = 1f, blendDauer;
        string aktuell;

        public string Aktuell => aktuell;
        string zuletzt;

        void OnEnable()
        {
            var an = GetComponent<Animator>();
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;
            graph = PlayableGraph.Create(name + " Clips");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            var output = AnimationPlayableOutput.Create(graph, "Anim", an);
            output.SetSourcePlayable(mixer);
            graph.Play();
            aktiv = -1; aktuell = null;
            // nach einer Pause (Lager geparkt, Zoomkette) mit dem letzten Clip weitermachen, sonst mit dem Start-Clip
            string weiter = !string.IsNullOrEmpty(zuletzt) ? zuletzt : Start; zuletzt = null;
            if (!string.IsNullOrEmpty(weiter)) Spiele(weiter, 0f);
        }

        void OnDisable()
        {
            zuletzt = aktuell;
            if (graph.IsValid()) graph.Destroy();
            slot[0] = default; slot[1] = default; aktiv = -1; aktuell = null;
        }

        public AnimationClip Finde(string clipName)
        {
            if (Clips == null || string.IsNullOrEmpty(clipName)) return null;
            foreach (var c in Clips)
                if (c != null && (c.name == clipName || c.name.EndsWith("|" + clipName))) return c;
            return null;
        }

        public bool Hat(string clipName) => Finde(clipName) != null;

        /// <summary>Blendet auf den Clip über. Schleife: Clip wiederholt sich; sonst bleibt das letzte Bild stehen.
        /// Gibt false zurück, wenn die Figur den Clip nicht hat (dann läuft der bisherige weiter).</summary>
        public bool Spiele(string clipName, float ueberblenden = 0.25f, bool loop = true)
        {
            if (clipName == aktuell) return true;
            var clip = Finde(clipName);
            if (clip == null || !graph.IsValid()) return false;
            int neu = aktiv < 0 ? 0 : 1 - aktiv;
            Leeren(neu);
            slot[neu] = AnimationClipPlayable.Create(graph, clip);
            slot[neu].SetApplyFootIK(false);
            laenge[neu] = clip.length; schleife[neu] = loop;
            graph.Connect(slot[neu], 0, mixer, neu);
            aktiv = neu; aktuell = clipName;
            blendDauer = ueberblenden;
            blend = ueberblenden <= 0f || !slot[1 - neu].IsValid() ? 1f : 0f;
            Gewichte();
            return true;
        }

        void Update()
        {
            Fuehre();
            if (aktiv < 0 || !graph.IsValid()) return;
            if (blend < 1f)
            {
                blend = blendDauer <= 0f ? 1f : Mathf.Min(1f, blend + Time.deltaTime / blendDauer);
                Gewichte();
            }
            for (int i = 0; i < 2; i++)
            {
                if (!slot[i].IsValid()) continue;
                slot[i].SetSpeed(Tempo);
                if (schleife[i] && laenge[i] > 0f)
                {
                    double t = slot[i].GetTime();
                    if (t >= laenge[i]) slot[i].SetTime(t % laenge[i]);
                }
            }
            if (blend >= 1f) Leeren(1 - aktiv);
        }

        /// <summary>Begleiter (Low-Poly-Fassung) auf denselben Clip und dasselbe Tempo bringen; er wird beim Umschalten aktiv
        /// und übernimmt dann sofort den laufenden Clip.</summary>
        void Fuehre()
        {
            var b = Begleiter;
            if (b == null || !b.isActiveAndEnabled) return;
            b.Tempo = Tempo;
            if (aktuell != null && b.Aktuell != aktuell) b.Spiele(aktuell, b.Aktuell == null ? 0f : blendDauer, aktiv < 0 || schleife[aktiv]);
        }

        void Gewichte()
        {
            mixer.SetInputWeight(aktiv, blend);
            if (slot[1 - aktiv].IsValid()) mixer.SetInputWeight(1 - aktiv, 1f - blend);
        }

        void Leeren(int i)
        {
            if (!slot[i].IsValid()) return;
            graph.Disconnect(mixer, i);
            slot[i].Destroy();
            slot[i] = default;
        }
    }
}
