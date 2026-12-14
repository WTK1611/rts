using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Landschaft.Tests
{
    /// <summary>Zoomkette (Wiki: Zoomkette): Erdball → Wanderkarte → Lager und zurück, Rand des Zooms der Spielkamera.</summary>
    [TestFixture, Category("Zoomkette")]
    public class ZoomketteTests
    {
        [Test]
        public void Reihenfolge()
        {
            Assert.AreEqual(Zoomkette.Stufe.Wanderkarte, Zoomkette.Naechste(Zoomkette.Stufe.Erdball, 1));
            Assert.AreEqual(Zoomkette.Stufe.Lager, Zoomkette.Naechste(Zoomkette.Stufe.Wanderkarte, 1));
            Assert.AreEqual(Zoomkette.Stufe.Wanderkarte, Zoomkette.Naechste(Zoomkette.Stufe.Lager, -1));
            Assert.AreEqual(Zoomkette.Stufe.Erdball, Zoomkette.Naechste(Zoomkette.Stufe.Wanderkarte, -1));
            Assert.AreEqual(Zoomkette.Stufe.Keine, Zoomkette.Naechste(Zoomkette.Stufe.Erdball, -1), "über den Erdball hinaus geht es nicht");
            Assert.AreEqual(Zoomkette.Stufe.Keine, Zoomkette.Naechste(Zoomkette.Stufe.Lager, 1), "das Lager ist die nächste Stufe");
            Assert.AreEqual(Zoomkette.Stufe.Keine, Zoomkette.Naechste(Zoomkette.Stufe.Keine, 1), "Kamera ohne Stufe: nichts");
        }

        [Test]
        public void Szenen_VorhandenUndInDerBuildListe()
        {
            EditorTools.ZoomketteEditor.InBuildListe();
            foreach (var p in Zoomkette.Pfade)
            {
                Assert.IsTrue(File.Exists(p), p);
                Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.path == p && s.enabled), "Build-Liste: " + p);
            }
        }

        [Test]
        public void Spielkamera_RandDesZooms()
        {
            var k = new GameObject("Zoom_Spielkamera").AddComponent<Spielkamera>();
            var alt = Spielkamera.Bodenhoehe; Spielkamera.Bodenhoehe = _ => 0f;
            try
            {
                k.MinAbstand = 6f; k.MaxAbstand = 260f; k.MinHoehe = 1.5f; k.Zoomstufe = Zoomkette.Stufe.Wanderkarte;
                k.Setze(Vector3.zero, 6f, 6f); Assert.AreEqual(1, k.AmRand, "ganz nah: weiter ins Lager");
                k.Setze(Vector3.zero, 260f, 400f); Assert.AreEqual(-1, k.AmRand, "ganz weit: weiter zum Erdball");
                k.Setze(Vector3.zero, 50f, 50f); Assert.AreEqual(0, k.AmRand);
                k.Setze(Vector3.zero, 30f, 6f); Assert.AreEqual(0, k.AmRand, "erst ankommen, dann weiter");
            }
            finally { Spielkamera.Bodenhoehe = alt; Object.DestroyImmediate(k.gameObject); }
        }

        [Test]
        public void Lager_ParkenUndWecken()
        {
            var alt = SceneManager.GetActiveScene();
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                var an = new GameObject("Lager_An"); SceneManager.MoveGameObjectToScene(an, s);
                var aus = new GameObject("Lager_Aus"); SceneManager.MoveGameObjectToScene(aus, s); aus.SetActive(false);
                float zeit = Time.timeScale; Time.timeScale = 3f;
                Zoomkette.ParkeLager(s);
                Assert.IsTrue(Zoomkette.LagerGeparkt); Assert.IsFalse(an.activeSelf, "geparkt: alles aus, nichts läuft");
                Time.timeScale = 1f;
                if (alt.IsValid()) SceneManager.SetActiveScene(alt);
                Zoomkette.WeckeLager();
                Assert.IsFalse(Zoomkette.LagerGeparkt);
                Assert.IsTrue(an.activeSelf, "geweckt: wieder an"); Assert.IsFalse(aus.activeSelf, "was vorher aus war, bleibt aus");
                Assert.AreEqual(s, SceneManager.GetActiveScene(), "Lager ist wieder die aktive Szene (Licht, Nebel)");
                Assert.AreEqual(3f, Time.timeScale, 0.001f, "Zeitraffer des Lagers zurück"); Time.timeScale = zeit;
            }
            finally { if (alt.IsValid()) SceneManager.SetActiveScene(alt); EditorSceneManager.CloseScene(s, true); }
        }
    }
}
