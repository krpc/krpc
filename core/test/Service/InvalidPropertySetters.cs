using KRPC.Service;
using KRPC.Service.Attributes;

namespace KRPC.Test.Service
{
    // Properties for the KRPCPropertySetter checks. The class is not a KRPCClass, so that the
    // scan of the test assembly skips it.
    public class InvalidPropertySetters
    {
        [KRPCProperty]
        public int Valid {
            get { return 0; }
        }

        [KRPCPropertySetter (nameof (Valid))]
        public Operation SetValid (int x)
        {
            return Operation.Of ();
        }

        [KRPCProperty]
        public int WithBoth { get; set; }

        [KRPCPropertySetter (nameof (WithBoth))]
        public Operation SetWithBoth (int value)
        {
            return Operation.Of ();
        }

        [KRPCProperty]
        public int WithTwo {
            get { return 0; }
        }

        [KRPCPropertySetter (nameof (WithTwo))]
        public Operation SetWithTwo (int value)
        {
            return Operation.Of ();
        }

        [KRPCPropertySetter (nameof (WithTwo))]
        public Operation SetWithTwoAgain (int value)
        {
            return Operation.Of ();
        }

        [KRPCProperty]
        public int WithAWrongType {
            get { return 0; }
        }

        [KRPCPropertySetter (nameof (WithAWrongType))]
        public Operation SetWithAWrongType (string value)
        {
            return Operation.Of ();
        }

        [KRPCProperty]
        public int ReturningNothing {
            get { return 0; }
        }

        [KRPCPropertySetter (nameof (ReturningNothing))]
        public void SetReturningNothing (int value)
        {
        }

        [KRPCProperty]
        public int WithAStaticSetter {
            get { return 0; }
        }

        [KRPCPropertySetter (nameof (WithAStaticSetter))]
        public static Operation SetWithAStaticSetter (int value)
        {
            return Operation.Of ();
        }

        [KRPCProperty]
        public Operation<int> OperationGetter {
            get { return null; }
        }

        [KRPCPropertySetter (nameof (OperationGetter))]
        public Operation SetOperationGetter (int value)
        {
            return Operation.Of ();
        }

        [KRPCProperty]
        public Operation<int> OperationGetterWithASetAccessor { get; set; }
    }
}
