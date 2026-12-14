using System;
using UnityEngine;

namespace ElsaPetMod
{
    // Only the sender knows which gaps were idle. Compact those before packets can be lost.
    // Reliable carry events share this clock so they stay ordered relative to movement.
    internal sealed class SnapshotClock
    {
        private long previousTime, skipped, stamp;
        private bool resting;

        internal int Next(long nowMs, bool atRest = false)
        {
            long elapsed = nowMs - previousTime;
            if (resting && elapsed > 100) skipped += elapsed - 50;
            previousTime = nowMs;
            resting = atRest;
            stamp = Math.Max(stamp + 1, nowMs - skipped);
            return unchecked((int)stamp);
        }
    }

    internal sealed class SnapshotCadence
    {
        private double lastSend = double.NegativeInfinity;
        private double activeUntil;
        private PetSnapshot last;

        internal void Reset() => lastSend = double.NegativeInfinity;

        internal bool Ready(double now) =>
            now - lastSend + 0.000001 >= PetCompanionController.NetworkMovingInterval;

        // Compare against the last successfully transmitted pose, so small movements accumulate.
        private bool Changed(PetSnapshot frame) =>
            frame.OwnerId != last.OwnerId || frame.State != last.State ||
            frame.TargetId != last.TargetId || frame.IsPlayer != last.IsPlayer ||
            frame.InheritScale != last.InheritScale ||
            (frame.Position - last.Position).sqrMagnitude > 0.000001f ||
            Math.Abs(Quaternion.Dot(frame.Rotation, last.Rotation)) < 0.9999995f;

        internal bool IsAtRest(double now, PetSnapshot frame) =>
            !double.IsNegativeInfinity(lastSend) && now >= activeUntil - 0.15 && !Changed(frame);

        internal bool ShouldSend(double now, PetSnapshot frame) =>
            Ready(now) && (now <= activeUntil || now - lastSend >= PetCompanionController.NetworkStoppedInterval ||
                           Changed(frame));

        internal void Sent(double now, PetSnapshot frame)
        {
            // Repeat the final pose for a few ticks, then rely on the idle heartbeat.
            if (double.IsNegativeInfinity(lastSend) || Changed(frame)) activeUntil = now + 0.25;
            lastSend = now;
            last = frame;
        }
    }
}
