using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace DV1744.Editor
{
    public static class CreaturePackageExporter
    {
        [Serializable]
        private sealed class PackageRequirement
        {
            public string name;
            public string version;
        }

        [Serializable]
        private sealed class ExportManifest
        {
            public int formatVersion = 1;
            public string studentId;
            public string unityVersion;
            public string exportedUtc;
            public string prefabPath;
            public string prefabGuid;
            public string creatureName;
            public string favoriteFood;
            public Vector3 restPoseSize;
            public List<string> assetPaths;
            public List<PackageRequirement> packages;
            public List<CreatureExportIssue> checks;
            public string manualCheck = "Provkör ljud, Idle och Walk och kontrollera hjulvarv och animerade utslag.";
        }

        // Ingen IncludeDependencies-flagga: exportera den granskade listan exakt.
        // Runtime-kodens icke-serialiserade beroenden tas med av CreatureValidator.
        public static CreatureExportReport Export(GameObject prefab, string studentId, string outputPath)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("Exportera i Edit Mode när Unity är klar med import och kompilering.");
            string fullOutput = Path.GetFullPath(outputPath);
            string assetsRoot = Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar;
            if (!fullOutput.EndsWith(".unitypackage", StringComparison.OrdinalIgnoreCase)
                || fullOutput.StartsWith(assetsRoot, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Spara en .unitypackage utanför projektets Assets-mapp.");

            AssetDatabase.SaveAssets();
            CreatureExportReport report = CreatureValidator.Validate(prefab, studentId);
            if (!report.CanExport) throw new InvalidOperationException("Rätta kontrollrapportens fel före export.");

            string manifestFolder = "Assets/CreatureExportReports/" + studentId;
            Directory.CreateDirectory(manifestFolder);
            string manifestPath = manifestFolder + "/CreatureExportInfo.json";
            PackageInfo[] registeredPackages = PackageInfo.GetAllRegisteredPackages();
            var manifest = new ExportManifest
            {
                studentId = studentId,
                unityVersion = Application.unityVersion,
                exportedUtc = DateTime.UtcNow.ToString("O"),
                prefabPath = AssetDatabase.GetAssetPath(prefab),
                prefabGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(prefab)),
                creatureName = report.creatureName,
                favoriteFood = report.favoriteFood,
                restPoseSize = report.size,
                assetPaths = report.assetPaths.Concat(new[] { manifestPath }).OrderBy(path => path, StringComparer.Ordinal).ToList(),
                packages = report.packageDependencies.Select(name => new PackageRequirement
                {
                    name = name,
                    version = registeredPackages.FirstOrDefault(package => package.name == name)?.version ?? "unknown"
                }).ToList(),
                checks = report.issues
            };
            File.WriteAllText(manifestPath, JsonUtility.ToJson(manifest, true));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            // Behåll det enkla lokala unitypackage-flödet utan organisationsmetadata.
#pragma warning disable CS0618
            AssetDatabase.ExportPackage(manifest.assetPaths.ToArray(), fullOutput, ExportPackageOptions.Default);
#pragma warning restore CS0618
            if (!File.Exists(fullOutput) || new FileInfo(fullOutput).Length == 0)
                throw new IOException("Unity skapade inget läsbart paket.");
            return report;
        }
    }
}
