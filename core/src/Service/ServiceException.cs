using System;

namespace KRPC.Service
{
    class ServiceException : Exception
    {
        public ServiceException (string message) : base (message)
        {
        }
    }
}
