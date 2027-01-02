public readonly struct NPCNeedEventData
{
    public readonly string CharacterId;
    public readonly NPCNeedType NeedType;
    public readonly float OldValue, NewValue;
    public readonly double GameTime;

    internal NPCNeedEventData(NPCNeedsState state, NPCNeedType type, float previous)
    {
        CharacterId = state.CharacterId;
        NeedType = type;
        OldValue = previous;
        NewValue = state.GetNeedValue(type);
        GameTime = state.LastUpdateTime;
    }
}
