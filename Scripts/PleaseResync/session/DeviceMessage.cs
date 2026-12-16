using MessagePack;

namespace PleaseResync
{
    [Union(0, typeof(DeviceSyncMessage))]
    [Union(1, typeof(DeviceSyncConfirmMessage))]
    [Union(2, typeof(DeviceInputMessage))]
    [Union(3, typeof(DeviceInputAckMessage))]
    [Union(4, typeof(HealthCheckMessage))]
    [Union(5, typeof(PingMessage))]
    [Union(6, typeof(MatchConfigMessage))]
    [Union(7, typeof(RematchMessage))]
    [MessagePackObject]
    public abstract class DeviceMessage
    {
        [Key(0)]
        public uint SequenceNumber; // currently unused // TODO
    }

    [MessagePackObject]
    public class DeviceSyncMessage : DeviceMessage
    {
        [Key(1)]
        public uint DeviceId;
        [Key(2)]
        public uint PlayerCount;
        [Key(3)]
        public uint RandomRequest;

        public override string ToString() { return $"{typeof(DeviceSyncMessage)}: {new { DeviceId, PlayerCount, RandomRequest }}"; }
    }

    [MessagePackObject]
    public class DeviceSyncConfirmMessage : DeviceMessage
    {
        [Key(1)]
        public uint DeviceId;
        [Key(2)]
        public uint PlayerCount;
        [Key(3)]
        public uint RandomResponse;

        public override string ToString() { return $"{typeof(DeviceSyncConfirmMessage)}: {new { DeviceId, PlayerCount, RandomResponse }}"; }
    }

    [MessagePackObject]
    public class DeviceInputMessage : DeviceMessage
    {
        [Key(1)]
        public int Advantage;
        [Key(2)]
        public uint StartFrame;
        [Key(3)]
        public uint EndFrame;
        [Key(4)]
        public byte[] Input;

        public override string ToString() { return $"{typeof(DeviceInputMessage)}: {new { Advantage, StartFrame, EndFrame, Input }}"; }
    }

    [MessagePackObject]
    public class DeviceInputAckMessage : DeviceMessage
    {
        [Key(1)]
        public uint Frame;

        public override string ToString() { return $"{typeof(DeviceInputAckMessage)}: {new { Frame }}"; }
    }

    [MessagePackObject]
    public class HealthCheckMessage : DeviceMessage
    {
        [Key(1)]
        public int Frame;
        [Key(2)]
        public uint Checksum;

        public override string ToString() { return $"{typeof(HealthCheckMessage)}: {new { Frame, Checksum }}"; }
    }

    [MessagePackObject]
    public class PingMessage : DeviceMessage
    {
        [Key(1)]
        public uint PingTime;
        [Key(2)]
        public bool Returning;

        public override string ToString() { return $"{typeof(PingMessage)}: {new { PingTime, Returning }}"; }
    }

    //What each side thinks it is about to play. Two peers that disagree would start a match
    //with different characters or stage and desync, so they compare this before frames start.
    [MessagePackObject]
    public class MatchConfigMessage : DeviceMessage
    {
        [Key(1)]
        public ulong Fingerprint;
        [Key(2)]
        public string Description;
        //True when this message is only confirming that the sender received ours.
        [Key(3)]
        public bool Receipt;

        public override string ToString() { return $"{typeof(MatchConfigMessage)}: {new { Fingerprint, Description, Receipt }}"; }
    }

    //A rematch has to be asked for by both players, so each side says so over the same link that
    //agreed the match. Neither side reloads on its own vote.
    [MessagePackObject]
    public class RematchMessage : DeviceMessage
    {
        [Key(1)]
        public bool Vote;

        public override string ToString() { return $"{typeof(RematchMessage)}: {new { Vote }}"; }
    }
}
