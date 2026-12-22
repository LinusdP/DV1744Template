using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DV1744.Editor
{
    public enum RobotExportStage
    {
        ModelAndMaterials = 2,
        AnimatedRobot = 3
    }

    [Serializable]
    public sealed class RobotExportIssue
    {
        public string code;
        public string message;
        public bool error;

        public RobotExportIssue(string code, string message, bool error)
        {
            this.code = code;
            this.message = message;
            this.error = error;
        }
    }

    [Serializable]
    public sealed class RobotExportReport
    {
        public RobotExportStage stage;
        public List<RobotExportIssue> issues = new List<RobotExportIssue>();
        public List<string> assetPaths = new List<string>();
        public List<string> packageDependencies = new List<string>();
        public Vector3 size;
        public string robotName;
        public string favoriteFood;

        public bool CanExport => !issues.Any(issue => issue.error);
        public int ErrorCount => issues.Count(issue => issue.error);
        public int WarningCount => issues.Count(issue => !issue.error);

        public void Error(string code, string message) => issues.Add(new RobotExportIssue(code, message, true));
        public void Warn(string code, string message) => issues.Add(new RobotExportIssue(code, message, false));
    }
}
