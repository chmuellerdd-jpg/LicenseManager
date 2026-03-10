using System;

namespace Licensing.Core.Exceptions
{
    [Serializable]
    public class ClockTamperException : Exception
    {
        public ClockTamperException()
            : base("System clock tampering detected. The current time is earlier than the last known valid time.") { }

        public ClockTamperException(string message) : base(message) { }

        public ClockTamperException(string message, Exception inner) : base(message, inner) { }

        protected ClockTamperException(
            System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context) : base(info, context) { }
    }
}
