using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DV1744.Editor
{
    public sealed class CreatureExportWindow : EditorWindow
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private string studentId = "";
        private CreatureExportReport report;
        private Vector2 scroll;
        private bool showAssets;

        [MenuItem("Speldesign/Varelseexport")]
        public static void Open()
        {
            var window = GetWindow<CreatureExportWindow>("Varelseexport");
            window.minSize = new Vector2(480f, 450f);
            if (Selection.activeObject is GameObject selected && EditorUtility.IsPersistent(selected))
                window.prefab = selected;
        }

        public static void OpenFor(GameObject selectedPrefab)
        {
            Open();
            GetWindow<CreatureExportWindow>().prefab = selectedPrefab;
        }

        private void OnFocus() { report = null; }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Kontrollera och exportera din varelse", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Spara varelsen som en egen prefab. Kontrollen avser den sparade tillgången, inte osparade ändringar på en sceninstans.", MessageType.Info);
            EditorGUI.BeginChangeCheck();
            studentId = EditorGUILayout.TextField(new GUIContent("Student-ID", "Ett unikt ID för inlämningen; använd bokstäver/siffror, bindestreck eller understreck."), studentId);
            prefab = (GameObject)EditorGUILayout.ObjectField("Varelsens prefab", prefab, typeof(GameObject), false);
            if (EditorGUI.EndChangeCheck()) report = null;

            using (new EditorGUI.DisabledScope(!CreatureValidator.IsValidStudentId(studentId)))
            {
                if (GUILayout.Button("Skapa studentmapp")) CreateStudentFolder();
                if (GUILayout.Button("Spara markerad scenfigur som prefab…")) SaveSelectedCreature();
            }

            bool busy = EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating;
            using (new EditorGUI.DisabledScope(busy))
            {
                if (GUILayout.Button("Kontrollera varelse")) report = CreatureValidator.Validate(prefab, studentId);
                using (new EditorGUI.DisabledScope(report == null || !report.CanExport))
                    if (GUILayout.Button("Exportera .unitypackage…")) Export();
            }
            if (busy) EditorGUILayout.HelpBox("Kontroll och export görs i Edit Mode när Unity är klar med import och kompilering.", MessageType.Info);
            if (report == null) return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(report.ErrorCount + " fel · " + report.WarningCount + " varningar · " + report.assetPaths.Count + " resurser");
            EditorGUILayout.LabelField("Storlek i grundposen", report.size.ToString("F3"));
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (CreatureExportIssue issue in report.issues)
                EditorGUILayout.HelpBox(issue.message, issue.error ? MessageType.Error : MessageType.Warning);
            showAssets = EditorGUILayout.Foldout(showAssets, "Resurser som följer med", true);
            if (showAssets)
                foreach (string path in report.assetPaths) EditorGUILayout.LabelField(path, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndScrollView();
        }

        private void CreateStudentFolder()
        {
            string path = "Assets/Creatures/" + studentId;
            foreach (string subfolder in new[] { "Models", "Materials", "Textures", "Animations", "Audio", "Prefabs", "Scripts" })
                Directory.CreateDirectory(path + "/" + subfolder);
            AssetDatabase.Refresh();
            Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(path);
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        private void SaveSelectedCreature()
        {
            GameObject selected = Selection.activeGameObject;
            CreatureBase creature = selected != null ? selected.GetComponentInParent<CreatureBase>() : null;
            if (creature == null || EditorUtility.IsPersistent(creature))
            {
                EditorUtility.DisplayDialog("Markera din varelse", "Markera en varelse i Hierarchy. Den behöver en CreatureBase-komponent på sin rot.", "OK");
                return;
            }
            CreateStudentFolder();
            string path = EditorUtility.SaveFilePanelInProject("Spara varelseprefab", "Creature_" + studentId, "prefab",
                "Spara din varelse under studentmappen.", "Assets/Creatures/" + studentId + "/Prefabs");
            if (string.IsNullOrEmpty(path)) return;
            GameObject copy = Instantiate(creature.gameObject);
            try
            {
                copy.name = "Creature_" + studentId;
                copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                prefab = PrefabUtility.SaveAsPrefabAsset(copy, path);
                report = CreatureValidator.Validate(prefab, studentId);
            }
            finally { DestroyImmediate(copy); }
        }

        private void Export()
        {
            // Prefaben kan ha ändrats sedan senaste kontrollen: kontrollera igen.
            report = CreatureValidator.Validate(prefab, studentId);
            if (!report.CanExport) return;
            string path = EditorUtility.SaveFilePanel("Exportera varelse", Path.GetDirectoryName(Application.dataPath),
                studentId + "_Creature", "unitypackage");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                report = CreaturePackageExporter.Export(prefab, studentId, path);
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
