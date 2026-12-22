using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using SurfRun.Data;
using Xunit;

namespace SurfRun.Tests
{
    public class GoldenV4Tests
    {
        private static string Root => Path.Combine(TestPaths.Root, "Docs", "ReferenceV3");

        public static IEnumerable<object[]> Runs()
        {
            foreach (var row in JArray.Parse(File.ReadAllText(Path.Combine(Root, "replays", "index.json"))))
                yield return new object[] { (string)row["file"] };
        }

        [Theory]
        [MemberData(nameof(Runs))]
        public void MatchesEveryCheckpointAndResult(string file) => ReplayParityV4.Verify(Root, file);
    }
}
