using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DV1744.Editor
{
    public static class RobotValidator
    {
        public const string SharedScripts = "Assets/Scripts";
        private const float Tolerance = 0.01f;

        public static bool IsValidStudentId(string id) =>
            !string.IsNullOrEmpty(id) && Regex.IsMatch(id, @"\A[A-Za-z0-9][A-Za-z0-9_-]{1,39}\z");

        public static RobotExportReport Validate(GameObject prefab, string studentId, RobotExportStage stage = RobotExportStage.AnimatedRobot)
        {
            var report = new RobotExportReport { stage = stage };
            if (!Enum.IsDefined(typeof(RobotExportStage), stage))
                report.Error("STAGE", "Välj inlämning 2 eller 3.");
            if (!IsValidStudentId(studentId))
                report.Error("STUDENT_ID", "Ange ett unikt student-ID: 2–40 bokstäver/siffror, bindestreck eller understreck.");

            string path = AssetDatabase.GetAssetPath(prefab);
            if (prefab == null || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)
                || !path.StartsWith("Assets/", StringComparison.Ordinal))
            {
                report.Error("PREFAB", "Välj en sparad .prefab i Assets. En sceninstans eller FBX räcker inte.");
                return report;
            }

            GameObject root = null;
            try
            {
                root = PrefabUtility.LoadPrefabContents(path);
                ValidateContents(root, report);
                CollectAssets(path, studentId, report);
            }
            catch (Exception exception)
            {
                report.Error("VALIDATION_EXCEPTION", "Kontrollen avbröts: " + exception.Message);
            }
            finally
            {
                if (root != null) PrefabUtility.UnloadPrefabContents(root);
            }
            return report;
        }

        private static void ValidateContents(GameObject root, RobotExportReport report)
        {
            if (!root.activeSelf) report.Error("INACTIVE", "Prefabens rot måste vara aktiv.");
            if (root.transform.localPosition.sqrMagnitude > 0.0001f
                || Quaternion.Angle(root.transform.localRotation, Quaternion.identity) > 0.1f
                || (root.transform.localScale - Vector3.one).sqrMagnitude > 0.0001f)
                report.Error("ROOT_TRANSFORM", "Prefabens rot ska ha position 0,0,0, rotation 0,0,0 och skala 1,1,1. Anpassa modellen under en stabil rot.");

            bool animated = report.stage == RobotExportStage.AnimatedRobot;
            if (animated) ValidateMovement(root, report);

            RobotBase[] robots = root.GetComponentsInChildren<RobotBase>(true);
            if (robots.Length > 1 || (robots.Length == 1 && robots[0].gameObject != root))
                report.Error("ROBOT_ROOT", "Om RobotBase används ska exakt en sådan komponent finnas på prefabens rot.");
            else if (robots.Length == 0)
            {
                report.robotName = root.name;
                if (animated) report.Error("ROBOT_ROOT", "Inlämning 3 behöver en komponent som ärver RobotBase på prefabens rot.");
            }
            else
            {
                RobotBase robot = robots[0];
                if (animated && !robot.enabled) report.Error("DISABLED_ROBOT", "Robotens skript är avstängt.");
                report.robotName = robot.GetName();
                report.favoriteFood = robot.GetFavoriteFood().ToString();
                if (animated && string.IsNullOrWhiteSpace(report.robotName))
                    report.Error("NAME", "Ge roboten ett namn.");
                if (robot.holdPoint != null && !BelongsTo(robot.holdPoint, root))
                    report.Error("HOLD_POINT", "Hold Point måste tillhöra robotens egen hierarki.");
                if (robot is MyRobotController standard)
                    ValidateStandardController(root, standard, report);
                else if (animated)
                    report.Warn("CUSTOM_CONTROLLER", "Egen RobotBase-implementation: kopplingen mellan metoder och animation måste provköras manuellt.");
            }

            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0)
                    report.Error("MISSING_SCRIPT", "Missing Script på " + child.name + ".");
                foreach (Component component in child.GetComponents<Component>())
                    if (component != null) CheckReferences(component, root, report);
            }

            if (root.GetComponentInChildren<Camera>(true) != null || root.GetComponentInChildren<AudioListener>(true) != null)
                report.Error("SCENE_COMPONENT", "Kamera och Audio Listener hör till testscenen, inte robotens prefab.");
            if (root.GetComponentInChildren<Light>(true) != null)
                report.Warn("LIGHT", "Roboten innehåller en ljuskälla. Kontrollera kostnaden när många robotar visas samtidigt.");

            if (animated) ValidateAnimations(root, robots.FirstOrDefault() as MyRobotController, report);
            ValidateGeometry(root, report);
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                foreach (Material material in renderer.sharedMaterials)
                    if (material == null || material.shader == null)
                        report.Error("MATERIAL", "Saknat material eller shader på " + renderer.name + ".");
        }

        private static void ValidateMovement(GameObject root, RobotExportReport report)
        {
            CharacterController controller = root.GetComponent<CharacterController>();
            if (controller == null || !controller.enabled)
                report.Error("CHARACTER_CONTROLLER", "Lägg en aktiv Character Controller på prefabens rot.");
            if (root.GetComponent<Rigidbody>() != null)
                report.Error("RIGIDBODY", "Ta bort Rigidbody från prefabens rot. Kursmallen använder Character Controller.");
            PlayerInput input = root.GetComponent<PlayerInput>();
            if (input == null || !input.enabled || input.actions == null || input.actions.FindAction("Player/Move", false) == null)
                report.Error("PLAYER_INPUT", "Tilldela RobotActions med Player/Move till en aktiv Player Input på prefabens rot.");
        }

        private static void ValidateAnimations(GameObject root, MyRobotController robot, RobotExportReport report)
        {
            Animator animator = robot != null && robot.Animator != null ? robot.Animator : root.GetComponentInChildren<Animator>(true);
            if (animator == null || animator.runtimeAnimatorController == null)
                report.Error("ANIMATOR", "Tilldela en Animator med en Animator Controller.");
            else
            {
                if (!BelongsTo(animator.transform, root)) report.Error("ANIMATOR_REFERENCE", "Animator måste tillhöra roboten.");
                if (animator.applyRootMotion) report.Error("ROOT_MOTION", "Stäng av Apply Root Motion; spelsystemet sköter förflyttningen.");
                if (robot != null && !animator.parameters.Any(parameter => parameter.name == robot.MovementParameter && parameter.type == AnimatorControllerParameterType.Bool))
                    report.Error("ANIMATOR_PARAMETER", "Animator Controller saknar bool-parametern '" + robot.MovementParameter + "'.");
                AnimationClip[] clips = animator.runtimeAnimatorController.animationClips.Where(clip => clip != null).Distinct().ToArray();
                if (clips.Length < 3) report.Error("ANIMATION_CLIPS", "Inlämning 3 behöver minst tre olika tilldelade klipp: Idle1, Idle2 och Move.");
            }
            report.Warn("MANUAL_ANIMATION", "Provkör Idle1 och Move som loopar samt slumpad Idle2 som spelas en gång och återgår till Idle1. Rörelse ska avbryta båda vilolägena. Klippens roller, övergångar och slumpningen kontrolleras manuellt.");
        }

        private static void ValidateStandardController(GameObject root, MyRobotController robot, RobotExportReport report)
        {
            AudioSource audio = robot.AudioSource != null ? robot.AudioSource : root.GetComponentInChildren<AudioSource>(true);
            if (audio != null && !BelongsTo(audio.transform, root)) report.Error("AUDIO_REFERENCE", "Audio Source måste tillhöra roboten.");
            if (robot.Sound != null && audio == null)
                report.Warn("SOUND", "Ett frivilligt ljudklipp är valt men saknar Audio Source.");
            if (audio != null && audio.playOnAwake)
                report.Warn("AUDIO_AUTOPLAY", "Audio Source har Play On Awake. Kontrollera att lätet ska spelas vid skapandet.");
        }

        private static bool BelongsTo(Transform transform, GameObject root) =>
            transform == root.transform || transform.IsChildOf(root.transform);

        private static void CheckReferences(Component component, GameObject root, RobotExportReport report)
        {
            var serialized = new SerializedObject(component);
            SerializedProperty iterator = serialized.GetIterator();
            while (iterator.Next(true))
            {
                if (iterator.propertyType != SerializedPropertyType.ObjectReference) continue;
                UnityEngine.Object value = iterator.objectReferenceValue;
                if (value == null && iterator.objectReferenceEntityIdValue != EntityId.None)
                    report.Error("MISSING_REFERENCE", component.GetType().Name + ": trasig referens i " + iterator.propertyPath + ".");
                Transform referencedTransform = value is Component c ? c.transform : (value as GameObject)?.transform;
                if (referencedTransform != null && !EditorUtility.IsPersistent(value) && !BelongsTo(referencedTransform, root))
                    report.Error("EXTERNAL_REFERENCE", component.GetType().Name + ": referensen " + iterator.propertyPath + " pekar utanför roboten.");
            }
        }

        private static void ValidateGeometry(GameObject root, RobotExportReport report)
        {
            bool hasBounds = false;
            Bounds bounds = new Bounds();
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                Mesh mesh = renderer is SkinnedMeshRenderer skinned ? skinned.sharedMesh : filter != null ? filter.sharedMesh : null;
                if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) continue;
                if (mesh == null)
                {
                    report.Error("MESH", "Saknad mesh på " + renderer.name + ".");
                    continue;
                }
                Bounds meshBounds = renderer is SkinnedMeshRenderer skin ? skin.localBounds : mesh.bounds;
                Matrix4x4 toRoot = root.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = meshBounds.center + Vector3.Scale(meshBounds.extents,
                        new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                    point = toRoot.MultiplyPoint3x4(point);
                    if (!hasBounds) { bounds = new Bounds(point, Vector3.zero); hasBounds = true; }
                    else bounds.Encapsulate(point);
                }
            }
            if (!hasBounds) { report.Error("GEOMETRY", "Roboten saknar synlig meshgeometri."); return; }
            report.size = bounds.size;
            if (bounds.size.x > 1f + Tolerance || bounds.size.y > 1f + Tolerance || bounds.size.z > 1f + Tolerance)
                report.Error("SIZE", "Roboten är " + bounds.size.ToString("F3") + " enheter och överskrider 1 × 1 × 1.");
            if (bounds.min.y < -Tolerance)
                report.Error("GROUND", "Geometrin går under rotens marknivå Y = 0.");
            if (bounds.min.y > Tolerance)
                report.Warn("GROUND_GAP", "Roboten svävar över rotens marknivå Y = 0.");
            if (Mathf.Abs(bounds.center.x) > 0.05f || Mathf.Abs(bounds.center.z) > 0.05f)
                report.Warn("CENTER", "Geometrin ligger inte centrerad kring rotens X/Z. Kontrollera placeringen på en ruta.");
            report.Warn("MANUAL_GEOMETRY", "Måtten gäller grundposen och rendererns bounds. Kontrollera modell, UV, texturering, skala och eventuella animerade utslag visuellt.");
        }

        private static void CollectAssets(string prefabPath, string studentId, RobotExportReport report)
        {
            string[] serializedDependencies = AssetDatabase.GetDependencies(prefabPath, true);
            var assets = new HashSet<string>(serializedDependencies);
            // Kodberoendet Input System syns inte nödvändigtvis som en assetreferens.
            report.packageDependencies.Add("com.unity.inputsystem");
            report.packageDependencies.Add("com.unity.render-pipelines.universal");
            string studentFolder = "Assets/Robots/" + studentId;
            // Credits är dokumentation och hittas inte via kodens typberoenden.
            string creditsPath = studentFolder + "/Credits.txt";
            if (File.Exists(creditsPath)) assets.Add(creditsPath);
            // C#-typberoenden är inte alltid serialiserade assetreferenser. Ta därför
            // med de gemensamma runtime-skripten och studentmappens egna runtime-skript.
            foreach (string folder in new[] { SharedScripts, studentFolder })
                if (AssetDatabase.IsValidFolder(folder))
                    foreach (string guid in AssetDatabase.FindAssets("t:MonoScript", new[] { folder }))
                        assets.Add(AssetDatabase.GUIDToAssetPath(guid));

            foreach (string asset in assets.OrderBy(value => value, StringComparer.Ordinal))
            {
                if (asset.StartsWith("Packages/", StringComparison.Ordinal))
                {
                    string packageName = asset.Split('/')[1];
                    if (!report.packageDependencies.Contains(packageName)) report.packageDependencies.Add(packageName);
                    continue;
                }
                if (!asset.StartsWith("Assets/", StringComparison.Ordinal) || AssetDatabase.IsValidFolder(asset)) continue;
                if (asset.Split('/').Any(part => part.Equals("Editor", StringComparison.OrdinalIgnoreCase)))
                {
                    // Studentens Editor-verktyg behövs inte i den mottagna roboten.
                    if (serializedDependencies.Contains(asset))
                        report.Error("EDITOR_DEPENDENCY", "Prefaben beror på en Editor-resurs: " + asset);
                    continue;
                }
                if (!File.Exists(asset)) { report.Error("MISSING_ASSET", "Resurs saknas: " + asset); continue; }
                if (Path.GetExtension(asset).Equals(".unity", StringComparison.OrdinalIgnoreCase))
                    report.Error("SCENE_DEPENDENCY", "Roboten beror på en hel scen: " + asset);
                report.assetPaths.Add(asset);
            }
            if (report.packageDependencies.Count > 0)
                report.Warn("PACKAGES", "Mottagaren behöver samma Unity-paket. Paketfiler följer inte med: " + string.Join(", ", report.packageDependencies));
            if (!prefabPath.StartsWith(studentFolder + "/", StringComparison.Ordinal))
                report.Warn("STUDENT_FOLDER", "Lägg gärna din prefab i " + studentFolder + "/ för att undvika namnkonflikter mellan inlämningar.");
        }
    }
}
