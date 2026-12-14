using System;
using System.IO;
using SurfRun.Data;

namespace SurfRun.Tests
{
    internal static class TestPaths
    {
        private static string _root;
        private static HandoffSet _set;

        /// <summary>The Unity repo root (the folder holding Assets/SurfRun/Handoff).</summary>
        public static string Root
        {
            get
            {
                if (_root != null) return _root;
                var dir = new DirectoryInfo(AppContext.BaseDirectory);
                while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "SurfRun", "Handoff"))) dir = dir.Parent;
                if (dir == null) throw new DirectoryNotFoundException("Assets/SurfRun/Handoff not found above " + AppContext.BaseDirectory);
                _root = dir.FullName;
                return _root;
            }
        }

        public static string Handoff
        {
            get { return Path.Combine(Root, "Assets", "SurfRun", "Handoff"); }
        }

        public static string Fixture(string name)
        {
            return Path.Combine(Root, "Tests", "DotNet", "Fixtures", name);
        }

        public static HandoffSet Set
        {
            get { return _set ?? (_set = HandoffSet.FromDirectory(Handoff)); }
        }

        public static double FromHex(string h)
        {
            return BitConverter.Int64BitsToDouble(unchecked((long)Convert.ToUInt64(h, 16)));
        }

        public static string Hex(double x)
        {
            return BitConverter.DoubleToInt64Bits(x).ToString("x16");
        }
    }
}
