using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SurfRun.Data;
using UnityEngine;

namespace SurfRun.Tests
{
    public class GoldenV4Tests
    {
        private static string Root => Path.Combine(Application.dataPath, "..", "Docs", "ReferenceV3");

        public static IEnumerable<string> Runs()
        {
            foreach (var row in JArray.Parse(File.ReadAllText(Path.Combine(Root, "replays", "index.json"))))
                yield return (string)row["file"];
        }

        [TestCaseSource(nameof(Runs))]
        public void MatchesEveryCheckpointAndResult(string file) => ReplayParityV4.Verify(Root, file);
    }
}
