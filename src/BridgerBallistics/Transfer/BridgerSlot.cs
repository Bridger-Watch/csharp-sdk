namespace BridgerBallistics.Transfer;

/// <summary>
/// Which of the Bridger Watch's four ballistic-profile slots to target. Pin a
/// specific slot to overwrite it, or use <see cref="Auto"/> to let Bridger decide
/// (it defaults to slot 0).
/// </summary>
public enum BridgerSlot { Auto, Slot0, Slot1, Slot2, Slot3 }

public static class BridgerSlotExtensions
{
    /// <summary>The numeric slot index (0–3), or null for <see cref="BridgerSlot.Auto"/>.</summary>
    public static int? Index(this BridgerSlot slot) => slot switch
    {
        BridgerSlot.Slot0 => 0,
        BridgerSlot.Slot1 => 1,
        BridgerSlot.Slot2 => 2,
        BridgerSlot.Slot3 => 3,
        _ => null,
    };

    /// <summary>Creates a pinned slot from an index in 0..3, or null if out of range.</summary>
    public static BridgerSlot? FromIndex(int index) => index switch
    {
        0 => BridgerSlot.Slot0,
        1 => BridgerSlot.Slot1,
        2 => BridgerSlot.Slot2,
        3 => BridgerSlot.Slot3,
        _ => null,
    };
}
