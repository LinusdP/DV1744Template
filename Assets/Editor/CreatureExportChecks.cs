using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DV1744.Editor
{
    /// <summary>Kör i Unity. Skapar och tar bort en egen isolerad testmapp.</summary>
    public static class CreatureExportChecks
    {
        [MenuItem("Speldesign/Verktyg/Kör exportkontroller")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Kör kontrollerna i Edit Mode.");
            string id = "ExportTest_" + Guid.NewGuid().ToString("N").Substring(0, 20);
            string folder = "Assets/Creatures/" + id;
            string prefabPath = folder + "/Creature.prefab";
            GameObject root = null;
            try
            {
                Directory.CreateDirectory(folder);
                AssetDatabase.Refresh();
                root = new GameObject("TestCreature");
                root.AddComponent<CharacterController>();
                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "Body";
                UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.2f, 0f);
                body.transform.localScale = new Vector3(0.5f, 0.4f, 0.8f);
                var animator = root.AddComponent<Animator>();
                var controller = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Test.controller");
                controller.AddParameter("isDriving", AnimatorControllerParameterType.Bool);
                foreach (string clipName in new[] { "Idle", "Drive" })
                {
                    var clip = new AnimationClip { name = clipName };
                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Body", typeof(Transform), "m_LocalPosition.y"),
                        AnimationCurve.Linear(0f, 0.2f, 1f, 0.2f));
                    var settings = AnimationUtility.GetAnimationClipSettings(clip);
                    settings.loopTime = true;
                    AnimationUtility.SetAnimationClipSettings(clip, settings);
                    AssetDatabase.CreateAsset(clip, folder + "/" + clipName + ".anim");
                    controller.AddMotion(clip);
                }
                animator.runtimeAnimatorController = controller;
                var audio = root.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                WriteSilentWav(folder + "/Test.wav");
                AssetDatabase.ImportAsset(folder + "/Test.wav", ImportAssetOptions.ForceSynchronousImport);
                File.WriteAllText(folder + "/Credits.txt", "Exporttestets eget syntetiska testljud. Ingen extern ljudkälla.");
                AssetDatabase.ImportAsset(folder + "/Credits.txt", ImportAssetOptions.ForceSynchronousImport);
                var creature = root.AddComponent<MyCreatureController>();
                var playerInput = root.GetComponent<PlayerInput>();
                playerInput.actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Input/CreatureActions.inputactions");
                playerInput.defaultActionMap = "Player";
                creature.isPlayerControlled = false;
                var serialized = new SerializedObject(creature);
                serialized.FindProperty("favoriteFood").intValue = (int)FoodType.Banan;
                serialized.FindProperty("creatureName").stringValue = "Export test";
                serialized.FindProperty("animator").objectReferenceValue = animator;
                serialized.FindProperty("audioSource").objectReferenceValue = audio;
                serialized.FindProperty("sound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + "/Test.wav");
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var effect = root.AddComponent<SoundEffect>();
                var effectSettings = new SerializedObject(effect);
                effectSettings.FindProperty("clip").objectReferenceValue = creature.Sound;
                effectSettings.FindProperty("credits").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + "/Credits.txt");
                effectSettings.ApplyModifiedPropertiesWithoutUndo();
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                AssetDatabase.SaveAssets();

                CreatureExportReport valid = CreatureValidator.Validate(prefab, id);
                Require(valid.CanExport, "Giltig testvarelse: " + string.Join("; ", valid.issues.Where(issue => issue.error).Select(issue => issue.message)));
                Require(Mathf.Abs(valid.size.z - 0.8f) < 0.001f, "Geometrins rotlokala mått.");
                Require(valid.assetPaths.Contains(folder + "/Credits.txt"), "Studentens Credits följer med i resurslistan.");
                Require(AssetDatabase.GetDependencies(prefabPath, true).Contains(folder + "/Credits.txt"), "SoundEffect refererar till sin Credits-text.");

                CheckRejection(prefabPath, id, "FOOD", test => SetProperty(test, "favoriteFood", property => property.intValue = 0));
                CheckRejection(prefabPath, id, "NAME", test => SetProperty(test, "creatureName", property => property.stringValue = " "));
                CheckRejection(prefabPath, id, "SOUND", test => SetProperty(test, "sound", property => property.objectReferenceValue = null));
                CheckRejection(prefabPath, id, "SIZE", test => test.transform.Find("Body").localScale = new Vector3(2f, 0.4f, 0.8f));
                CheckRejection(prefabPath, id, "SCENE_COMPONENT", test => test.AddComponent<Camera>());
                CheckRejection(prefabPath, id, "ANIMATOR_PARAMETER", test => SetProperty(test, "movementParameter", property => property.stringValue = "missing"));
                CheckRejection(prefabPath, id, "CHARACTER_CONTROLLER", test => test.GetComponent<CharacterController>().enabled = false);
                CheckRejection(prefabPath, id, "RIGIDBODY", test => test.AddComponent<Rigidbody>());
                Require(!CreatureValidator.Validate(prefab, "../bad").CanExport, "Ogiltigt student-ID ska stoppas.");

                string output = Path.Combine(Path.GetTempPath(), id + ".unitypackage");
                CreatureExportReport exported = CreaturePackageExporter.Export(prefab, id, output);
                Require(File.Exists(output) && new FileInfo(output).Length > 0, "Exportpaketet skapas.");
                Require(!exported.assetPaths.Any(path => path.Contains("/Editor/") || path.EndsWith(".unity")), "Exporten tar inte med editorverktyg eller scener.");
                Require(exported.assetPaths.Contains(folder + "/Credits.txt"), "Studentens Credits följer med i exporten.");
                Debug.Log("CREATURE_EXPORT_CHECKS_PASSED: giltig export och 9 avvisningsfall. Paket för provimport: " + output);
            }
            finally
            {
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                // Endast den unika testmapp som detta anrop självt skapade tas bort.
                AssetDatabase.DeleteAsset(folder);
                AssetDatabase.DeleteAsset("Assets/CreatureExportReports/" + id);
                AssetDatabase.Refresh();
            }
        }

        private static void CheckRejection(string path, string id, string code, Action<GameObject> change)
        {
            // Återställ exakt prefabbytes; assetens GUID och övriga fixtures är oförändrade.
            byte[] original = File.ReadAllBytes(path);
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                change(contents);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                var report = CreatureValidator.Validate(AssetDatabase.LoadAssetAtPath<GameObject>(path), id);
                Require(report.issues.Any(issue => issue.error && issue.code == code), "Förväntade felet " + code + ".");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
                File.WriteAllBytes(path, original);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
        }

        private static void SetProperty(GameObject root, string name, Action<SerializedProperty> set)
        {
            var serialized = new SerializedObject(root.GetComponent<MyCreatureController>());
            set(serialized.FindProperty(name));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Exportkontroll misslyckades: " + message);
        }

        private static void WriteSilentWav(string path)
        {
            using (var stream = new BinaryWriter(File.Create(path)))
            {
                const int samples = 2205;
                stream.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); stream.Write(36 + samples * 2);
                stream.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); stream.Write(16);
                stream.Write((short)1); stream.Write((short)1); stream.Write(22050); stream.Write(44100);
                stream.Write((short)2); stream.Write((short)16);
                stream.Write(System.Text.Encoding.ASCII.GetBytes("data")); stream.Write(samples * 2);
                for (int i = 0; i < samples; i++) stream.Write((short)0);
            }
        }
    }
}
