namespace SurfRun.Game
{
    public sealed class CampaignRoute
    {
        public readonly struct Break
        {
            public readonly string Id, Name, Sky, Water;
            public readonly int Par;
            public Break(string id, string name, string sky, string water, int par)
            {
                Id = id; Name = name; Sky = sky; Water = water; Par = par;
            }
        }

        // Order and palettes match the pinned campaign. Progress lasts for this scene.
        static readonly Break[] Levels = {
            new Break("sunset-cove","Sunset Cove","#f6a26b","#2a7f9e",7700),
            new Break("coral-shallows","Coral Shallows","#7fd6e8","#17a39a",11200),
            new Break("bioluminescent-night","Bioluminescent Night","#050a1c","#0c3f6b",10800),
            new Break("hurricane-alley","Hurricane Alley","#4a5560","#3c6f7a",10100),
            new Break("arctic-fjord","Arctic Fjord","#cfe6f2","#4f8fc0",9500),
            new Break("lava-tubes","Lava Tubes","#2a0a05","#b8431c",10200)
        };
        public int Index { get; private set; }
        public Break Current => Levels[Index];
        public bool Bonus => Index == Levels.Length - 1;
        public Break Next => Levels[(Index + 1) % Levels.Length];

        public void Resolve(string mode)
        {
            if (mode == "done") Index = (Index + 1) % Levels.Length;
        }
    }
}
