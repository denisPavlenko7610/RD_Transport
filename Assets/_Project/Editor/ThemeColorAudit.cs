using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace RDTransport.Editor
{
	public static class ThemeColorAudit
	{
		private static readonly Regex BlockComments = new(@"/\*.*?\*/", RegexOptions.Singleline);
		private static readonly Regex LineComments = new(@"//.*");
		private static readonly Regex UssDeclaration = new(@"(?<property>--[\w-]+|[\w-]+)\s*:\s*(?<value>[^;{}]+)");
		private static readonly Regex UssColorLiteral = new(@"#[0-9a-f]{3,8}\b|\b(?:rgba?|hsla?|color)\s*\([^)]*\)", RegexOptions.IgnoreCase);
		private static readonly Regex UssNamedColor = new(
			@"\b(?:aliceblue|antiquewhite|aqua|aquamarine|azure|beige|bisque|black|blanchedalmond|blue|blueviolet|brown|burlywood|cadetblue|chartreuse|chocolate|coral|cornflowerblue|cornsilk|crimson|cyan|darkblue|darkcyan|darkgoldenrod|darkgray|darkgrey|darkgreen|darkkhaki|darkmagenta|darkolivegreen|darkorange|darkorchid|darkred|darksalmon|darkseagreen|darkslateblue|darkslategray|darkslategrey|darkturquoise|darkviolet|deeppink|deepskyblue|dimgray|dimgrey|dodgerblue|firebrick|floralwhite|forestgreen|fuchsia|gainsboro|ghostwhite|gold|goldenrod|gray|grey|green|greenyellow|honeydew|hotpink|indianred|indigo|ivory|khaki|lavender|lavenderblush|lawngreen|lemonchiffon|lightblue|lightcoral|lightcyan|lightgoldenrodyellow|lightgray|lightgrey|lightgreen|lightpink|lightsalmon|lightseagreen|lightskyblue|lightslategray|lightslategrey|lightsteelblue|lightyellow|lime|limegreen|linen|magenta|maroon|mediumaquamarine|mediumblue|mediumorchid|mediumpurple|mediumseagreen|mediumslateblue|mediumspringgreen|mediumturquoise|mediumvioletred|midnightblue|mintcream|mistyrose|moccasin|navajowhite|navy|oldlace|olive|olivedrab|orange|orangered|orchid|palegoldenrod|palegreen|paleturquoise|palevioletred|papayawhip|peachpuff|peru|pink|plum|powderblue|purple|rebeccapurple|red|rosybrown|royalblue|saddlebrown|salmon|sandybrown|seagreen|seashell|sienna|silver|skyblue|slateblue|slategray|slategrey|snow|springgreen|steelblue|tan|teal|thistle|tomato|turquoise|violet|wheat|white|whitesmoke|yellow|yellowgreen|transparent)\b",
			RegexOptions.IgnoreCase);
		private static readonly Regex CSharpColorConstructor = new(@"new\s+Color(?:32)?\s*\((?<channels>[^()]*)\)", RegexOptions.Singleline);
		private static readonly Regex NumericChannel = new(@"^[-+]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][-+]?\d+)?[fFdDmM]?$");
		private static readonly Regex CSharpNamedColor = new(@"\bColor(?:32)?\.(?:clear|black|white|red|green|blue|yellow|cyan|magenta|gray|grey)\b");
		private static readonly Regex ParsedColor = new(@"ColorUtility\.(?:TryParseHtmlString|ParseHtmlString)\s*\(\s*[""'][^""']+[""']");
		private static readonly Regex CSharpStringLiteral = new(@"@?""(?:\\.|""""|[^""\\])*""|'(?:\\.|[^'\\])*'", RegexOptions.Singleline);
		private static readonly Regex ColorVariableDeclaration = new(@"\bColor(?:32)?\s+\w+\s*=\s*$");

		[MenuItem("RD Transport/Audit Theme Colors")]
		public static void Run()
		{
			IReadOnlyList<string> findings = FindProjectFixedColors();
			if (findings.Count == 0)
			{
				Debug.Log("Theme color audit passed: no fixed color literals outside variables; allowlist is empty.");
				return;
			}

			Debug.LogError($"Theme color audit found {findings.Count} fixed color literal(s) outside variables:\n{string.Join(Environment.NewLine, findings)}");
		}

		public static IReadOnlyList<string> FindProjectFixedColors()
		{
			string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "_Project"));
			string[] files = Directory.GetFiles(projectRoot, "*", SearchOption.AllDirectories);
			Array.Sort(files, StringComparer.Ordinal);
			List<string> findings = new();
			foreach (string file in files)
			{
				string extension = Path.GetExtension(file);
				if (!extension.Equals(".uss", StringComparison.OrdinalIgnoreCase) &&
				    !extension.Equals(".cs", StringComparison.OrdinalIgnoreCase))
					continue;

				string relativePath = "Assets/_Project/" + file.Substring(projectRoot.Length)
					.TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Replace('\\', '/');
				findings.AddRange(FindFixedColors(relativePath, File.ReadAllText(file)));
			}

			return findings;
		}

		public static IReadOnlyList<string> FindFixedColors(string assetPath, string source)
		{
			List<string> findings = new();
			string uncommented = BlockComments.Replace(source, match => Regex.Replace(match.Value, @"[^\r\n]", " "));
			uncommented = LineComments.Replace(uncommented, string.Empty);
			bool isUss = Path.GetExtension(assetPath).Equals(".uss", StringComparison.OrdinalIgnoreCase);
			if (isUss)
				FindUssColors(assetPath, uncommented, findings);
			else if (Path.GetExtension(assetPath).Equals(".cs", StringComparison.OrdinalIgnoreCase))
				FindCSharpColors(assetPath, uncommented, findings);

			return findings;
		}

		private static void FindUssColors(string assetPath, string source, List<string> findings)
		{
			foreach (Match declaration in UssDeclaration.Matches(source))
			{
				string property = declaration.Groups["property"].Value;
				if (property.StartsWith("--", StringComparison.Ordinal))
					continue;

				string value = declaration.Groups["value"].Value;
				int valueIndex = declaration.Groups["value"].Index;
				AddMatches(UssColorLiteral, value, valueIndex, source, assetPath, findings);
				if (property.Equals("background", StringComparison.OrdinalIgnoreCase) ||
				    property.EndsWith("color", StringComparison.OrdinalIgnoreCase))
				{
					string namedColors = Regex.Replace(value, @"var\s*\(\s*--[\w-]+\s*\)",
						match => Regex.Replace(match.Value, @"[^\r\n]", " "), RegexOptions.IgnoreCase);
					AddMatches(UssNamedColor, namedColors, valueIndex, source, assetPath, findings);
				}
			}
		}

		private static void FindCSharpColors(string assetPath, string source, List<string> findings)
		{
			MatchCollection strings = CSharpStringLiteral.Matches(source);
			foreach (Match color in ParsedColor.Matches(source))
			{
				if (!IsInsideString(strings, color.Index) && !IsColorVariableDeclaration(source, color.Index))
					AddFinding(findings, assetPath, LineNumberAt(source, color.Index), color.Value);
			}

			string code = CSharpStringLiteral.Replace(source, match => Regex.Replace(match.Value, @"[^\r\n]", " "));
			foreach (Match color in CSharpColorConstructor.Matches(code))
			{
				if (IsColorVariableDeclaration(code, color.Index) || !HasNumericRgbChannels(color.Groups["channels"].Value))
					continue;

				AddFinding(findings, assetPath, LineNumberAt(code, color.Index), color.Value);
			}

			foreach (Match color in CSharpNamedColor.Matches(code))
			{
				if (!IsColorVariableDeclaration(code, color.Index))
					AddFinding(findings, assetPath, LineNumberAt(code, color.Index), color.Value);
			}
		}

		private static bool HasNumericRgbChannels(string channels)
		{
			string[] values = channels.Split(',');
			return values.Length >= 3 && NumericChannel.IsMatch(values[0].Trim()) &&
			       NumericChannel.IsMatch(values[1].Trim()) && NumericChannel.IsMatch(values[2].Trim());
		}

		private static bool IsColorVariableDeclaration(string source, int index) =>
			ColorVariableDeclaration.IsMatch(source.Substring(0, index));

		private static bool IsInsideString(MatchCollection strings, int index)
		{
			foreach (Match value in strings)
			{
				if (index >= value.Index && index < value.Index + value.Length)
					return true;
			}

			return false;
		}

		private static int LineNumberAt(string source, int index)
		{
			int lineNumber = 1;
			for (int position = 0; position < index; position++)
			{
				if (source[position] == '\n')
					lineNumber++;
			}

			return lineNumber;
		}

		private static void AddMatches(Regex regex, string value, int valueIndex, string source, string assetPath,
			List<string> findings)
		{
			foreach (Match color in regex.Matches(value))
				AddFinding(findings, assetPath, LineNumberAt(source, valueIndex + color.Index), color.Value);
		}

		private static void AddFinding(List<string> findings, string assetPath, int lineNumber, string color) =>
			findings.Add($"{assetPath}:{lineNumber}: fixed color '{color}' is not in a variable.");
	}
}