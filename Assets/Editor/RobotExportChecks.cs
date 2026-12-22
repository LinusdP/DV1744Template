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
    public static class RobotExportChecks
    {
        [MenuItem("DV1744/Verktyg/Kör exportkontroller")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Kör kontrollerna i Edit Mode.");
            string id = "ExportTest_" + Guid.NewGuid().ToString("N").Substring(0, 20);
            string folder = "Assets/Robots/" + id;
            string prefabPath = folder + "/Robot.prefab";
            GameObject root = null;
            try
            {
                Directory.CreateDirectory(folder);
                AssetDatabase.Refresh();
                root = new GameObject("TestRobot");
                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "Body";
                UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.2f, 0f);
                body.transform.localScale = new Vector3(0.5f, 0.4f, 0.8f);
                GameObject modelPrefab = PrefabUtility.SaveAsPrefabAsset(root, folder + "/Model.prefab");
                Require(RobotValidator.Validate(modelPrefab, id, RobotExportStage.ModelAndMaterials).CanExport,
                    "Inlämning 2 godtar en modell utan styrskript, Animator och ljud.");
                Require(!RobotValidator.Validate(modelPrefab, id, RobotExportStage.AnimatedRobot).CanExport,
                    "Samma modell är inte en färdig inlämning 3.");
                string modelOutput = Path.Combine(Path.GetTempPath(), id + "_Assignment2.unitypackage");
                RobotPackageExporter.Export(modelPrefab, id, modelOutput, RobotExportStage.ModelAndMaterials);
                Require(File.Exists(modelOutput) && new FileInfo(modelOutput).Length > 0, "Modellpaketet skapas.");
                string modelManifest = File.ReadAllText("Assets/RobotExportReports/" + id + "/Assignment2RobotExportInfo.json");
                Require(modelManifest.Contains("\"assignment\": 2"), "Modellrapporten anger inlämning 2.");
                root.AddComponent<CharacterController>();
                var animator = root.AddComponent<Animator>();
                var controller = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Test.controller");
                controller.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
                foreach (string clipName in new[] { "Idle1", "Idle2", "Move" })
                {
                    var clip = new AnimationClip { name = clipName };
                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Body", typeof(Transform), "m_LocalPosition.y"),
                        AnimationCurve.Linear(0f, 0.2f, 1f, 0.2f));
                    var settings = AnimationUtility.GetAnimationClipSettings(clip);
                    settings.loopTime = clipName != "Idle2";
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
                var robot = root.AddComponent<MyRobotController>();
                var playerInput = root.GetComponent<PlayerInput>();
                playerInput.actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Input/RobotActions.inputactions");
                playerInput.defaultActionMap = "Player";
                robot.isPlayerControlled = false;
                var serialized = new SerializedObject(robot);
                serialized.FindProperty("favoriteFood").intValue = (int)FoodType.Banan;
                serialized.FindProperty("robotName").stringValue = "Export test";
                serialized.FindProperty("animator").objectReferenceValue = animator;
                serialized.FindProperty("audioSource").objectReferenceValue = audio;
                serialized.FindProperty("sound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + "/Test.wav");
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var effect = root.AddComponent<SoundEffect>();
                var effectSettings = new SerializedObject(effect);
                effectSettings.FindProperty("clip").objectReferenceValue = robot.Sound;
                effectSettings.FindProperty("credits").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + "/Credits.txt");
                effectSettings.ApplyModifiedPropertiesWithoutUndo();
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                AssetDatabase.SaveAssets();

                RobotExportReport valid = RobotValidator.Validate(prefab, id);
                Require(valid.CanExport, "Giltig testrobot: " + string.Join("; ", valid.issues.Where(issue => issue.error).Select(issue => issue.message)));
                Require(Mathf.Abs(valid.size.z - 0.8f) < 0.001f, "Geometrins rotlokala mått.");
                Require(valid.assetPaths.Contains(folder + "/Credits.txt"), "Studentens Credits följer med i resurslistan.");
                Require(AssetDatabase.GetDependencies(prefabPath, true).Contains(folder + "/Credits.txt"), "SoundEffect refererar till sin Credits-text.");
                Require(!valid.issues.Any(issue => issue.code == "ANIMATION_LOOP"), "Idle2 får spelas en gång.");

                CheckRejection(prefabPath, id, "NAME", test => SetProperty(test, "robotName", property => property.stringValue = " "));
                CheckAcceptance(prefabPath, id, test =>
                {
                    SetProperty(test, "sound", property => property.objectReferenceValue = null);
                    SetProperty(test, "audioSource", property => property.objectReferenceValue = null);
                    UnityEngine.Object.DestroyImmediate(test.GetComponent<SoundEffect>());
                    UnityEngine.Object.DestroyImmediate(test.GetComponent<AudioSource>());
                }, "Ljud är frivilligt i inlämning 3.");
                CheckRejection(prefabPath, id, "ANIMATION_CLIPS", test =>
                {
                    var twoClips = AnimatorController.CreateAnimatorControllerAtPath(folder + "/TwoClips.controller");
                    twoClips.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
                    twoClips.AddMotion(AssetDatabase.LoadAssetAtPath<AnimationClip>(folder + "/Idle1.anim"));
                    twoClips.AddMotion(AssetDatabase.LoadAssetAtPath<AnimationClip>(folder + "/Move.anim"));
                    test.GetComponent<Animator>().runtimeAnimatorController = twoClips;
                });
                CheckRejection(prefabPath, id, "SIZE", test => test.transform.Find("Body").localScale = new Vector3(2f, 0.4f, 0.8f));
                CheckRejection(prefabPath, id, "SCENE_COMPONENT", test => test.AddComponent<Camera>());
                CheckRejection(prefabPath, id, "ANIMATOR_PARAMETER", test => SetProperty(test, "movementParameter", property => property.stringValue = "missing"));
                CheckRejection(prefabPath, id, "CHARACTER_CONTROLLER", test => test.GetComponent<CharacterController>().enabled = false);
                CheckRejection(prefabPath, id, "RIGIDBODY", test => test.AddComponent<Rigidbody>());
                CheckRejection(prefabPath, id, "PLAYER_INPUT", test => test.GetComponent<PlayerInput>().actions = null);
                Require(!RobotValidator.Validate(prefab, "../bad").CanExport, "Ogiltigt student-ID ska stoppas.");

                string output = Path.Combine(Path.GetTempPath(), id + ".unitypackage");
                RobotExportReport exported = RobotPackageExporter.Export(prefab, id, output);
                Require(File.Exists(output) && new FileInfo(output).Length > 0, "Exportpaketet skapas.");
                Require(!exported.assetPaths.Any(path => path.Contains("/Editor/") || path.EndsWith(".unity")), "Exporten tar inte med editorverktyg eller scener.");
                Require(exported.assetPaths.Contains(folder + "/Credits.txt"), "Studentens Credits följer med i exporten.");
                Require(File.ReadAllText("Assets/RobotExportReports/" + id + "/Assignment3RobotExportInfo.json").Contains("\"assignment\": 3"), "Animationsrapporten anger inlämning 3.");
                Debug.Log("ROBOT_EXPORT_CHECKS_PASSED: båda exportlägena, frivilligt ljud, tre klipp, Credits och avvisningsfall. Paket för provimport: " + modelOutput + " och " + output);
            }
            finally
            {
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                // Endast den unika testmapp som detta anrop självt skapade tas bort.
                AssetDatabase.DeleteAsset(folder);
                AssetDatabase.DeleteAsset("Assets/RobotExportReports/" + id);
                AssetDatabase.Refresh();
            }
        }

        private static void CheckRejection(string path, string id, string code, Action<GameObject> change)
        {
            CheckChangedPrefab(path, id, change, report =>
                Require(report.issues.Any(issue => issue.error && issue.code == code), "Förväntade felet " + code + "."));
        }

        private static void CheckAcceptance(string path, string id, Action<GameObject> change, string message)
        {
            CheckChangedPrefab(path, id, change, report => Require(report.CanExport, message));
        }

        private static void CheckChangedPrefab(string path, string id, Action<GameObject> change, Action<RobotExportReport> check)
        {
            // Återställ exakt prefabbytes; assetens GUID och övriga fixtures är oförändrade.
            byte[] original = File.ReadAllBytes(path);
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                change(contents);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                var report = RobotValidator.Validate(AssetDatabase.LoadAssetAtPath<GameObject>(path), id);
                check(report);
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
            var serialized = new SerializedObject(root.GetComponent<MyRobotController>());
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
