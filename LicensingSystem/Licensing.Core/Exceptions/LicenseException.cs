using System;

namespace Licensing.Core.Exceptions
{
    [Serializable]
    public class LicenseException : Exception
    {
        public LicenseException() : base("License validation failed.") { }

        public LicenseException(string message) : base(message) { }

        public LicenseException(string message, Exception inner) : base(message, inner) { }

        protected LicenseException(
            System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context) : base(info, context) { }
    }
}
