namespace NPC_Systems
{
    /// <summary>
    /// Backward-compatible alias for <see cref="NPCZone"/>.
    /// Kept so existing scenes/prefabs that reference "Area" components still
    /// work — it inherits everything (circle radius + polygon drawing).
    /// New code should use <see cref="NPCZone"/> directly.
    /// </summary>
    public class Area : NPCZone
    {
    }
}
