using System.Text;
using JaegerUndSammler.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace JaegerUndSammler
{
    /// <summary>uGUI HUD, built entirely in code (no prefab needed).</summary>
    public sealed class HudView : MonoBehaviour
    {
        GameBootstrap game;
        Font font;
        Text status, stock, message, help;
        GameObject helpPanel;
        static readonly Color Panel = new Color(0.11f, 0.08f, 0.06f, 0.78f);
        static readonly Color Accent = new Color(0.95f, 0.72f, 0.36f);
        static readonly Color ButtonCol = new Color(0.24f, 0.17f, 0.11f, 0.92f);

        public static HudView Create(GameBootstrap game)
        {
            EnsureEventSystem();
            var go = new GameObject("HUD");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.6f;
            go.AddComponent<GraphicRaycaster>();
            var hud = go.AddComponent<HudView>();
            hud.game = game;
            hud.Build();
            return hud;
        }

        static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = (RectTransform)transform;

            // Top left: title + status
            var top = PanelRect(root, "Status", new Vector2(0, 1), new Vector2(16, -16), new Vector2(430, 118));
            var title = Label(top, "Jäger & Sammler  ·  Voxel-Prototyp", 22, FontStyle.Bold, Accent);
            Place(title, new Vector2(14, -10), new Vector2(410, 30));
            status = Label(top, "", 17, FontStyle.Normal, Color.white);
            Place(status, new Vector2(14, -42), new Vector2(410, 72));

            // Top right: stock
            var res = PanelRect(root, "Vorrat", new Vector2(1, 1), new Vector2(-16, -16), new Vector2(250, 176));
            var rt = Label(res, "Vorrat", 19, FontStyle.Bold, Accent);
            Place(rt, new Vector2(14, -10), new Vector2(220, 26));
            stock = Label(res, "", 17, FontStyle.Normal, Color.white);
            Place(stock, new Vector2(14, -38), new Vector2(220, 136));

            // Message centred at the top
            message = Label(root, "", 20, FontStyle.Bold, Color.white);
            message.alignment = TextAnchor.MiddleCenter;
            var mrt = message.rectTransform;
            mrt.anchorMin = mrt.anchorMax = new Vector2(0.5f, 1);
            mrt.pivot = new Vector2(0.5f, 1);
            mrt.anchoredPosition = new Vector2(0, -22);
            mrt.sizeDelta = new Vector2(800, 34);
            var sh = message.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.8f);
            sh.effectDistance = new Vector2(2, -2);

            // Bottom: buttons
            var bar = new GameObject("Leiste", typeof(RectTransform)).GetComponent<RectTransform>();
            bar.SetParent(root, false);
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0);
            bar.pivot = new Vector2(0.5f, 0);
            bar.anchoredPosition = new Vector2(0, 16);
            bar.sizeDelta = new Vector2(1100, 52);
            var hl = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 8; hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = true; hl.childControlHeight = true;
            hl.childForceExpandWidth = false; hl.childForceExpandHeight = true;

            Button(bar, "Frühling", () => game.Clock.JumpToSeason(Season.Spring));
            Button(bar, "Sommer", () => game.Clock.JumpToSeason(Season.Summer));
            Button(bar, "Herbst", () => game.Clock.JumpToSeason(Season.Autumn));
            Button(bar, "Winter", () => game.Clock.JumpToSeason(Season.Winter));
            Button(bar, "Tag / Nacht", () => game.SetNight(!game.Clock.IsNight));
            Button(bar, "Zeit ×", () => game.CycleTimeScale());
            Button(bar, "Lager", () => game.Rig.SetFocus(game.CampPosition));
            Button(bar, "Neue Welt", () => { if (!game.gallery) game.StartWorld(game.seed + 1); });
            Button(bar, "Hilfe", ToggleHelp);

            // Help
            var hp = PanelRect(root, "Hilfe", new Vector2(0, 0), new Vector2(16, 84), new Vector2(520, 232));
            helpPanel = hp.gameObject;
            help = Label(hp, "", 16, FontStyle.Normal, Color.white);
            Place(help, new Vector2(14, -12), new Vector2(495, 210));
            help.text =
                "<b>Steuerung</b>\n" +
                "Linksklick Boden: Stamm hingehen lassen\n" +
                "Linksklick Baum / Busch / Stein / Pilz: sammeln\n" +
                "Linksklick Figur: auswählen (Shift: dazu), Tab: alle\n" +
                "Rechts- oder Mitteltaste ziehen / WASD: Karte schieben\n" +
                "Mausrad: Zoom   ·   Q / E: Ansicht drehen\n" +
                "1–4: Jahreszeit   ·   N: Tag/Nacht   ·   T: Zeitraffer\n" +
                "Leertaste: Pause   ·   F: zum Lager   ·   H: Hilfe\n" +
                "Touch: 1 Finger schieben, 2 Finger zoomen/drehen";
            help.supportRichText = true;
        }

        public void ToggleHelp() { if (helpPanel != null) helpPanel.SetActive(!helpPanel.activeSelf); }

        RectTransform PanelRect(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = Panel;
            return rt;
        }

        Text Label(RectTransform parent, string text, int size, FontStyle style, Color col)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            return t;
        }

        static void Place(Text t, Vector2 pos, Vector2 size)
        {
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        void Button(RectTransform bar, string label, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(bar, false);
            go.GetComponent<Image>().color = ButtonCol;
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = Mathf.Max(96, label.Length * 11 + 28);
            var b = go.GetComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1.25f, 1.15f, 1f);
            colors.pressedColor = new Color(0.8f, 0.7f, 0.6f);
            b.colors = colors;
            b.onClick.AddListener(onClick);
            var t = Label((RectTransform)go.transform, label, 17, FontStyle.Bold, Accent);
            t.alignment = TextAnchor.MiddleCenter;
            var rt = t.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        readonly StringBuilder sb = new StringBuilder();
        float refresh;

        void Update()
        {
            if (game == null || game.Clock == null) return;
            refresh -= Time.unscaledDeltaTime;
            if (refresh > 0) return;
            refresh = 0.2f;
            var c = game.Clock;
            float h = c.ClockHours;
            int hh = Mathf.FloorToInt(h), mm = Mathf.FloorToInt((h - hh) * 60f);
            sb.Clear();
            sb.Append(GameClock.SeasonNameDe(c.Season)).Append(", Tag ").Append(GameClock.DayOfSeasonAt(c.gameTime))
              .Append(" · Jahr ").Append(GameClock.YearAt(c.gameTime)).Append('\n');
            sb.Append(GameClock.PhaseNameDe(c.Phase)).Append(' ').Append(hh.ToString("00")).Append(':').Append(mm.ToString("00"));
            if (GameClock.IsFullMoonNight(c.gameTime)) sb.Append(" · Vollmond");
            sb.Append(c.paused ? " · Pause" : c.timeScale > 1.01f ? $" · Zeit ×{c.timeScale:0}" : "").Append('\n');
            if (game.gallery) sb.Append("Modell-Galerie");
            else
            {
                sb.Append("Seed ").Append(game.seed).Append(" · Stamm ").Append(game.Tribe.Count);
                if (game.World != null && game.World.PendingCount > 0) sb.Append(" · lädt ").Append(game.World.PendingCount);
            }
            status.text = sb.ToString();

            sb.Clear();
            foreach (var kv in game.Stock) sb.Append(kv.Key).Append(": ").Append(kv.Value).Append('\n');
            stock.text = sb.ToString();

            float age = Time.time - game.MessageTime;
            message.text = age < 4.5f ? game.LastMessage : "";
            message.color = new Color(1, 1, 1, Mathf.Clamp01(4.5f - age));
        }
    }
}
