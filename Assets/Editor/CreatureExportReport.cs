using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DV1744.Editor
{
    [Serializable]
    public sealed class CreatureExportIssue
    {
        public string code;
        public string message;
        public bool error;

        public CreatureExportIssue(string code, string message, bool error)
        {
            this.code = code;
            this.message = message;
            this.error = error;
        }
    }

    [Serializable]
    public sealed class CreatureExportReport
    {
        public List<CreatureExportIssue> issues = new List<CreatureExportIssue>();
        public List<string> assetPaths = new List<string>();
        public List<string> packageDependencies = new List<string>();
        public Vector3 size;
        public string creatureName;
        public string favoriteFood;

        public bool CanExport => !issues.Any(issue => issue.error);
        public int ErrorCount => issues.Count(issue => issue.error);
        public int WarningCount => issues.Count(issue => !issue.error);

        public void Error(string code, string message) => issues.Add(new CreatureExportIssue(code, message, true));
        public void Warn(string code, string message) => issues.Add(new CreatureExportIssue(code, message, false));
    }
}
