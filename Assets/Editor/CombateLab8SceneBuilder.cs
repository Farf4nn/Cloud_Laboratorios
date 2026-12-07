using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Cloud2026.Services;
using Cloud2026.UI;

namespace Cloud2026.EditorTools
{
    public static class CombateLab8SceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/CombateLab8.unity";

        [MenuItem("Cloud2026/Crear escena Combate Lab 8")]
        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var canvas = UiFactory.CreateCanvas();
            var resources = UiFactory.Resources();
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var services = new GameObject("Servicios Lab 8", typeof(UGSAuthService), typeof(ReproductorCombate));
            var auth = services.GetComponent<UGSAuthService>();
            var reproductor = services.GetComponent<ReproductorCombate>();

            var root = UiFactory.CreatePanel(canvas.transform, "CombateLab8Panel", 1720, true);
            UiFactory.CreateText(root.transform, resources, "Title", "LAB 8 · COMBATE AUTORITATIVO", 40, 60, Color.white);
            UiFactory.CreateText(root.transform, resources, "Instructions",
                "La nube valida el equipo, genera la semilla, guarda el resultado y devuelve el battle log. El cliente solo lo reproduce.", 19, 48, UiFactory.SubtleText);
            var status = UiFactory.CreateText(root.transform, resources, "Status", "Pulsa Iniciar sesión anónima para comenzar.", 20, 44, Color.white);
            var state = UiFactory.CreateText(root.transform, resources, "BalanceInventory", "Saldo e inventario aparecerán al completar una operación.", 20, 54, new Color(0.6f, 1f, 0.75f));

            var row = new GameObject("Botones", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(root.transform, false);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 10; layout.childControlWidth = true; layout.childForceExpandWidth = true;
            layout.childControlHeight = true; layout.childForceExpandHeight = false;
            UiFactory.SetPreferredHeight(row, 70);
            var login = UiFactory.CreateButton(row.transform, resources, "Login", "Iniciar sesión anónima", 66, 20);
            var buy = UiFactory.CreateButton(row.transform, resources, "BuyHero", "Preparar guerrero", 66, 20);
            var fight = UiFactory.CreateButton(row.transform, resources, "Fight", "PelearAsync · Bandidos", 66, 20);
            var repeat = UiFactory.CreateButton(row.transform, resources, "Repeat", "RepetirAsync", 66, 20);
            var trap = UiFactory.CreateButton(row.transform, resources, "Trap", "Intento inválido / trampa", 66, 20);
            var invalid = UiFactory.CreateButton(row.transform, resources, "InvalidCases", "Probar cuatro rechazos", 66, 20);

            UiFactory.CreateText(root.transform, resources, "ReplayHeader", "REPRODUCCIÓN PASO A PASO DEL JSON", 24, 38, Color.white);
            var scrollObject = new GameObject("BattleLogScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollObject.transform.SetParent(root.transform, false);
            scrollObject.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.08f, 0.9f);
            UiFactory.SetPreferredHeight(scrollObject, 440);
            var scrollRect = scrollObject.GetComponent<RectTransform>();
            scrollRect.sizeDelta = new Vector2(1600, 440);
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewport.transform.SetParent(scrollObject.transform, false);
            var viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero; viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(12, 10); viewportRect.offsetMax = new Vector2(-12, -10);
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;
            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 1); contentRect.anchorMax = Vector2.one;
            contentRect.pivot = new Vector2(0.5f, 1); contentRect.anchoredPosition = Vector2.zero;
            var contentLayout = content.GetComponent<VerticalLayoutGroup>();
            contentLayout.childControlWidth = true; contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true; contentLayout.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var log = UiFactory.CreateText(content.transform, resources, "BattleLog", "Aún no hay un battle log. Inicia sesión, prepara el guerrero y pelea.", 17, 0, Color.white, TextAlignmentOptions.TopLeft);
            log.textWrappingMode = TextWrappingModes.Normal; log.overflowMode = TextOverflowModes.Overflow;
            var logLayout = log.GetComponent<LayoutElement>();
            logLayout.preferredHeight = -1; logLayout.minHeight = 0;
            scrollObject.GetComponent<ScrollRect>().content = contentRect;
            scrollObject.GetComponent<ScrollRect>().viewport = viewportRect;

            var player = new GameObject("ControladorCombateLab8", typeof(CombateLab8UI));
            var ui = new SerializedObject(player.GetComponent<CombateLab8UI>());
            Wire(ui, "auth", auth); Wire(ui, "reproductor", reproductor);
            Wire(ui, "loginButton", login); Wire(ui, "pelearButton", fight); Wire(ui, "repetirButton", repeat);
            Wire(ui, "trampaButton", trap); Wire(ui, "invalidosButton", invalid); Wire(ui, "comprarButton", buy);
            Wire(ui, "statusText", status); Wire(ui, "estadoText", state);
            ui.ApplyModifiedPropertiesWithoutUndo();

            var playback = new SerializedObject(reproductor);
            Wire(playback, "registroText", log);
            Wire(playback, "registroScroll", scrollObject.GetComponent<ScrollRect>());
            playback.FindProperty("segundosPorAccion").floatValue = 0.12f;
            playback.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes;
            if (System.Array.FindIndex(scenes, s => s.path == ScenePath) < 0)
            {
                var updated = new EditorBuildSettingsScene[scenes.Length + 1];
                scenes.CopyTo(updated, 0); updated[scenes.Length] = new EditorBuildSettingsScene(ScenePath, true);
                EditorBuildSettings.scenes = updated;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Escena Lab 8 creada: " + ScenePath);
        }

        private static void Wire(SerializedObject target, string field, Object value)
        {
            target.FindProperty(field).objectReferenceValue = value;
        }
    }
}
