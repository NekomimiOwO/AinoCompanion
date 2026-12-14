using System;
using static System.Buffers.Binary.BinaryPrimitives;
using UnityEngine;
using PetState = ElsaPetMod.PetCompanionController.PetState;

namespace ElsaPetMod
{
    // Each frame is independently decodable, even if the previous frame was lost.
    internal struct PetSnapshot
    {
        private const uint Signature = 0x02436941; // "AiC" + version 2, little endian
        private const int Size = 37;
        private const byte HasTarget = 8, Player = 16, Inherit = 32, Rest = 64;
        internal int PetId, OwnerId, Stamp, TargetId;
        internal PetState State;
        internal bool IsPlayer, InheritScale, AtRest;
        internal Vector3 Position;
        internal Quaternion Rotation;

        internal static bool IsNewer(int stamp, int previous) => unchecked(stamp - previous) > 0;

        internal static bool ValidPosition(float x, float y, float z) =>
            float.IsFinite(x * x + y * y + z * z);

        internal static bool HasSignature(byte[] data) =>
            data.Length >= 4 && ReadUInt32LittleEndian(data) == Signature;

        private bool Valid()
        {
            float norm = Rotation.x * Rotation.x + Rotation.y * Rotation.y +
                         Rotation.z * Rotation.z + Rotation.w * Rotation.w;
            return PetId > 0 && OwnerId >= 0 && OwnerId != PetId &&
                   TargetId >= 0 && TargetId != PetId &&
                   (TargetId != 0 || (!IsPlayer && !InheritScale)) && !(IsPlayer && InheritScale) &&
                   (uint)State <= (uint)PetState.Dead &&
                   ValidPosition(Position.x, Position.y, Position.z) &&
                   norm >= 0.999f && norm <= 1.001f;
        }

        private static short Pack(float value) =>
            (short)Math.Round(Math.Clamp(value, -1f, 1f) * 32767f);

        internal byte[] Encode()
        {
            if (!Valid()) return null;
            byte[] bytes = new byte[TargetId == 0 ? Size : Size + 4];
            Span<byte> b = bytes;
            WriteUInt32LittleEndian(b, Signature);
            WriteInt32LittleEndian(b.Slice(4), PetId);
            WriteInt32LittleEndian(b.Slice(8), OwnerId);
            WriteInt32LittleEndian(b.Slice(12), Stamp);
            b[16] = (byte)((int)State | (TargetId > 0 ? HasTarget : 0) |
                          (IsPlayer ? Player : 0) | (InheritScale ? Inherit : 0) | (AtRest ? Rest : 0));
            WriteInt32LittleEndian(b.Slice(17), BitConverter.SingleToInt32Bits(Position.x));
            WriteInt32LittleEndian(b.Slice(21), BitConverter.SingleToInt32Bits(Position.y));
            WriteInt32LittleEndian(b.Slice(25), BitConverter.SingleToInt32Bits(Position.z));
            WriteInt16LittleEndian(b.Slice(29), Pack(Rotation.x));
            WriteInt16LittleEndian(b.Slice(31), Pack(Rotation.y));
            WriteInt16LittleEndian(b.Slice(33), Pack(Rotation.z));
            WriteInt16LittleEndian(b.Slice(35), Pack(Rotation.w));
            if (TargetId > 0) WriteInt32LittleEndian(b.Slice(Size), TargetId);
            return bytes;
        }

        internal static bool TryDecode(byte[] data, int expectedPetId, out PetSnapshot frame)
        {
            frame = default;
            if ((data.Length != Size && data.Length != Size + 4) || !HasSignature(data)) return false;
            ReadOnlySpan<byte> b = data;
            byte flags = b[16];
            bool carrying = (flags & HasTarget) != 0;
            if ((flags & 0x80) != 0 || carrying != (b.Length > Size) ||
                ReadInt32LittleEndian(b.Slice(4)) != expectedPetId) return false;

            frame.PetId = expectedPetId;
            frame.OwnerId = ReadInt32LittleEndian(b.Slice(8));
            frame.Stamp = ReadInt32LittleEndian(b.Slice(12));
            frame.State = (PetState)(flags & 7);
            frame.IsPlayer = (flags & Player) != 0;
            frame.InheritScale = (flags & Inherit) != 0;
            frame.AtRest = (flags & Rest) != 0;
            if (carrying)
            {
                frame.TargetId = ReadInt32LittleEndian(b.Slice(Size));
                if (frame.TargetId <= 0) return false;
            }
            frame.Position = new Vector3(
                BitConverter.Int32BitsToSingle(ReadInt32LittleEndian(b.Slice(17))),
                BitConverter.Int32BitsToSingle(ReadInt32LittleEndian(b.Slice(21))),
                BitConverter.Int32BitsToSingle(ReadInt32LittleEndian(b.Slice(25))));
            frame.Rotation = new Quaternion(
                ReadInt16LittleEndian(b.Slice(29)) / 32767f, ReadInt16LittleEndian(b.Slice(31)) / 32767f,
                ReadInt16LittleEndian(b.Slice(33)) / 32767f, ReadInt16LittleEndian(b.Slice(35)) / 32767f);
            if (!frame.Valid()) return false;
            frame.Rotation = Quaternion.Normalize(frame.Rotation);
            return true;
        }
    }
}
