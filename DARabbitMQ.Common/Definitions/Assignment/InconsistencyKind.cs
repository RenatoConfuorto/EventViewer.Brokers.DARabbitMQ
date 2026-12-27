namespace DARabbitMQ.Common.Definitions.Assignment
{
    /// <summary>
    /// Kind of a blocking inconsistency (spec 6.7).
    /// </summary>
    public enum InconsistencyKind
    {
        DuplicateCode,
        DuplicateName,
        ManualMissingCode,
        ManualMissingName,
        DuplicateTypeName
    }
}
