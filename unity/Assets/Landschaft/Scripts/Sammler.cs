using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Sammelnder Mensch: läuft zu einem der Sträucher (Clip Laufen), sammelt dort (Sammeln), trägt die
    /// Beeren zum Lager (Tragen), lädt ab (Stehen) und beginnt von vorn. Der Korb hängt an der linken Hand
    /// und wird in LateUpdate aufrecht gehalten, damit er beim Armschwung nicht kippt.
    /// </summary>
    public sealed class Sammler : MonoBehaviour
    {
        public Transform[] Straeucher;
        public Vector3 Lager;
        [Tooltip("Einheiten je Sekunde")] public float Tempo = 0.5f;
        public float SammelDauer = 4f;
        public float Pause = 1.5f;
        public float Drehen = 300f;
        public Transform Korb;
        [Tooltip("Halbbreite für das Ausweichen")] public float Koerper = 0.2f;
        public int Seed;

        enum Zustand { Hin, Sammeln, Zurueck, Abladen }
        Zustand zustand;
        Vector3 ziel;
        Transform strauch;
        float rest, bestAbstand, stockt;
        int seite;
        ClipSpieler clips;
        System.Random rng;

        void Start()
        {
            clips = GetComponent<ClipSpieler>();
            rng = new System.Random(Seed * 7919 + Mathf.Abs(name.GetHashCode()) % 100000);
            transform.position = Gelaende.AufBoden(transform.position);
            Los();
        }

        void Los()
        {
            if (Straeucher == null || Straeucher.Length == 0) { clips?.Spiele("Stehen"); enabled = false; return; }
            strauch = Straeucher[rng.Next(Straeucher.Length)];
            var zumLager = Lager - strauch.position; zumLager.y = 0f; zumLager.Normalize();
            var seit = Vector3.Cross(Vector3.up, zumLager);
            ziel = strauch.position + zumLager * 0.5f + seit * ((float)rng.NextDouble() - 0.5f) * 0.4f;
            ziel.y = transform.position.y;
            zustand = Zustand.Hin; Neu();
            clips?.Spiele("Laufen");
        }

        void Update()
        {
            switch (zustand)
            {
                case Zustand.Hin:
                    if (Geh(ziel))
                    {
                        zustand = Zustand.Sammeln; rest = SammelDauer;
                        var d = strauch.position - transform.position; d.y = 0f;
                        if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
                        clips?.Spiele("Sammeln");
                    }
                    break;
                case Zustand.Sammeln:
                    rest -= Time.deltaTime;
                    if (rest <= 0f)
                    {
                        zustand = Zustand.Zurueck;
                        double a = rng.NextDouble() * Mathf.PI * 2.0; float r = 0.6f + (float)rng.NextDouble() * 0.6f;
                        ziel = Lager + new Vector3(Mathf.Cos((float)a) * r, 0f, Mathf.Sin((float)a) * r); ziel.y = transform.position.y;
                        ziel = Hindernisse.Schiebe(ziel, Koerper + 0.2f);                 // Ablageplatz nie im Feuer oder Zelt
                        Neu(); clips?.Spiele("Tragen");
                    }
                    break;
                case Zustand.Zurueck:
                    if (Geh(ziel))
                    {
                        zustand = Zustand.Abladen; rest = Pause;
                        Stamm.Aktiv?.Fuege("Beeren", 3);                         // eine Korbladung Beeren für den Stamm
                        var d = Lager - transform.position; d.y = 0f;
                        if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
                        clips?.Spiele("Stehen");
                    }
                    break;
                case Zustand.Abladen:
                    rest -= Time.deltaTime;
                    if (rest <= 0f) Los();
                    break;
            }
        }

        void Neu() { seite = 0; bestAbstand = float.MaxValue; stockt = 0f; }

        /// <summary>Dreht sich zum Ziel und geht hin, um Hindernisse herum; true, sobald es erreicht ist
        /// (oder der Weg seit Sekunden nicht kürzer wird, damit niemand ewig vor einem Felsen tritt).</summary>
        bool Geh(Vector3 z)
        {
            var p = transform.position;
            var d = z - p; d.y = 0f;
            float abstand = d.magnitude;
            if (abstand < 0.05f) return true;
            if (abstand < bestAbstand - 0.02f) { bestAbstand = abstand; stockt = 0f; }
            else if ((stockt += Time.deltaTime) > 5f) return true;
            var richtung = Hindernisse.Lenke(p, z, Koerper, ref seite, true);
            if (richtung.sqrMagnitude < 1e-6f) richtung = d.normalized;
            var soll = Quaternion.LookRotation(richtung, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, soll, Drehen * Time.deltaTime);
            if (Quaternion.Angle(transform.rotation, soll) < 50f)
                transform.position = Gelaende.AufBoden(Hindernisse.Schiebe(p + richtung * Mathf.Min(Tempo * Time.deltaTime, abstand), Koerper));
            return false;
        }

        void LateUpdate()
        {
            if (Korb != null) Korb.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        }
    }
}
