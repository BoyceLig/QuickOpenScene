#if UNITY_EDITOR
using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace QuickOpenSceneBuild
{
    public static class PackageExporter
    {
        private const string DefaultPackageDir = "Assets/QuickOpenScene";
        private const string DefaultOutputDir = "Build";

        public static void Export()
        {
            string version = Environment.GetEnvironmentVariable("QOS_VERSION");
            if (string.IsNullOrWhiteSpace(version))
            {
                Fail("未设置 QOS_VERSION，无法导出 unitypackage。");
                return;
            }

            string packageDir = Environment.GetEnvironmentVariable("QOS_PACKAGE_DIR");
            if (string.IsNullOrWhiteSpace(packageDir))
            {
                packageDir = DefaultPackageDir;
            }

            string outputDir = Environment.GetEnvironmentVariable("QOS_OUTPUT_DIR");
            if (string.IsNullOrWhiteSpace(outputDir))
            {
                outputDir = DefaultOutputDir;
            }

            if (!AssetDatabase.IsValidFolder(packageDir))
            {
                Fail($"插件目录不存在：{packageDir}");
                return;
            }

            string packageJsonPath = Path.Combine(packageDir, "package.json");
            string packageJson = File.ReadAllText(packageJsonPath);
            Match versionMatch = Regex.Match(packageJson, "\"version\"\\s*:\\s*\"([^\"]+)\"");
            if (!versionMatch.Success)
            {
                Fail($"无法从 {packageJsonPath} 读取版本号。");
                return;
            }

            string packageVersion = versionMatch.Groups[1].Value;
            if (!string.Equals(packageVersion, version, StringComparison.Ordinal))
            {
                Fail($"版本号不一致：tag={version}，package.json={packageVersion}");
                return;
            }

            AssetDatabase.Refresh();

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string fullOutputDir = Path.Combine(projectRoot, outputDir);
            Directory.CreateDirectory(fullOutputDir);

            string outputPath = Path.Combine(fullOutputDir, $"QuickOpenScene-{version}.unitypackage");

            AssetDatabase.ExportPackage(
                new[] { packageDir },
                outputPath,
                ExportPackageOptions.Recurse | ExportPackageOptions.IncludeDependencies);

            if (!File.Exists(outputPath))
            {
                Fail($"导出失败，未生成文件：{outputPath}");
                return;
            }

            Debug.Log($"unitypackage 已导出：{outputPath}");
        }

        private static void Fail(string message)
        {
            Debug.LogError(message);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
