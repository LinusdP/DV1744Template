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
    public static class CreatureValidator
    {
        public const string SharedScripts = "Assets/Scripts";
        private const float Tolerance = 0.01f;

        public static bool IsValidStudentId(string id) =>
            !string.IsNullOrEmpty(id) && Regex.IsMatch(id, @"\A[A-Za-z0-9][A-Za-z0-9_-]{1,39}\z");

        public static CreatureExportReport Validate(GameObject prefab, string studentId)
        {
            var report = new CreatureExportReport();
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

        private static void ValidateContents(GameObject root, CreatureExportReport report)
        {
            if (!root.activeSelf) report.Error("INACTIVE", "Prefabens rot måste vara aktiv.");
            if (root.transform.localPosition.sqrMagnitude > 0.0001f
                || Quaternion.Angle(root.transform.localRotation, Quaternion.identity) > 0.1f
                || (root.transform.localScale - Vector3.one).sqrMagnitude > 0.0001f)
                report.Error("ROOT_TRANSFORM", "Prefabens rot ska ha position 0,0,0, rotation 0,0,0 och skala 1,1,1. Anpassa modellen under en stabil rot.");

            CharacterController characterController = root.GetComponent<CharacterController>();
            if (characterController == null)
                report.Error("CHARACTER_CONTROLLER", "Lägg en Character Controller på prefabens rot.");
            else if (!characterController.enabled)
                report.Error("CHARACTER_CONTROLLER", "Character Controller på prefabens rot är avstängd.");
            if (root.GetComponent<Rigidbody>() != null)
                report.Error("RIGIDBODY", "Ta bort Rigidbody från prefabens rot. Kursmallen använder Character Controller.");

            PlayerInput playerInput = root.GetComponent<PlayerInput>();
            if (playerInput == null)
                report.Error("PLAYER_INPUT", "Lägg Player Input på prefabens rot.");
            else if (playerInput.actions == null)
                report.Error("PLAYER_INPUT", "Tilldela CreatureActions till Player Inputs Actions-fält.");
            else if (playerInput.actions.FindAction("Player/Move", false) == null
                     || playerInput.actions.FindAction("Player/MakeSound", false) == null)
                report.Error("PLAYER_INPUT", "Input Actions-resursen behöver Player/Move och Player/MakeSound.");

            CreatureBase[] creatures = root.GetComponentsInChildren<CreatureBase>(true);
            if (creatures.Length != 1 || creatures[0].gameObject != root)
                report.Error("CREATURE_ROOT", "Exakt en komponent som ärver CreatureBase ska finnas på prefabens rot.");
            else
            {
                CreatureBase creature = creatures[0];
                if (!creature.enabled) report.Error("DISABLED_CREATURE", "Varelsens skript är avstängt.");
                report.creatureName = creature.GetName();
                report.favoriteFood = creature.GetFavoriteFood().ToString();
                if (string.IsNullOrWhiteSpace(report.creatureName))
                    report.Error("NAME", "Ge varelsen ett namn.");
                if (!Enum.IsDefined(typeof(FoodType), creature.GetFavoriteFood()) || creature.GetFavoriteFood() == FoodType.Choose)
                    report.Error("FOOD", "Välj favoritmat; Choose är en platshållare.");
                if (creature.isPlayerControlled)
                    report.Warn("PLAYER_CONTROL", "Tangentbordsstyrning är på. Arenan behöver sätta isPlayerControlled = false när den tar över.");
                if (creature.holdPoint != null && !BelongsTo(creature.holdPoint, root))
                    report.Error("HOLD_POINT", "Hold Point måste tillhöra varelsens egen hierarki.");
                if (creature is MyCreatureController standard)
                    ValidateStandardController(root, standard, report);
                else
                    report.Warn("CUSTOM_CONTROLLER", "Egen CreatureBase-implementation: ljud och kopplingen mellan metoder och animation måste provköras manuellt.");
            }

            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0)
                    report.Error("MISSING_SCRIPT", "Missing Script på " + child.name + ".");
                foreach (Component component in child.GetComponents<Component>())
                    if (component != null) CheckReferences(component, root, report);
            }

            if (root.GetComponentInChildren<Camera>(true) != null || root.GetComponentInChildren<AudioListener>(true) != null)
                report.Error("SCENE_COMPONENT", "Kamera och Audio Listener hör till testscenen, inte varelsens prefab.");
            if (root.GetComponentInChildren<Light>(true) != null)
                report.Warn("LIGHT", "Varelsen innehåller en ljuskälla. Kontrollera kostnaden när många varelser visas samtidigt.");
            if (root.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
                report.Error("SKINNING", "Uppgiften använder separata objektdelar utan skinning.");

            ValidateGeometry(root, report);
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                foreach (Material material in renderer.sharedMaterials)
                    if (material == null || material.shader == null)
                        report.Error("MATERIAL", "Saknat material eller shader på " + renderer.name + ".");
        }

        private static void ValidateStandardController(GameObject root, MyCreatureController creature, CreatureExportReport report)
        {
            Animator animator = creature.Animator != null ? creature.Animator : root.GetComponentInChildren<Animator>(true);
            if (animator == null || animator.runtimeAnimatorController == null)
                report.Error("ANIMATOR", "Tilldela en Animator med en Animator Controller.");
            else
            {
                if (!BelongsTo(animator.transform, root)) report.Error("ANIMATOR_REFERENCE", "Animator måste tillhöra varelsen.");
                if (animator.applyRootMotion) report.Error("ROOT_MOTION", "Stäng av Apply Root Motion; spelsystemet sköter förflyttningen.");
                if (!animator.parameters.Any(parameter => parameter.name == creature.MovementParameter && parameter.type == AnimatorControllerParameterType.Bool))
                    report.Error("ANIMATOR_PARAMETER", "Animator Controller saknar bool-parametern '" + creature.MovementParameter + "'.");
                AnimationClip[] clips = animator.runtimeAnimatorController.animationClips.Where(clip => clip != null).Distinct().ToArray();
                if (clips.Length < 2) report.Error("ANIMATION_CLIPS", "Animator Controller behöver minst två tilldelade klipp: vila och rörelse.");
                foreach (AnimationClip clip in clips)
                    if (!clip.isLooping) report.Warn("ANIMATION_LOOP", "Klippet '" + clip.name + "' loopar inte. Kontrollera om det är avsiktligt.");
            }

            AudioSource audio = creature.AudioSource != null ? creature.AudioSource : root.GetComponentInChildren<AudioSource>(true);
            if (audio == null || creature.Sound == null)
                report.Error("SOUND", "Tilldela Audio Source och ett ljudklipp i varelsens Inspector.");
            else if (!BelongsTo(audio.transform, root)) report.Error("AUDIO_REFERENCE", "Audio Source måste tillhöra varelsen.");
            if (audio != null && audio.playOnAwake)
                report.Warn("AUDIO_AUTOPLAY", "Audio Source har Play On Awake. Kontrollera att lätet ska spelas vid skapandet.");
        }

        private static bool BelongsTo(Transform transform, GameObject root) =>
            transform == root.transform || transform.IsChildOf(root.transform);

        private static void CheckReferences(Component component, GameObject root, CreatureExportReport report)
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
                    report.Error("EXTERNAL_REFERENCE", component.GetType().Name + ": referensen " + iterator.propertyPath + " pekar utanför varelsen.");
            }
        }

        private static void ValidateGeometry(GameObject root, CreatureExportReport report)
        {
            bool hasBounds = false;
            Bounds bounds = new Bounds();
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                {
                    report.Error("MESH", "Saknad mesh på " + filter.name + ".");
                    continue;
                }
                if (filter.GetComponent<MeshRenderer>() == null) continue;
                Bounds meshBounds = filter.sharedMesh.bounds;
                Matrix4x4 toRoot = root.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = meshBounds.center + Vector3.Scale(meshBounds.extents,
                        new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                    point = toRoot.MultiplyPoint3x4(point);
                    if (!hasBounds) { bounds = new Bounds(point, Vector3.zero); hasBounds = true; }
                    else bounds.Encapsulate(point);
                }
            }
            if (!hasBounds) { report.Error("GEOMETRY", "Varelsen saknar synlig meshgeometri."); return; }
            report.size = bounds.size;
            if (bounds.size.x > 1f + Tolerance || bounds.size.y > 1f + Tolerance || bounds.size.z > 1f + Tolerance)
                report.Error("SIZE", "Varelsen är " + bounds.size.ToString("F3") + " enheter och överskrider 1 × 1 × 1.");
            if (bounds.min.y < -Tolerance)
                report.Error("GROUND", "Geometrin går under rotens marknivå Y = 0.");
            if (bounds.min.y > Tolerance)
                report.Warn("GROUND_GAP", "Varelsen svävar över rotens marknivå Y = 0.");
            if (Mathf.Abs(bounds.center.x) > 0.05f || Mathf.Abs(bounds.center.z) > 0.05f)
                report.Warn("CENTER", "Geometrin ligger inte centrerad kring rotens X/Z. Kontrollera placeringen på en ruta.");
            report.Warn("MANUAL_ANIMATION", "Storleken gäller grundposen. Provkör Idle, Walk och ljud; kontrollera hjulvarv och animerade utslag manuellt.");
        }

        private static void CollectAssets(string prefabPath, string studentId, CreatureExportReport report)
        {
            string[] serializedDependencies = AssetDatabase.GetDependencies(prefabPath, true);
            var assets = new HashSet<string>(serializedDependencies);
            // Kodberoendet Input System syns inte nödvändigtvis som en assetreferens.
            report.packageDependencies.Add("com.unity.inputsystem");
            report.packageDependencies.Add("com.unity.render-pipelines.universal");
            string studentFolder = "Assets/Creatures/" + studentId;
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
                    // Studentens Editor-verktyg behövs inte i den mottagna varelsen.
                    if (serializedDependencies.Contains(asset))
                        report.Error("EDITOR_DEPENDENCY", "Prefaben beror på en Editor-resurs: " + asset);
                    continue;
                }
                if (!File.Exists(asset)) { report.Error("MISSING_ASSET", "Resurs saknas: " + asset); continue; }
                if (Path.GetExtension(asset).Equals(".unity", StringComparison.OrdinalIgnoreCase))
                    report.Error("SCENE_DEPENDENCY", "Varelsen beror på en hel scen: " + asset);
                report.assetPaths.Add(asset);
            }
            if (report.packageDependencies.Count > 0)
                report.Warn("PACKAGES", "Mottagaren behöver samma Unity-paket. Paketfiler följer inte med: " + string.Join(", ", report.packageDependencies));
            if (!prefabPath.StartsWith(studentFolder + "/", StringComparison.Ordinal))
                report.Warn("STUDENT_FOLDER", "Lägg gärna din prefab i " + studentFolder + "/ för att undvika namnkonflikter mellan inlämningar.");
        }
    }
}
