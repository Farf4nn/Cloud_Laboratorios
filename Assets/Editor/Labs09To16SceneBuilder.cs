using System.IO;
using Cloud2026.Services;
using Cloud2026.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Cloud2026.EditorTools
{
    public static class Labs09To16SceneBuilder
    {
        [MenuItem("Cloud2026/Crear escenas Labs 09-16")]
        public static void CreateScenes()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
            var canvas=UiFactory.CreateCanvas(); var res=UiFactory.Resources();
            new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            var services=new GameObject("Servicios Labs 09-16",typeof(UGSAuthService),typeof(Labs09To16Client),typeof(Lab13AnalyticsConsent),typeof(ReproductorCombate));
            var root=UiFactory.CreatePanel(canvas.transform,"Labs0916Panel",1720,true);
            UiFactory.CreateText(root.transform,res,"Title","LABORATORIOS 09–16 · EVIDENCIAS",36,56,Color.white);
            UiFactory.CreateText(root.transform,res,"Subtitle","PvP público · progresión · ranking · LiveOps · Analytics · auditoría",18,40,UiFactory.SubtleText);
            var controller=new GameObject("ControladorLabs0916",typeof(Labs09To16Panel));
            var output=UiFactory.CreateText(root.transform,res,"Output","Inicia sesión y ejecuta los botones. La respuesta JSON aparece aquí y en Console.",16,250,Color.white,TextAlignmentOptions.TopLeft);
            var authSo=new SerializedObject(services.GetComponent<UGSAuthService>()); authSo.FindProperty("initializeOnAwake").boolValue=false; authSo.FindProperty("environmentName").stringValue="development"; authSo.ApplyModifiedPropertiesWithoutUndo();
            var so=new SerializedObject(controller.GetComponent<Labs09To16Panel>());
            so.FindProperty("auth").objectReferenceValue=services.GetComponent<UGSAuthService>();
            so.FindProperty("labs").objectReferenceValue=services.GetComponent<Labs09To16Client>();
            so.FindProperty("combat").objectReferenceValue=services.GetComponent<ReproductorCombate>();
            so.FindProperty("consent").objectReferenceValue=services.GetComponent<Lab13AnalyticsConsent>();
            so.FindProperty("output").objectReferenceValue=output; so.ApplyModifiedPropertiesWithoutUndo();
            var actions=new[]{("Login","Iniciar sesión anónima","Login"),("Publish","Lab09 · Publicar defensa","PublishDefense"),("Search","Lab09 · Buscar rivales","SearchRivals"),("Pvp","Lab09 · Combatir rival","FightPvp"),("Fight","Lab10 · PelearAsync Bandidos","Fight"),("Repeat","Lab10 · Repetir combate","Repeat"),("Ranking","Lab11 · Sincronizar trofeos y ranking","Ranking"),("LiveOps","Lab12 · Estado LiveOps","LiveOps"),("Consent","Lab13 · Aceptar consentimiento Analytics","GrantConsent"),("Events","Lab13 · Emitir 9 eventos tipados","EmitSampleEvents"),("Receipt","Lab13 · Probar deduplicación recibo","ReceiptDedup"),("Revoke","Lab13 · Revocar consentimiento","RevokeConsent"),("AuditBefore","Lab16 · Protected antes de inicializar","ProtectedAuditBeforeInitialization"),("AuditAfter","Lab16 · Protected tras iniciar sesión","ProtectedAuditAfterLogin")};
            for(var start=0;start<actions.Length;start+=4){
                var row=new GameObject("Botones Labs "+(start/4+1),typeof(RectTransform),typeof(HorizontalLayoutGroup)); row.transform.SetParent(root.transform,false);
                var rowLayout=row.GetComponent<HorizontalLayoutGroup>(); rowLayout.spacing=12; rowLayout.childControlWidth=true; rowLayout.childForceExpandWidth=true; rowLayout.childControlHeight=true; rowLayout.childForceExpandHeight=false; UiFactory.SetPreferredHeight(row,52);
                for(var i=start;i<Mathf.Min(start+4,actions.Length);i++)
                {
                    var item=actions[i];
                    var button=UiFactory.CreateButton(row.transform,res,item.Item1,item.Item2,48,17);
                    // Runtime listeners are bound by Labs09To16Panel.Awake. AddListener here
                    // is transient in Edit Mode and does not serialize into scene YAML.
                    button.GetComponentInChildren<TMP_Text>(true).raycastTarget=false;
                    button.targetGraphic.raycastTarget=true;
                }
            }
            root.GetComponent<Image>().raycastTarget=false;
            foreach(var text in root.GetComponentsInChildren<TMP_Text>(true)) text.raycastTarget=false;
            foreach(var lab in new[]{"09","10","11","12","13","16"}) EditorSceneManager.SaveScene(scene,$"Assets/Scenes/Lab{lab}.unity");
            var enabled=EditorBuildSettings.scenes; var list=new System.Collections.Generic.List<EditorBuildSettingsScene>(enabled);
            foreach(var lab in new[]{"09","10","11","12","13","16"}){var path=$"Assets/Scenes/Lab{lab}.unity";if(!list.Exists(x=>x.path==path))list.Add(new EditorBuildSettingsScene(path,true));}
            EditorBuildSettings.scenes=list.ToArray(); AssetDatabase.SaveAssets(); Debug.Log("Escenas Labs 09,10,11,12,13,16 generadas.");
        }
    }
    [InitializeOnLoad] internal static class Labs0916Bootstrap { static Labs0916Bootstrap(){EditorApplication.delayCall+=()=>{if(!File.Exists("Assets/Scenes/Lab09.unity"))Labs09To16SceneBuilder.CreateScenes();};} }
}



