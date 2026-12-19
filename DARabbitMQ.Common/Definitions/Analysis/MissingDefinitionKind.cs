namespace DARabbitMQ.Common.Definitions.Analysis
{
    /// <summary>
    /// Kind of a missing definition (spec 6.6).
    /// </summary>
    public enum MissingDefinitionKind
    {
        IncludedFile,
        Type,
        Constant,
        CommentStruct,

        /// <summary>
        /// A struct defined more than once: the first definition is kept (ATT-002 decision: every case is reported).
        /// </summary>
        DuplicateStruct
    }
}
