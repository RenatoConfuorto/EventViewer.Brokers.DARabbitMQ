using System.Collections.Generic;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Outcome of an integer expression evaluation.
    /// </summary>
    internal sealed class ExpressionResult
    {
        /// <summary>
        /// Value (meaningful only when <see cref="Success"/>).
        /// </summary>
        public long Value { get; set; }

        /// <summary>
        /// Syntax or semantic error, null when none.
        /// </summary>
        public string Error { get; set; }

        /// <summary>
        /// Identifiers that are neither macros, enum members nor manual constants.
        /// </summary>
        public List<string> MissingConstants { get; } = new List<string>();

        /// <summary>
        /// Unknown types used in sizeof.
        /// </summary>
        public List<string> MissingTypes { get; } = new List<string>();

        /// <summary>
        /// True when the value is valid.
        /// </summary>
        public bool Success
        {
            get { return Error == null && MissingConstants.Count == 0 && MissingTypes.Count == 0; }
        }

        /// <summary>
        /// Records a missing constant once.
        /// </summary>
        public void AddMissingConstant(string name)
        {
            if (!MissingConstants.Contains(name))
            {
                MissingConstants.Add(name);
            }
        }

        /// <summary>
        /// Records a missing type once.
        /// </summary>
        public void AddMissingType(string name)
        {
            if (!MissingTypes.Contains(name))
            {
                MissingTypes.Add(name);
            }
        }

        /// <summary>
        /// Records the first error.
        /// </summary>
        public void SetError(string error)
        {
            if (Error == null)
            {
                Error = error;
            }
        }
    }
}
