using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DV1744.Editor
{
    public sealed class RobotExportWindow : EditorWindow
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private string studentId = "";
        [SerializeField] private RobotExportStage stage = RobotExportStage.ModelAndMaterials;
        private RobotExportReport report;
        private Vector2 scroll;
        private bool showAssets;

        [MenuItem("DV1744/Robotexport")]
        public static void Open()
        {
            var window = GetWindow<RobotExportWindow>("Robotexport");
            window.minSize = new Vector2(480f, 450f);
            if (Selection.activeObject is GameObject selected && EditorUtility.IsPersistent(selected))
                window.prefab = selected;
        }

        public static void OpenFor(GameObject selectedPrefab)
        {
            Open();
            GetWindow<RobotExportWindow>().prefab = selectedPrefab;
        }

        private void OnFocus() { report = null; }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Kontrollera och exportera din robot", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Spara roboten som en egen prefab. Kontrollen avser den sparade tillgången, inte osparade ändringar på en sceninstans.", MessageType.Info);
            EditorGUI.BeginChangeCheck();
            int stageIndex = stage == RobotExportStage.AnimatedRobot ? 1 : 0;
            stageIndex = EditorGUILayout.Popup("Inlämning", stageIndex, new[] { "2 – Modell och material", "3 – Animerad robot" });
            stage = stageIndex == 0 ? RobotExportStage.ModelAndMaterials : RobotExportStage.AnimatedRobot;
            studentId = EditorGUILayout.TextField(new GUIContent("Student-ID", "Ett unikt ID för inlämningen; använd bokstäver/siffror, bindestreck eller understreck."), studentId);
            prefab = (GameObject)EditorGUILayout.ObjectField("Robotens prefab", prefab, typeof(GameObject), false);
            if (EditorGUI.EndChangeCheck()) report = null;
            EditorGUILayout.HelpBox(stage == RobotExportStage.ModelAndMaterials
                ? "Modellprefab och material. Animation, styrskript och ljud krävs inte. Maya-filer, processdokumentation och Unity-blockoutens två scener lämnas in separat."
                : "Spelbar robot med Idle1, Idle2 och Move. Ljud är frivilligt. Provkör loopar, slumpning och övergångar manuellt.", MessageType.Info);

            using (new EditorGUI.DisabledScope(!RobotValidator.IsValidStudentId(studentId)))
            {
                if (GUILayout.Button("Skapa studentmapp")) RobotStudentFolder();
                if (GUILayout.Button("Spara markerad scenfigur som prefab…")) SaveSelectedRobot();
            }

            bool busy = EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating;
            using (new EditorGUI.DisabledScope(busy))
            {
                if (GUILayout.Button("Kontrollera robot")) report = RobotValidator.Validate(prefab, studentId, stage);
                using (new EditorGUI.DisabledScope(report == null || !report.CanExport))
                    if (GUILayout.Button("Exportera .unitypackage…")) Export();
            }
            if (busy) EditorGUILayout.HelpBox("Kontroll och export görs i Edit Mode när Unity är klar med import och kompilering.", MessageType.Info);
            if (report == null) return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(report.ErrorCount + " fel · " + report.WarningCount + " varningar · " + report.assetPaths.Count + " resurser");
            EditorGUILayout.LabelField("Storlek i grundposen", report.size.ToString("F3"));
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (RobotExportIssue issue in report.issues)
                EditorGUILayout.HelpBox(issue.message, issue.error ? MessageType.Error : MessageType.Warning);
            showAssets = EditorGUILayout.Foldout(showAssets, "Resurser som följer med", true);
            if (showAssets)
                foreach (string path in report.assetPaths) EditorGUILayout.LabelField(path, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndScrollView();
        }

        private void RobotStudentFolder()
        {
            string path = "Assets/Robots/" + studentId;
            foreach (string subfolder in new[] { "Models", "Materials", "Textures", "Animations", "Audio", "Prefabs", "Scripts" })
                Directory.CreateDirectory(path + "/" + subfolder);
            AssetDatabase.Refresh();
            Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(path);
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        private void SaveSelectedRobot()
        {
            GameObject selected = Selection.activeGameObject;
            RobotBase robot = selected != null ? selected.GetComponentInParent<RobotBase>() : null;
            GameObject source = robot != null ? robot.gameObject : selected;
            if (source == null || EditorUtility.IsPersistent(source)
                || (stage == RobotExportStage.AnimatedRobot && robot == null))
            {
                EditorUtility.DisplayDialog("Markera din robot", "Markera modellens rot i Hierarchy. Inlämning 3 behöver dessutom en RobotBase-komponent på roten.", "OK");
                return;
            }
            RobotStudentFolder();
            string path = EditorUtility.SaveFilePanelInProject("Spara robotprefab", "Robot_" + studentId, "prefab",
                "Spara din robot under studentmappen.", "Assets/Robots/" + studentId + "/Prefabs");
            if (string.IsNullOrEmpty(path)) return;
            GameObject copy = Instantiate(source);
            try
            {
                copy.name = "Robot_" + studentId;
                copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                prefab = PrefabUtility.SaveAsPrefabAsset(copy, path);
                report = RobotValidator.Validate(prefab, studentId, stage);
            }
            finally { DestroyImmediate(copy); }
        }

        private void Export()
        {
            // Prefaben kan ha ändrats sedan senaste kontrollen: kontrollera igen.
            report = RobotValidator.Validate(prefab, studentId, stage);
            if (!report.CanExport) return;
            string path = EditorUtility.SaveFilePanel("Exportera robot", Path.GetDirectoryName(Application.dataPath),
                studentId + "_Assignment" + (int)stage + "_Robot", "unitypackage");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                report = RobotPackageExporter.Export(prefab, studentId, path, stage);
                EditorUtility.DisplayDialog("Export klar", "Paketet och kontrollrapporten är sparade. Provimportera paketet i en ren kopia av samma startprojekt före inlämning.", "OK");
                EditorUtility.RevealInFinder(path);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Exporten avbröts", exception.Message, "OK");
            }
        }
    }
}
