using System;
using System.Collections.Generic;

namespace ElsaPetMod
{
    // Host timestamps are used only as differences. Client and host clocks need not agree.
    internal sealed class SnapshotTimeline
    {
        private const int Capacity = 20;
        private readonly List<(double time, PetSnapshot frame)> samples = new(Capacity);
        private double cursor;
        internal int Count => samples.Count;
        internal PetSnapshot Latest => samples[Count - 1].frame;

        internal void Reset() => samples.Clear();

        internal bool Push(PetSnapshot frame, double delay, out bool overflow)
        {
            overflow = false;
            if (Count == 0)
            {
                samples.Add((0, frame));
                cursor = -delay;
                return true;
            }

            int elapsed = unchecked(frame.Stamp - Latest.Stamp);
            if (elapsed <= 0) return false;
            double time = samples[Count - 1].time + elapsed * 0.001;
            // Restore the configured delay after idling. Never compress missing movement here.
            if (Latest.AtRest && Count == 1 && cursor >= samples[0].time)
                cursor = samples[0].time - delay;
            if (Count == Capacity)
            {
                samples.RemoveAt(0);
                overflow = true;
                cursor = Math.Max(cursor, samples[0].time);
            }
            samples.Add((time, frame));
            return true;
        }

        internal float Advance(double dt, double delay, out PetSnapshot from, out PetSnapshot to)
        {
            double latest = samples[Count - 1].time;
            double depth = latest - cursor;
            // Leave a full tick of tolerance for normal packet spacing.
            double excess = depth - delay;
            double speed = excess > 0.05 ? 1 + Math.Min(0.10, excess * 0.5) :
                           excess < -0.06 ? 0.95 : 1;
            cursor = Math.Min(latest, cursor + dt * speed);
            while (Count > 1 && samples[1].time <= cursor) samples.RemoveAt(0);

            from = samples[0].frame;
            to = Count > 1 ? samples[1].frame : from;
            if (Count == 1 || cursor <= samples[0].time) return 0;
            return (float)((cursor - samples[0].time) / (samples[1].time - samples[0].time));
        }
    }
}
