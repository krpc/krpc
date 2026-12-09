using System;
using System.Collections.Generic;
using KRPC.Service;

namespace KRPC.Test.Service
{
    public interface ITestService
    {
        void ProcedureWithoutAttribute ();

        void ProcedureNoArgsNoReturn ();

        void ProcedureSingleArgNoReturn (string x);

        void ProcedureThreeArgsNoReturn (string x, int y, string z);

        string ProcedureNoArgsReturns ();

        string ProcedureSingleArgReturns (string x);

        string PropertyWithGetAndSet { get; set; }

        string PropertyWithGet { get; }

        string PropertyWithSet { set; }

        string NullableProperty { get; set; }

        string NullableByAttributeProperty { get; set; }

        TestService.TestClass CreateTestObject (string value);

        void DeleteTestObject (TestService.TestClass obj);

        TestService.TestClass EchoTestObject (TestService.TestClass obj);

        TestService.TestClass ReturnNullWhenNotAllowed ();

        string EchoNullableString (string x);

        int? EchoNullableInt (int? x);

        double? EchoNullableDouble (double? x);

        TestService.TestEnum? EchoNullableEnum (TestService.TestEnum? x);

        global::KRPC.Service.Event CreateEvent ();

        IList<string> EchoNullableList (IList<string> l);

        IList<int?> EchoListOfNullableInts (IList<int?> l);

        IList<TestService.TestClass> EchoListOfNullableObjects (IList<TestService.TestClass> l);

        IDictionary<string,TestService.TestClass> EchoDictionaryOfNullableObjects (
            IDictionary<string,TestService.TestClass> d);

        Tuple<int,TestService.TestClass> EchoTupleWithANullableObject (
            Tuple<int,TestService.TestClass> t);

        IList<IList<TestService.TestClass>> EchoNestedListOfNullableObjects (
            IList<IList<TestService.TestClass>> l);

        void ProcedureSingleOptionalArgNoReturn (string x);

        void ProcedureThreeOptionalArgsNoReturn (float x, string y, int z);

        void ProcedureOptionalNullArg (TestService.TestClass x);

        void ProcedureEnumArg (TestService.TestEnum x);

        TestService.TestEnum ProcedureEnumReturn ();

        Operation BlockingProcedureNoReturn (int n);

        Operation<int> BlockingProcedureReturns (int n, int sum);

        Operation<string> OperationProperty { get; }

        Operation SetOperationProperty (string text);

        IList<string> EchoList (IList<string> l);

        IDictionary<int,string> EchoDictionary (IDictionary<int,string> d);

        HashSet<int> EchoSet (HashSet<int> h);

        Tuple<int,bool> EchoTuple (Tuple<int,bool> t);

        IDictionary<int,IList<string>> EchoNestedCollection (IDictionary<int,IList<string>> c);

        Tuple<int,IList<string>> EchoNullableTupleOfAList (Tuple<int,IList<string>> t);

        IList<TestService.TestClass> EchoListOfObjects (IList<TestService.TestClass> l);

        Tuple<int,bool> TupleDefault (Tuple<int,bool> x);

        IList<int> ListDefault (IList<int> x);

        HashSet<int> SetDefault (HashSet<int> x);

        IDictionary<int,bool> DictionaryDefault (IDictionary<int,bool> x);

        TestService.TestStruct EchoStruct (TestService.TestStruct x);

        IList<TestService.TestStruct> EchoListOfStructs (IList<TestService.TestStruct> l);

        TestService.TestTreeStruct EchoTree (TestService.TestTreeStruct x);

        TestService.TestNestedStruct EchoNestedStruct (TestService.TestNestedStruct x);

        TestService.TestStruct StructDefault (TestService.TestStruct x);

        void ProcedureAvailableInInheritedGameScene();

        void ProcedureAvailableInSpecifiedGameScene();

        string PropertyAvailableInInheritedGameScene { get; }

        string PropertyAvailableInSpecifiedGameScene { get; }
    }
}
