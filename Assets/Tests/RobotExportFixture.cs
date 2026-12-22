#if UNITY_EDITOR
using UnityEngine;

namespace DV1744.Tests
{
    // Testar prefabstruktur och paketering i Edit Mode.
    [AddComponentMenu("")]
    public sealed class RobotExportFixture : RobotBase
    {
        public override void Idle() { }
        public override void Run() { }
        public override void MakeSound() { }
    }
}
#endif
