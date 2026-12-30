using System;
using System.Collections.Generic;
using NUnit.Framework;
using RDTransport.Editor;

namespace RDTransport.Tests
{
	public sealed class ThemeColorAuditTests
	{
		[Test]
		public void ProjectHasNoFixedColorsOutsideVariables()
		{
			IReadOnlyList<string> findings = ThemeColorAudit.FindProjectFixedColors();
			Assert.That(findings, Is.Empty, string.Join(Environment.NewLine, findings));
		}

		[Test]
		public void FindsUssColorsOutsideCustomPropertiesButIgnoresVariables()
		{
			IReadOnlyList<string> findings = ThemeColorAudit.FindFixedColors("Assets/_Project/UI/Fixture.uss",
				".panel { --ink: #123456; color: var(--white); }\n.panel {\n background-color:\n #ffffff;\n}");

			Assert.That(findings, Has.Count.EqualTo(1));
			StringAssert.Contains(":4:", findings[0]);
			StringAssert.Contains("#ffffff", findings[0]);

			IReadOnlyList<string> namedFindings = ThemeColorAudit.FindFixedColors("Assets/_Project/UI/Fixture.uss",
				".label { color: white; }");
			Assert.That(namedFindings, Has.Count.EqualTo(1));
		}

		[Test]
		public void FindsCSharpColorsOutsideVariableDeclarations()
		{
			IReadOnlyList<string> findings = ThemeColorAudit.FindFixedColors("Assets/_Project/Runtime/Fixture.cs",
				"private static readonly Color Accent = new Color32(255, 0, 0, 255);\n" +
				"private void Draw() { paint.color = new Color(1f, 0f, 0f); }");

			Assert.That(findings, Has.Count.EqualTo(1));
			StringAssert.Contains(":2:", findings[0]);
			StringAssert.Contains("new Color(1f, 0f, 0f)", findings[0]);
		}

		[Test]
		public void FindsMultilineCSharpColorsButIgnoresVariableInitializers()
		{
			IReadOnlyList<string> findings = ThemeColorAudit.FindFixedColors("Assets/_Project/Runtime/Fixture.cs",
				"private static readonly Color Accent =\n" +
				"\tnew Color32(\n\t\t255, 0, 0, 255);\n" +
				"private void Draw()\n{\n\tpaint.color = new Color(\n\t\t1f, 0f, 0f);\n}");

			Assert.That(findings, Has.Count.EqualTo(1));
			StringAssert.Contains(":6:", findings[0]);
			StringAssert.Contains("new Color(", findings[0]);
		}
	}
}