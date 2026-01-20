using Unity.Netcode;
using Unity.Collections; // Required for FixedString
using System;

[System.Serializable]
public struct PlayerNetworkState : INetworkSerializable, IEquatable<PlayerNetworkState>
{
    public ulong ClientId;
    public FixedString64Bytes PlayerName;
    public int Score;
    public PlayerTeam Team; 

    
    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref ClientId);
        serializer.SerializeValue(ref PlayerName);
        serializer.SerializeValue(ref Score);
        serializer.SerializeValue(ref Team);
    }

    // Required to detect if data changed in a NetworkList
    public bool Equals(PlayerNetworkState other)
    {
        return ClientId == other.ClientId &&
               PlayerName == other.PlayerName &&
               Score == other.Score &&
               Team == other.Team;
    }
}