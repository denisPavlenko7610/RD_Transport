using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace RDTransport.Editor
{
	/// <summary>Builds the Android APK from the menu or in batch mode with -executeMethod RDTransport.Editor.AndroidBuild.Build.</summary>
	public static class AndroidBuild
	{
		private const string OutputPath = "Builds/Android/RD_Transport.apk";

		[MenuItem("RD Transport/Build Android APK")]
		public static void Build()
		{
			Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
			BuildPlayerOptions options = new()
			{
				scenes = Array.ConvertAll(EditorBuildSettings.scenes, scene => scene.path),
				locationPathName = OutputPath,
				target = BuildTarget.Android,
				targetGroup = BuildTargetGroup.Android
			};
			BuildReport report = BuildPipeline.BuildPlayer(options);
			if (report.summary.result != BuildResult.Succeeded)
				throw new InvalidOperationException($"The Android build ended with {report.summary.result} and {report.summary.totalErrors} errors.");
		}
	}
}
