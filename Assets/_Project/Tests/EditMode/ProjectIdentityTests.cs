using System.IO;
using NUnit.Framework;
using RDTransport.Infrastructure;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace RDTransport.Tests
{
	public sealed class ProjectIdentityTests
	{
		[Test]
		public void PlayerSettingsAllowLandscapeRotationButNotPortrait()
		{
			Assert.That(PlayerSettings.allowedAutorotateToPortrait, Is.False);
			Assert.That(PlayerSettings.allowedAutorotateToPortraitUpsideDown, Is.False);
			Assert.That(PlayerSettings.allowedAutorotateToLandscapeLeft, Is.True);
			Assert.That(PlayerSettings.allowedAutorotateToLandscapeRight, Is.True);
		}

		[Test]
		public void CompanyIdentityUsesNewPersistentSaveDirectory()
		{
			Assert.That(PlayerSettings.companyName, Is.EqualTo("RD Transport"));
			Assert.That(PlayerSettings.productName, Is.EqualTo("RD Transport"));
			Assert.That(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), Is.EqualTo("com.rd.transport"));
			Assert.That(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone), Is.EqualTo("com.rd.transport"));

			DirectoryInfo productDirectory = new(UnityEngine.Application.persistentDataPath);
			Assert.That(productDirectory.Name, Is.EqualTo(PlayerSettings.productName));
			Assert.That(productDirectory.Parent, Is.Not.Null);
			Assert.That(productDirectory.Parent.Name, Is.EqualTo(PlayerSettings.companyName));
			Assert.That(CompanySave.DefaultDirectory, Is.EqualTo(Path.Combine(UnityEngine.Application.persistentDataPath, "Dispatch")));
		}
	}
}