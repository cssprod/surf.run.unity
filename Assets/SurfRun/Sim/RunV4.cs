using System;
using System.Collections.Generic;

namespace SurfRun.Sim.V4
{
    // One owner per run. The view reads State after each tick and copies any
    // events it needs before advancing again. Idle and wipe waits are omitted.
    public sealed class Run
    {
        private readonly Course course;
        private readonly Tuning tuning;
        private readonly List<InputRun> frames = new List<InputRun>();
        public IReadOnlyList<InputRun> Frames => frames;
        public SimState State { get; }

        public Run(Course course, Tuning tuning)
        {
            if (course?.segs == null || course.segs.Length == 0 || course.items == null)
                throw new ArgumentException("A compiled course is required");
            if (tuning.tickHz != 60) throw new ArgumentException("Expected 60 Hz");
            this.course = course;
            this.tuning = tuning.Copy();
            State = Rules.Create(course, this.tuning);
        }

        public bool Advance(Input input)
        {
            int before = State.tick;
            Rules.Step(State, input, tuning, course);
            if (State.tick == before) return false;
            InputRun.Append(frames, input);
            return true;
        }

        public RunSummary Summary(string mode, long? seed = null) => new RunSummary(State, course, tuning, mode, seed);
    }
}
