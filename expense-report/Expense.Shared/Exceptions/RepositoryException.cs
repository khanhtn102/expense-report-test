using System.Runtime.Serialization;

namespace Expense.Shared.Exceptions
{
    [Serializable]
    public sealed class RepositoryException : Exception
    {
        public RepositoryException(string message) : base(message)
        {
        }

        public RepositoryException(string message, Exception exception) : base(message, exception)
        {
        }

        private RepositoryException(SerializationInfo info, StreamingContext context) : base(info, context)
        {
        }

        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
        }
    }
}
