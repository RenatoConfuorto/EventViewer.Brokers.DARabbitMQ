namespace EventViewer.Views.DARabbitMQ.Entities
{
    /// <summary>
    /// Item of a filter combo box: a label and the value it filters on (null = all).
    /// </summary>
    public class FilterOption
    {
        public FilterOption(string label, object value)
        {
            Label = label;
            Value = value;
        }

        public string Label { get; }

        public object Value { get; }

        public override string ToString() => Label;
    }
}
