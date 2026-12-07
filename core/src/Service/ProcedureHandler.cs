using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using KRPC.Service.Attributes;

namespace KRPC.Service
{
    /// <summary>
    /// Invokes the method that implements an RPC: a static method, or a class method on the
    /// instance a call passes. An extension member is a static method taking the instance as
    /// its first argument.
    /// </summary>
    sealed class ProcedureHandler
    {
        readonly Func<object, object[], object> invoker;
        readonly ProcedureParameter[] parameters;

        /// <summary>
        /// Create a handler for a method. A class method takes the type of its instance in
        /// <paramref name="instanceType"/>, and an extension member sets
        /// <paramref name="isExtension"/>.
        /// </summary>
        public ProcedureHandler (
            MethodInfo methodInfo, bool returnIsNullable, IEnumerable<IList<Position>> returnNullablePaths = null,
            Type instanceType = null, bool isExtension = false)
        {
            Method = methodInfo;
            HasInstance = instanceType != null;
            IsExtension = isExtension;
            invoker = BuildInvoker (instanceType, methodInfo);
            var parameterList = methodInfo.GetParameters ().Select (x => new ProcedureParameter (x)).ToList ();
            // Clients expect the instance parameter of a class member to be named "this"
            if (HasInstance)
                parameterList.Insert (0, new ProcedureParameter (instanceType, "this"));
            else if (isExtension)
                parameterList [0] = new ProcedureParameter (parameterList [0].Type, "this");
            parameters = parameterList.ToArray ();
            ReturnIsNullable = returnIsNullable;
            ReturnNullablePaths = returnNullablePaths ?? new List<IList<Position>> ();
        }

        /// <summary>
        /// Whether the RPC is a class method, invoked on an instance.
        /// </summary>
        public bool HasInstance { get; private set; }

        /// <summary>
        /// Whether the RPC is an extension member, which takes its instance as its first argument.
        /// </summary>
        public bool IsExtension { get; private set; }

        /// <summary>
        /// The method that implements the RPC, which a compiled server side function
        /// calls with typed arguments.
        /// </summary>
        public MethodInfo Method { get; private set; }

        /// <summary>
        /// Invoke the RPC with the given arguments, on the given instance for a class method.
        /// </summary>
        public object Invoke (object instance, object[] arguments)
        {
            return invoker (instance, arguments);
        }

        /// <summary>
        /// The parameters of the RPC, starting with the instance for a class method.
        /// </summary>
        public IEnumerable<ProcedureParameter> Parameters {
            get { return parameters; }
        }

        /// <summary>
        /// Whether the method could return null.
        /// </summary>
        public bool ReturnIsNullable { get; private set; }

        /// <summary>
        /// The nullable positions inside the return type, each named by a path.
        /// </summary>
        public IEnumerable<IList<Position>> ReturnNullablePaths { get; private set; }

        /// <summary>
        /// Make the last parameter the value of a property setter: name it "value", and give it
        /// the nullability the property declares, as a synthesized value parameter cannot carry
        /// [KRPCNullable] itself. A KRPCPropertySetter method names its parameter freely.
        /// </summary>
        public void SetValueParameter (bool nullable, IEnumerable<IList<Position>> nullablePaths)
        {
            var last = parameters.Length - 1;
            parameters [last] = new ProcedureParameter (parameters [last].Type, "value") {
                Nullable = nullable,
                NullablePaths = nullablePaths
            };
        }

        static Func<object, object[], object> BuildInvoker (Type instanceType, MethodInfo method)
        {
            var instanceParam = Expression.Parameter (typeof(object), "instance");
            var argsParam = Expression.Parameter (typeof(object[]), "args");
            var methodParams = method.GetParameters ();
            var argExprs = new Expression [methodParams.Length];
            for (int i = 0; i < methodParams.Length; i++)
                argExprs [i] = Expression.Convert (
                    Expression.ArrayIndex (argsParam, Expression.Constant (i)),
                    methodParams [i].ParameterType);
            Expression call = instanceType != null
                ? Expression.Call (Expression.Convert (instanceParam, instanceType), method, argExprs)
                : Expression.Call (method, argExprs);
            Expression body = method.ReturnType == typeof(void)
                ? (Expression)Expression.Block (call, Expression.Constant (null, typeof(object)))
                : Expression.Convert (call, typeof(object));
            return Expression.Lambda<Func<object, object[], object>> (body, instanceParam, argsParam).Compile ();
        }
    }
}
