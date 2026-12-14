using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Regenbogen bei Sonne und Regen: ein Kreisbogen aus sieben Farbbändern, der wie ein echter Regenbogen
    /// 42° um den Gegenpunkt der Sonne liegt (von der Kamera aus gesehen; der Mittelpunkt liegt unter dem
    /// Horizont, also steht nur der obere Bogen über dem Land). Er erscheint, wenn es regnet (nicht schneit),
    /// die Sonne niedriger als 42° steht und nicht ganz hinter Wolken liegt, und blendet weich ein und aus.
    /// Das Mesh liegt im Abstand 1 vor der Kamera und wird mit <see cref="Abstand"/> skaliert.
    /// </summary>
    public sealed class Regenbogen : MonoBehaviour
    {
        public Camera Kamera;
        [Tooltip("Vorlage mit Shader Landschaft/Regenbogen; je Band eine Kopie")] public Material Vorlage;
        [Tooltip("Entfernung des Bogens von der Kamera (innerhalb der Himmelskuppel)")] public float Abstand = 110f;
        [Tooltip("Winkel des äußeren roten Randes zum Sonnengegenpunkt")] public float Winkel = 42.4f;
        [Tooltip("Breite eines Farbbands in Grad")] public float Bandbreite = 0.7f;
        public int Segmente = 64;
        [Range(0f, 1f)] public float Deckkraft = 0.9f;

        /// <summary>0 = unsichtbar, 1 = voll da.</summary>
        public float Staerke { get; private set; }

        static readonly Color[] Farben =
        {
            new Color(1.00f, 0.25f, 0.20f), new Color(1.00f, 0.60f, 0.15f), new Color(1.00f, 0.95f, 0.30f), new Color(0.35f, 0.85f, 0.35f),
            new Color(0.25f, 0.65f, 1.00f), new Color(0.30f, 0.35f, 0.95f), new Color(0.65f, 0.35f, 0.90f),
        };

        MeshRenderer mr; MaterialPropertyBlock block; static readonly int FarbeId = Shader.PropertyToID("_BaseColor");

        void Start()
        {
            var mesh = Baue();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            mr = gameObject.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            var mats = new Material[Farben.Length];
            var vorlage = Vorlage != null ? Vorlage : new Material(Shader.Find("Landschaft/Regenbogen"));
            for (int i = 0; i < mats.Length; i++) { mats[i] = new Material(vorlage) { name = "Regenbogen_" + i }; mats[i].SetColor(FarbeId, Farben[i]); }
            mr.sharedMaterials = mats;
            block = new MaterialPropertyBlock();
            mr.enabled = false;
        }

        /// <summary>Sieben Ringbänder (Submeshes) bei Abstand 1 in +z, uv.y 0 innen … 1 außen für weiche Kanten.</summary>
        Mesh Baue()
        {
            var verts = new System.Collections.Generic.List<Vector3>(); var uvs = new System.Collections.Generic.List<Vector2>();
            var mesh = new Mesh { name = "Regenbogen" }; mesh.subMeshCount = Farben.Length;
            var subs = new System.Collections.Generic.List<int>[Farben.Length];
            for (int b = 0; b < Farben.Length; b++)
            {
                subs[b] = new System.Collections.Generic.List<int>();
                float aussen = Winkel - b * Bandbreite, innen = aussen - Bandbreite;
                float ra = Mathf.Tan(aussen * Mathf.Deg2Rad), ri = Mathf.Tan(innen * Mathf.Deg2Rad);
                int start = verts.Count;
                for (int s = 0; s <= Segmente; s++)
                {   // nur der obere Teil des Kreises (−15° … 195°): der Rest läge ohnehin unter dem Boden
                    float phi = Mathf.Lerp(-15f, 195f, s / (float)Segmente) * Mathf.Deg2Rad;
                    float c = Mathf.Cos(phi), sn = Mathf.Sin(phi);
                    verts.Add(new Vector3(c * ri, sn * ri, 1f)); uvs.Add(new Vector2(s / (float)Segmente, 0f));
                    verts.Add(new Vector3(c * ra, sn * ra, 1f)); uvs.Add(new Vector2(s / (float)Segmente, 1f));
                }
                for (int s = 0; s < Segmente; s++)
                {
                    int k = start + s * 2;
                    subs[b].AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
                }
            }
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs);
            for (int b = 0; b < Farben.Length; b++) mesh.SetTriangles(subs[b], b);
            mesh.RecalculateBounds();
            return mesh;
        }

        void Update()
        {
            var tag = Tagesverlauf.Aktiv; var w = Wetter.Aktiv; var cam = Kamera != null ? Kamera : Camera.main;
            float ziel = 0f; Vector3 sonne = Vector3.up;
            if (tag != null && w != null && cam != null)
            {
                sonne = tag.Sonnenrichtung(tag.Zeit);
                float hoehe = Mathf.Asin(Mathf.Clamp(sonne.y, -1f, 1f)) * Mathf.Rad2Deg;
                if (!w.Schnee && sonne.y > 0.02f)
                    ziel = Mathf.Clamp01((w.Niederschlag - 0.05f) / 0.3f)          // es muss regnen
                         * Mathf.Clamp01((1f - w.Truebung) * 2.5f)                  // Sonne muss durchkommen (Regen trübt 0,75 → 0,63)
                         * Mathf.Clamp01((Winkel - hoehe) / 12f)                    // Sonne tief genug
                         * Mathf.Clamp01(tag.Tageslicht * 2f);
            }
            Staerke = Mathf.MoveTowards(Staerke, ziel, Time.deltaTime * 0.35f);
            if (mr == null) return;
            if (Staerke <= 0.005f) { mr.enabled = false; return; }
            mr.enabled = true;
            var gegen = -sonne;                                                   // Gegenpunkt der Sonne, von der Kamera aus
            transform.position = cam.transform.position + gegen * Abstand;
            transform.rotation = Quaternion.LookRotation(gegen, Vector3.up);
            transform.localScale = Vector3.one * Abstand;
            for (int i = 0; i < Farben.Length; i++)
            {
                var c = Farben[i]; c.a = Deckkraft * Staerke;
                block.SetColor(FarbeId, c); mr.SetPropertyBlock(block, i);
            }
        }
    }
}
