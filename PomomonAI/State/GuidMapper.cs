namespace PomomonAI.State;

/// <summary>
/// Maps 16-byte Guids to 2-byte short IDs for zero-allocation performance.
/// </summary>
public class GuidMapper
{
    private readonly Dictionary<Guid, short> _guidToId = new();
    private readonly List<Guid> _idToGuid = new();

    /// <summary>
    /// Gets the short ID for a Guid, creating a new mapping if it doesn't exist.
    /// </summary>
    public short GetOrAdd(Guid guid)
    {
        if (guid == Guid.Empty)
            return -1;

        if (_guidToId.TryGetValue(guid, out var id))
            return id;

        id = (short)_idToGuid.Count;
        _guidToId[guid] = id;
        _idToGuid.Add(guid);
        return id;
    }

    /// <summary>
    /// Retrieves the original Guid for a short ID.
    /// </summary>
    public Guid GetGuid(short id)
    {
        if (id == -1 || id >= _idToGuid.Count)
            return Guid.Empty;

        return _idToGuid[id];
    }

    /// <summary>
    /// Clears the mapper (useful across multiple games).
    /// </summary>
    public void Clear()
    {
        _guidToId.Clear();
        _idToGuid.Clear();
    }
}
