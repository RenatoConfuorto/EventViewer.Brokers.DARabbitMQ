namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// State of an #if group.
    /// </summary>
    internal sealed class ConditionalState
    {
        public ConditionalState(bool parentActive, bool active)
        {
            ParentActive = parentActive;
            Active = active;
            BranchTaken = active;
        }

        public bool ParentActive { get; }

        public bool Active { get; set; }

        public bool BranchTaken { get; set; }
    }
}
