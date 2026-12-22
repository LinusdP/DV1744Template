using UnityEditor;
using UnityEngine;

namespace DV1744.Editor
{
    [CustomEditor(typeof(MyRobotController), true)]
    public sealed class MyRobotControllerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Provkör i Play Mode", EditorStyles.boldLabel);
            var robot = (MyRobotController)target;
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                if (GUILayout.Button("Idle")) robot.Idle();
                if (GUILayout.Button("Walk / Run")) robot.Walk();
                if (GUILayout.Button("Make Sound")) robot.MakeSound();
            }
            EditorGUILayout.HelpBox("Stäng av Is Player Controlled för att prova Idle/Walk-knapparna utan att spelarens Input Actions tar över nästa bildruta.", MessageType.Info);
            using (new EditorGUI.DisabledScope(Application.isPlaying))
                if (GUILayout.Button("Öppna robotexport"))
                {
                    GameObject asset = PrefabUtility.GetCorrespondingObjectFromSource(robot.gameObject);
                    if (asset == null && EditorUtility.IsPersistent(robot)) asset = robot.gameObject;
                    RobotExportWindow.OpenFor(asset);
                }
        }
    }
}
