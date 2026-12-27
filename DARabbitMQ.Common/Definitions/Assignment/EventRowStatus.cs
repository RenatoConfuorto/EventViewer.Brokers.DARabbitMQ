namespace DARabbitMQ.Common.Definitions.Assignment
{
    /// <summary>
    /// Status of an event row (spec 6.7, 6.8).
    /// </summary>
    public enum EventRowStatus
    {
        New,
        Modified,
        Unchanged,
        Orphan,
        CodeConflict
    }
}
