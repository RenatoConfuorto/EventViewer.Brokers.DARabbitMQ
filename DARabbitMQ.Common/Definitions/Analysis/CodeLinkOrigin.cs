namespace DARabbitMQ.Common.Definitions.Analysis
{
    /// <summary>
    /// How a code is linked to a struct (spec 6.3, 6.7 Origin column).
    /// </summary>
    public enum CodeLinkOrigin
    {
        Comment,
        Name,
        Manual,
        None
    }
}
