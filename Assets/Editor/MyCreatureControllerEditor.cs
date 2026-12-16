using UnityEditor;
using UnityEngine;

namespace DV1744.Editor
{
    [CustomEditor(typeof(MyCreatureController), true)]
    public sealed class MyCreatureControllerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Provkör i Play Mode", EditorStyles.boldLabel);
            var creature = (MyCreatureController)target;
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                if (GUILayout.Button("Idle")) creature.Idle();
                if (GUILayout.Button("Walk / Run")) creature.Walk();
                if (GUILayout.Button("Make Sound")) creature.MakeSound();
            }
            EditorGUILayout.HelpBox("Stäng av Is Player Controlled för att prova Idle/Walk-knapparna utan att spelarens Input Actions tar över nästa bildruta.", MessageType.Info);
            using (new EditorGUI.DisabledScope(Application.isPlaying))
                if (GUILayout.Button("Öppna varelseexport"))
                {
                    GameObject asset = PrefabUtility.GetCorrespondingObjectFromSource(creature.gameObject);
                    if (asset == null && EditorUtility.IsPersistent(creature)) asset = creature.gameObject;
                    CreatureExportWindow.OpenFor(asset);
                }
        }
    }
}
