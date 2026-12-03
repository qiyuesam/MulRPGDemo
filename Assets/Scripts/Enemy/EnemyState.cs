using System;
using Unity.Netcode;
using UnityEngine;

public enum EnemyAction : byte
{
    Idle, Patrol, Chase, Windup, Recovery, Return, Dead
}

public struct EnemyState : INetworkSerializable, IEquatable<EnemyState>
{
    public int Health;
    public int Birth;
    public int Sequence;
    public byte Phase;
    public EnemyAction Action;
    public uint StartTick;
    public uint EndTick;
    public Vector3 Center;
    public Vector3 Direction;
    public EnemyAttackShape Shape;
    public float Radius;
    public float Angle;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Health);
        serializer.SerializeValue(ref Birth);
        serializer.SerializeValue(ref Sequence);
        serializer.SerializeValue(ref Phase);
        serializer.SerializeValue(ref Action);
        serializer.SerializeValue(ref StartTick);
        serializer.SerializeValue(ref EndTick);
        serializer.SerializeValue(ref Center);
        serializer.SerializeValue(ref Direction);
        serializer.SerializeValue(ref Shape);
        serializer.SerializeValue(ref Radius);
        serializer.SerializeValue(ref Angle);
    }

    public bool Equals(EnemyState other)
    {
        return Health == other.Health && Birth == other.Birth && Sequence == other.Sequence &&
            Phase == other.Phase && Action == other.Action && StartTick == other.StartTick &&
            EndTick == other.EndTick && Center.Equals(other.Center) && Direction.Equals(other.Direction) &&
            Shape == other.Shape && Radius.Equals(other.Radius) && Angle.Equals(other.Angle);
    }
}
