using System;
using Google.Protobuf;
using KRPC.Service.Messages;
using KRPC.Service.Scanner;

namespace KRPC.Service
{
    sealed class ProcedureCallStream : Stream
    {
        readonly ProcedureCallContinuation call;

        public ProcedureCallStream (ProcedureCall call)
        {
            var services = Services.Instance;
            var procedure = services.GetProcedureSignature (call);
            if (!procedure.Streamable)
                throw new KRPC.InvalidOperationException (
                    procedure.FullyQualifiedName + " " + procedure.StreamRefusal + ".");
            // Decoded to check them when the stream is added
            services.CheckArguments (procedure, call.Arguments);
            this.call = new ProcedureCallContinuation (call);
        }

        public override void UpdateInternal() {
            var result = StreamResult.Result;
            bool wasSet = result.HasValue;
            object oldValue = result.Value;
            var oldSpec = result.Spec;
            var oldEncodedValue = result.EncodedValue;

            // A run of an operation leaves the result unchanged until it completes
            if (!call.RunInto (result))
                return;
            // A held stream keeps its last value
            if (result.HasError && Services.IsHeld (result.Error)) {
                Restore (wasSet, oldValue, oldSpec, oldEncodedValue);
                return;
            }

            if (!result.HasValue) {
                if (result.HasError)
                    Changed = true;
                else
                    RanWithNoValue ();
                return;
            }
            // An encoding error, such as a null element in a list of objects, fails only this
            // stream. The update sends this encoding.
            ByteString encoded;
            try {
                encoded = Encode (result);
            } catch (ServiceException e) {
                SetError (e);
                return;
            }
            Changed |= !wasSet || !Equals (encoded, oldEncodedValue);
        }

        protected override bool Running {
            get { return call.Running; }
        }

        public override void Removed ()
        {
            call.Dispose ();
        }

        void Restore (bool wasSet, object value, TypeSpec spec, ByteString encodedValue)
        {
            var result = StreamResult.Result;
            result.Reset ();
            if (!wasSet)
                return;
            result.Spec = spec;
            result.Value = value;
            result.EncodedValue = encodedValue;
        }
    }
}
