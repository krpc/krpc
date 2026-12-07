using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.ExceptionServices;
using KRPC.Service.Attributes;
using KRPC.Utils;
using LinqExpression = System.Linq.Expressions.Expression;

namespace KRPC.Service.KRPC
{
    public partial class Expression
    {
        /// <summary>
        /// A call to an operation, whose value is that of the operation once it completes. A
        /// function that contains one is lowered to a state machine that waits for it.
        /// </summary>
        internal sealed class WaitExpression : LinqExpression
        {
            readonly System.Type type;

            public WaitExpression (LinqExpression operation, string procedure)
            {
                Operation = operation;
                type = operation.Type == typeof (Service.Operation)
                    ? typeof (void) : operation.Type.GetGenericArguments () [0];
                Procedure = procedure;
            }

            /// <summary>
            /// The expression that starts the operation.
            /// </summary>
            public LinqExpression Operation { get; private set; }

            /// <summary>
            /// The name of the procedure the operation comes from, for errors.
            /// </summary>
            public string Procedure { get; private set; }

            public override ExpressionType NodeType {
                get { return ExpressionType.Extension; }
            }

            public override System.Type Type {
                get { return type; }
            }

            protected override LinqExpression VisitChildren (ExpressionVisitor visitor)
            {
                var operation = visitor.Visit (Operation);
                return operation == Operation ? this : new WaitExpression (operation, Procedure);
            }
        }

        /// <summary>
        /// A statement that waits for the given number of ticks.
        /// </summary>
        /// <remarks>
        /// A paused update does not count. Throws an exception if the number of ticks is
        /// negative.
        /// </remarks>
        /// <param name="ticks">The number of ticks, an integer.</param>
        [KRPCMethod]
        public static Expression WaitTicks (Expression ticks)
        {
            var count = UnwrapNullable (ticks, "The number of ticks");
            CheckIsAnInt (count, "the number of ticks");
            return new Expression (new WaitExpression (
                LinqExpression.Call (TicksOperationMethod, count), "WaitTicks"));
        }

        /// <summary>
        /// A statement that waits until a condition holds.
        /// </summary>
        /// <remarks>
        /// The timeout is evaluated once, when the wait starts. Throws an exception if the
        /// condition has not held within the timeout.
        /// </remarks>
        /// <param name="condition">The boolean condition, evaluated at once and then in each
        /// update. It cannot itself wait.</param>
        /// <param name="timeoutTicks">The number of ticks to wait before failing, an integer,
        /// or 0 for no timeout.</param>
        [KRPCMethod]
        public static Expression WaitUntil (Expression condition, Expression timeoutTicks)
        {
            if (condition.Waits)
                throw new InvalidOperationException (
                    "The condition of WaitUntil cannot wait for an operation");
            var timeout = UnwrapNullable (timeoutTicks, "The timeout");
            CheckIsAnInt (timeout, "the timeout");
            var test = LinqExpression.Lambda<Func<bool>> (BooleanCondition (condition));
            return new Expression (new WaitExpression (
                LinqExpression.Call (UntilOperationMethod, test, timeout), "WaitUntil"));
        }

        static Operation TicksOperation (int ticks)
        {
            if (ticks < 0)
                throw new ArgumentOutOfRangeException ("The number of ticks to wait cannot be negative");
            return Operation.Of (Step.Ticks (ticks));
        }

        static Operation UntilOperation (Func<bool> condition, int timeoutTicks)
        {
            if (timeoutTicks < 0)
                throw new ArgumentOutOfRangeException ("The timeout cannot be negative");
            return Operation.Of (timeoutTicks == 0 ? Step.Until (condition) : Step.Until (
                condition, timeoutTicks, "Timed out after " + timeoutTicks + " ticks waiting for the condition"));
        }

        static readonly MethodInfo TicksOperationMethod = Helper (nameof (TicksOperation));
        static readonly MethodInfo UntilOperationMethod = Helper (nameof (UntilOperation));

        /// <summary>
        /// Whether the function waits for an operation, and so runs over several updates.
        /// </summary>
        internal bool Waits {
            get {
                if (!waits.HasValue)
                    waits = new WaitFinder ().Find (internalExpression);
                return waits.Value;
            }
        }

        bool? waits;

        /// <summary>
        /// Finds a wait, including inside nested functions.
        /// </summary>
        sealed class WaitFinder : BoundedVisitor
        {
            bool found;

            public bool Find (LinqExpression node)
            {
                Visit (node);
                return found;
            }

            public override LinqExpression Visit (LinqExpression node)
            {
                if (found || node == null)
                    return node;
                if (node is WaitExpression) {
                    found = true;
                    return node;
                }
                return base.Visit (node);
            }
        }

        /// <summary>
        /// The value a run of a function that waits ends with.
        /// </summary>
        sealed class FunctionResult
        {
            public FunctionResult (object value)
            {
                Value = value;
            }

            public object Value { get; private set; }
        }

        static object Done (object value)
        {
            return new FunctionResult (value);
        }

        static object EndWait (Operation operation, string procedure, bool hasValue, Exception failure)
        {
            operation.Dispose ();
            if (failure != null)
                Rethrow (failure);
            operation.CheckReturned (procedure, hasValue);
            return operation.Value;
        }

        static void Rethrow (Exception exception)
        {
            ExceptionDispatchInfo.Capture (exception).Throw ();
        }

        // Given to a step in place of a failure, to end the run through its finally blocks
        static readonly Exception Disposing = new Exception ("The run was disposed");

        // Run an operation's steps due in this update, keeping a failure for the step to throw
        static bool Advance (Operation operation, out Exception failure)
        {
            failure = null;
            try {
                return operation.Run ();
            } catch (Exception e) {
                failure = e;
                return true;
            }
        }

        static readonly MethodInfo DoneMethod = Helper (nameof (Done));
        static readonly MethodInfo CheckStartedMethod = typeof (Operation).GetMethod (
            nameof (Operation.CheckStarted), BindingFlags.Static | BindingFlags.NonPublic);
        static readonly MethodInfo EndWaitMethod = Helper (nameof (EndWait));
        static readonly MethodInfo RethrowMethod = Helper (nameof (Rethrow));

        // The function as a state machine: given its arguments, a step that runs it up to its
        // next wait, given the failure of the operation it waited for. Null for a function
        // that does not wait.
        Func<object[], Func<Exception, object>> start;

        /// <summary>
        /// The steps of a run of a function that waits, with the given arguments. Gives the
        /// function's value to <paramref name="result"/> once the run ends.
        /// </summary>
        internal IEnumerable<Step> Run (object[] arguments, Action<object> result)
        {
            Compile ();
            var step = start (arguments ?? NoArguments);
            Operation waiting = null;
            Exception failure = null;
            object value;
            try {
                while (true) {
                    waiting = null;
                    var next = step (failure);
                    waiting = next as Operation;
                    if (waiting == null) {
                        value = ((FunctionResult)next).Value;
                        break;
                    }
                    while (!Advance (waiting, out failure))
                        yield return Step.Next;
                }
            } finally {
                // A run disposed during a wait runs the function's pending finally blocks
                if (waiting != null) {
                    waiting.Dispose ();
                    step (Disposing);
                }
            }
            result (CheckResult (value));
        }

        /// <summary>
        /// Compile a function that waits, as a state machine.
        /// </summary>
        void CompileWaits ()
        {
            var lambda = internalExpression as LambdaExpression;
            var body = lambda == null ? internalExpression : lambda.Body;
            body = new InvokeInliner ().Visit (body);
            body = new SharedWaitCopier ().Copy (body);
            body = new ValuedLabelRewriter ().Visit (body);
            var lowering = new Lowering (body);
            var arguments = LinqExpression.Parameter (typeof (object[]), "arguments");
            var setup = Parameters.Zip (ArgumentReads (arguments), LinqExpression.Assign);
            var outer = LinqExpression.Block (
                lowering.Variables.Concat (Parameters),
                setup.Concat (new [] { lowering.Step }));
            start = LinqExpression.Lambda<Func<object[], Func<Exception, object>>> (outer, arguments).Compile ();
        }

        /// <summary>
        /// Replaces each call of a nested function that waits with the function's body, so
        /// that the waits are lowered with the rest of the function. Throws an exception for a
        /// nested function that waits and is passed as a value, as it runs within one call.
        /// </summary>
        sealed class InvokeInliner : ExpressionVisitor
        {
            protected override LinqExpression VisitLambda<T> (Expression<T> node)
            {
                if (new WaitFinder ().Find (node.Body))
                    throw new InvalidOperationException (
                        "A function cannot wait for an operation inside a nested function, such " +
                        "as one passed to a collection operation or a comprehension. Use a loop instead.");
                return node;
            }

            protected override LinqExpression VisitInvocation (InvocationExpression node)
            {
                var lambda = node.Expression as LambdaExpression;
                if (lambda == null || !new WaitFinder ().Find (lambda.Body))
                    return base.VisitInvocation (node);
                // A function called in several places gets its own variables and labels in each
                var copy = (LambdaExpression)ScopeCopier.Copy (lambda);
                var statements = copy.Parameters.Select (
                    (x, i) => (LinqExpression)LinqExpression.Assign (x, Visit (node.Arguments [i])));
                return LinqExpression.Block (
                    node.Type, copy.Parameters, statements.Concat (new [] { Visit (copy.Body) }));
            }
        }

        /// <summary>
        /// Copies each node that waits and appears more than once, so that each place it
        /// appears is lowered with its own variables and labels.
        /// </summary>
        sealed class SharedWaitCopier : ExpressionVisitor
        {
            readonly HashSet<LinqExpression> seen = new HashSet<LinqExpression> ();
            HashSet<LinqExpression> waiting;

            public LinqExpression Copy (LinqExpression node)
            {
                waiting = new WaitMarker ().Mark (node);
                return Visit (node);
            }

            public override LinqExpression Visit (LinqExpression node)
            {
                if (node == null || node is LambdaExpression)
                    return node;
                if (!seen.Add (node) && waiting.Contains (node))
                    node = ScopeCopier.Copy (node);
                return base.Visit (node);
            }
        }

        /// <summary>
        /// Copies an expression with new variables and labels in place of those it declares.
        /// </summary>
        sealed class ScopeCopier : ExpressionVisitor
        {
            readonly Dictionary<ParameterExpression, ParameterExpression> variables =
                new Dictionary<ParameterExpression, ParameterExpression> ();
            readonly Dictionary<LabelTarget, LabelTarget> labels =
                new Dictionary<LabelTarget, LabelTarget> ();
            readonly HashSet<LabelTarget> declared;

            ScopeCopier (HashSet<LabelTarget> declaredLabels)
            {
                declared = declaredLabels;
            }

            public static LinqExpression Copy (LinqExpression node)
            {
                var finder = new LabelFinder ();
                finder.Visit (node);
                return new ScopeCopier (finder.Declared).Visit (node);
            }

            // The labels an expression declares. A jump out of it keeps its target
            sealed class LabelFinder : ExpressionVisitor
            {
                public readonly HashSet<LabelTarget> Declared = new HashSet<LabelTarget> ();

                protected override LinqExpression VisitLabel (LabelExpression node)
                {
                    Declared.Add (node.Target);
                    return base.VisitLabel (node);
                }

                protected override LinqExpression VisitLoop (LoopExpression node)
                {
                    if (node.BreakLabel != null)
                        Declared.Add (node.BreakLabel);
                    if (node.ContinueLabel != null)
                        Declared.Add (node.ContinueLabel);
                    return base.VisitLoop (node);
                }
            }

            void Declare (IEnumerable<ParameterExpression> declared)
            {
                foreach (var variable in declared)
                    variables [variable] = LinqExpression.Variable (variable.Type, variable.Name);
            }

            protected override LinqExpression VisitLambda<T> (Expression<T> node)
            {
                Declare (node.Parameters);
                return base.VisitLambda (node);
            }

            protected override LinqExpression VisitBlock (BlockExpression node)
            {
                Declare (node.Variables);
                return base.VisitBlock (node);
            }

            protected override CatchBlock VisitCatchBlock (CatchBlock node)
            {
                if (node.Variable != null)
                    Declare (new [] { node.Variable });
                return base.VisitCatchBlock (node);
            }

            protected override LinqExpression VisitParameter (ParameterExpression node)
            {
                ParameterExpression copy;
                return variables.TryGetValue (node, out copy) ? copy : node;
            }

            protected override LabelTarget VisitLabelTarget (LabelTarget node)
            {
                if (node == null || !declared.Contains (node))
                    return node;
                return labels.GetOrAdd (node, x => LinqExpression.Label (x.Type, x.Name));
            }
        }

        /// <summary>
        /// Replaces each label that carries a value with a variable for the value and a label
        /// with none, so that the label can stand among the statements of a state machine.
        /// </summary>
        sealed class ValuedLabelRewriter : ExpressionVisitor
        {
            readonly Dictionary<LabelTarget, KeyValuePair<ParameterExpression, LabelTarget>> labels =
                new Dictionary<LabelTarget, KeyValuePair<ParameterExpression, LabelTarget>> ();

            KeyValuePair<ParameterExpression, LabelTarget> Replacement (LabelTarget target)
            {
                return labels.GetOrAdd (target, x => new KeyValuePair<ParameterExpression, LabelTarget> (
                    LinqExpression.Variable (x.Type, "labelValue"), LinqExpression.Label (x.Name)));
            }

            protected override LinqExpression VisitLambda<T> (Expression<T> node)
            {
                return node;
            }

            protected override LinqExpression VisitGoto (GotoExpression node)
            {
                if (node.Target.Type == typeof (void))
                    return base.VisitGoto (node);
                var replacement = Replacement (node.Target);
                return LinqExpression.Block (
                    node.Type,
                    new LinqExpression [] {
                        LinqExpression.Assign (replacement.Key, Visit (node.Value)),
                        LinqExpression.MakeGoto (node.Kind, replacement.Value, null, node.Type) });
            }

            protected override LinqExpression VisitLabel (LabelExpression node)
            {
                if (node.Target.Type == typeof (void))
                    return base.VisitLabel (node);
                var replacement = Replacement (node.Target);
                var fallThrough = node.DefaultValue == null
                    ? (LinqExpression)LinqExpression.Default (node.Type) : Visit (node.DefaultValue);
                return LinqExpression.Block (
                    new [] { replacement.Key },
                    LinqExpression.Assign (replacement.Key, fallThrough),
                    LinqExpression.Label (replacement.Value),
                    replacement.Key);
            }
        }

        /// <summary>
        /// Lowers the body of a function that waits to a state machine, as the C# compiler
        /// lowers an iterator. Each statement that contains a wait is flattened into labels and
        /// jumps among the top level statements. The operands evaluated before a wait are kept
        /// in variables. A wait stores the operation, sets the state, and returns the operation.
        /// The step dispatches on the state to the label after the wait.
        /// </summary>
        /// <remarks>
        /// The step is a closure over the function's variables, so the compiler keeps them
        /// between steps. Only statements and operands that contain a wait are flattened.
        /// </remarks>
        sealed class Lowering
        {
            readonly HashSet<LinqExpression> waiting;
            readonly List<ParameterExpression> variables = new List<ParameterExpression> ();
            readonly ParameterExpression state = LinqExpression.Variable (typeof (int), "state");
            readonly ParameterExpression pending = LinqExpression.Variable (typeof (Operation), "pending");
            readonly ParameterExpression failure = LinqExpression.Parameter (typeof (Exception), "failure");
            readonly LabelTarget exit = LinqExpression.Label (typeof (object), "exit");
            // The statements and resume points of the region being lowered: the function, or
            // the body of a try statement, which is entered through its own dispatch
            List<LinqExpression> statements = new List<LinqExpression> ();
            List<KeyValuePair<int, LabelTarget>> resumes = new List<KeyValuePair<int, LabelTarget>> ();
            int resumeCount;

            public Lowering (LinqExpression body)
            {
                waiting = new WaitMarker ().Mark (body);
                variables.Add (state);
                variables.Add (pending);
                LinqExpression value;
                if (body.Type == typeof (void)) {
                    Statement (body);
                    value = LinqExpression.Constant (null);
                } else {
                    value = Convert (Value (body), typeof (object));
                }
                statements.Add (LinqExpression.Return (exit, LinqExpression.Call (DoneMethod, value)));
                Step = LinqExpression.Lambda<Func<Exception, object>> (LinqExpression.Block (
                    new [] { Dispatch (resumes) }.Concat (statements)
                        .Concat (new [] { LinqExpression.Label (exit, LinqExpression.Constant (null)) })),
                    failure);
            }

            // Jump to the resume point of the state
            LinqExpression Dispatch (IList<KeyValuePair<int, LabelTarget>> points)
            {
                if (points.Count == 0)
                    return LinqExpression.Empty ();
                return LinqExpression.Switch (typeof (void), state, null, null, points.Select (
                    x => LinqExpression.SwitchCase (LinqExpression.Goto (x.Value), LinqExpression.Constant (x.Key))));
            }

            /// <summary>
            /// The variables of the state machine, which the step closes over.
            /// </summary>
            public IList<ParameterExpression> Variables {
                get { return variables; }
            }

            /// <summary>
            /// The step, which runs the function up to its next wait, and returns the
            /// operation it waits for, or the function's result.
            /// </summary>
            public LinqExpression Step { get; private set; }

            bool Waits (LinqExpression node)
            {
                return node != null && waiting.Contains (node);
            }

            // The variables the lowering adds, each assigned once per evaluation of its node
            readonly HashSet<ParameterExpression> temporaries = new HashSet<ParameterExpression> ();

            ParameterExpression Temporary (System.Type type)
            {
                var variable = LinqExpression.Variable (type, "spilled");
                variables.Add (variable);
                temporaries.Add (variable);
                return variable;
            }

            // Lower a node whose value is discarded
            void Statement (LinqExpression node)
            {
                if (!Waits (node)) {
                    statements.Add (node);
                    return;
                }
                switch (node.NodeType) {
                case ExpressionType.Block:
                    var block = (BlockExpression)node;
                    variables.AddRange (block.Variables);
                    foreach (var statement in block.Expressions)
                        Statement (statement);
                    return;
                case ExpressionType.Conditional:
                    var conditional = (ConditionalExpression)node;
                    Branch (Value (conditional.Test),
                        () => Statement (conditional.IfTrue), () => Statement (conditional.IfFalse));
                    return;
                case ExpressionType.Loop:
                    var loop = (LoopExpression)node;
                    var top = loop.ContinueLabel ?? LinqExpression.Label ();
                    statements.Add (LinqExpression.Label (top));
                    Statement (loop.Body);
                    statements.Add (LinqExpression.Goto (top));
                    if (loop.BreakLabel != null)
                        statements.Add (LinqExpression.Label (loop.BreakLabel));
                    return;
                case ExpressionType.Try:
                    Try ((TryExpression)node);
                    return;
                default:
                    statements.Add (Value (node));
                    return;
                }
            }

            // Lower a node, keeping its value. Returns an expression that gives the value,
            // and contains no wait
            LinqExpression Value (LinqExpression node)
            {
                if (!Waits (node))
                    return node;
                var wait = node as WaitExpression;
                if (wait != null)
                    return Wait (wait);
                switch (node.NodeType) {
                case ExpressionType.Block:
                    var block = (BlockExpression)node;
                    variables.AddRange (block.Variables);
                    var count = block.Expressions.Count;
                    for (int i = 0; i < count - 1; i++)
                        Statement (block.Expressions [i]);
                    if (block.Type == typeof (void)) {
                        Statement (block.Result);
                        return LinqExpression.Empty ();
                    }
                    return Convert (Value (block.Result), block.Type);
                case ExpressionType.Conditional:
                    var conditional = (ConditionalExpression)node;
                    if (conditional.Type == typeof (void)) {
                        Statement (conditional);
                        return LinqExpression.Empty ();
                    }
                    var chosen = Temporary (conditional.Type);
                    Branch (Value (conditional.Test),
                        () => AssignTo (chosen, conditional.IfTrue), () => AssignTo (chosen, conditional.IfFalse));
                    return chosen;
                case ExpressionType.AndAlso:
                case ExpressionType.OrElse:
                    return ShortCircuit ((BinaryExpression)node);
                // Loops and tries have no value
                case ExpressionType.Loop:
                case ExpressionType.Try:
                    Statement (node);
                    return LinqExpression.Empty ();
                }
                return Operands (node);
            }

            // A value converted to the type of the node it stands for
            static LinqExpression Convert (LinqExpression value, System.Type type)
            {
                return value.Type == type ? value : LinqExpression.Convert (value, type);
            }

            void AssignTo (ParameterExpression variable, LinqExpression node)
            {
                statements.Add (LinqExpression.Assign (variable, Convert (Value (node), variable.Type)));
            }

            void Branch (LinqExpression test, Action ifTrue, Action ifFalse)
            {
                var otherwise = LinqExpression.Label ();
                var end = LinqExpression.Label ();
                statements.Add (LinqExpression.IfThen (LinqExpression.Not (test), LinqExpression.Goto (otherwise)));
                ifTrue ();
                statements.Add (LinqExpression.Goto (end));
                statements.Add (LinqExpression.Label (otherwise));
                ifFalse ();
                statements.Add (LinqExpression.Label (end));
            }

            // The state is not 0 while the function waits, so a finally block is skipped. A
            // disposed run resumes with the state 0, and leaves through each finally block
            LinqExpression Wait (WaitExpression wait)
            {
                var operation = Value (wait.Operation);
                var procedure = LinqExpression.Constant (wait.Procedure);
                var resume = LinqExpression.Label ();
                var number = ++resumeCount;
                statements.Add (LinqExpression.Assign (pending, LinqExpression.Call (
                    CheckStartedMethod, Convert (operation, typeof (Operation)), procedure)));
                statements.Add (LinqExpression.Assign (state, LinqExpression.Constant (number)));
                statements.Add (LinqExpression.Return (exit, pending));
                statements.Add (LinqExpression.Label (resume));
                resumes.Add (new KeyValuePair<int, LabelTarget> (number, resume));
                statements.Add (LinqExpression.Assign (state, LinqExpression.Constant (0)));
                statements.Add (LinqExpression.IfThen (
                    LinqExpression.ReferenceEqual (failure, LinqExpression.Constant (Disposing)),
                    LinqExpression.Return (exit, LinqExpression.Constant (null))));
                var hasValue = wait.Type != typeof (void);
                var end = LinqExpression.Call (
                    EndWaitMethod, pending, procedure, LinqExpression.Constant (hasValue), failure);
                if (!hasValue) {
                    statements.Add (end);
                    return LinqExpression.Empty ();
                }
                var value = Temporary (wait.Type);
                statements.Add (LinqExpression.Assign (value, Convert (end, wait.Type)));
                return value;
            }

            // A try statement that waits in its body is entered through a dispatch of its own,
            // as a jump cannot enter a try body. A handler that waits runs after the try, from
            // the exception the try keeps
            void Try (TryExpression node)
            {
                if (Waits (node.Finally))
                    throw new InvalidOperationException (
                        "A function cannot wait for an operation inside a finally block");
                // The Expression API builds a try with handlers or a finally, and no fault or filter
                if (node.Fault != null || node.Handlers.Any (x => x.Filter != null) ||
                    (node.Handlers.Count > 0 && node.Finally != null))
                    throw Unsupported (node);
                ParameterExpression which = null;
                if (node.Handlers.Any (x => Waits (x.Body))) {
                    which = Temporary (typeof (int));
                    statements.Add (LinqExpression.Assign (which, LinqExpression.Constant (0)));
                }
                var entry = LinqExpression.Label ();
                statements.Add (LinqExpression.Label (entry));
                var outerStatements = statements;
                var outerResumes = resumes;
                statements = new List<LinqExpression> ();
                resumes = new List<KeyValuePair<int, LabelTarget>> ();
                Statement (node.Body);
                var body = LinqExpression.Block (typeof (void), new [] { Dispatch (resumes) }.Concat (statements));
                foreach (var point in resumes)
                    outerResumes.Add (new KeyValuePair<int, LabelTarget> (point.Key, entry));
                statements = outerStatements;
                resumes = outerResumes;
                // A handler that waits keeps the exception, and runs after the try
                var handlers = new List<CatchBlock> ();
                var moved = new List<KeyValuePair<LinqExpression, ParameterExpression>> ();
                foreach (var handler in node.Handlers) {
                    if (!Waits (handler.Body)) {
                        handlers.Add (handler);
                        continue;
                    }
                    var kept = handler.Variable ?? LinqExpression.Variable (handler.Test, "caught");
                    variables.Add (kept);
                    moved.Add (new KeyValuePair<LinqExpression, ParameterExpression> (handler.Body, kept));
                    var exception = LinqExpression.Parameter (handler.Test, "exception");
                    handlers.Add (LinqExpression.Catch (exception, LinqExpression.Block (
                        typeof (void),
                        LinqExpression.Assign (kept, exception),
                        LinqExpression.Assign (which, LinqExpression.Constant (moved.Count)))));
                }
                LinqExpression finalizer = null;
                if (node.Finally != null)
                    finalizer = LinqExpression.IfThen (
                        LinqExpression.Equal (state, LinqExpression.Constant (0)), node.Finally);
                statements.Add (LinqExpression.MakeTry (typeof (void), body, finalizer, null, handlers));
                for (int i = 0; i < moved.Count; i++) {
                    var skip = LinqExpression.Label ();
                    statements.Add (LinqExpression.IfThen (
                        LinqExpression.NotEqual (which, LinqExpression.Constant (i + 1)), LinqExpression.Goto (skip)));
                    var handlerBody = new RethrowReplacer (moved [i].Value).Visit (moved [i].Key);
                    waiting.UnionWith (new WaitMarker ().Mark (handlerBody));
                    Statement (handlerBody);
                    statements.Add (LinqExpression.Label (skip));
                }
            }

            // The right operand is evaluated only when the left one does not decide the value
            LinqExpression ShortCircuit (BinaryExpression node)
            {
                if (node.Method != null || node.Type != typeof (bool))
                    throw Unsupported (node);
                var value = Temporary (typeof (bool));
                var end = LinqExpression.Label ();
                AssignTo (value, node.Left);
                LinqExpression decided = node.NodeType == ExpressionType.AndAlso
                    ? LinqExpression.Not (value) : (LinqExpression)value;
                statements.Add (LinqExpression.IfThen (decided, LinqExpression.Goto (end)));
                AssignTo (value, node.Right);
                statements.Add (LinqExpression.Label (end));
                return value;
            }

            // A value kept in a variable, so that a wait after it does not change it
            LinqExpression Spill (LinqExpression value)
            {
                if (value is ConstantExpression || value is DefaultExpression ||
                    (value is ParameterExpression && temporaries.Contains ((ParameterExpression)value)))
                    return value;
                if (value.Type == typeof (void)) {
                    statements.Add (value);
                    return LinqExpression.Empty ();
                }
                var variable = Temporary (value.Type);
                statements.Add (LinqExpression.Assign (variable, value));
                return variable;
            }

            // Lower the operands of a node in order, keeping each one before the last wait
            IList<LinqExpression> Operands (IList<LinqExpression> operands)
            {
                var last = -1;
                for (int i = 0; i < operands.Count; i++) {
                    if (Waits (operands [i]))
                        last = i;
                }
                var lowered = new LinqExpression [operands.Count];
                for (int i = 0; i < operands.Count; i++) {
                    if (operands [i] == null || i > last)
                        lowered [i] = operands [i];
                    else if (i < last)
                        lowered [i] = Spill (Value (operands [i]));
                    else
                        lowered [i] = Value (operands [i]);
                }
                return lowered;
            }

            LinqExpression Operands (LinqExpression node)
            {
                IList<LinqExpression> operands;
                switch (node) {
                case UnaryExpression unary:
                    return unary.Update (Value (unary.Operand));
                case BinaryExpression binary:
                    if (binary.NodeType == ExpressionType.Assign)
                        return Assignment (binary);
                    operands = Operands (new [] { binary.Left, binary.Right });
                    return binary.Update (operands [0], binary.Conversion, operands [1]);
                case MethodCallExpression call:
                    operands = Operands (new [] { call.Object }.Concat (call.Arguments).ToList ());
                    return call.Update (operands [0], operands.Skip (1));
                case InvocationExpression invocation:
                    operands = Operands (new [] { invocation.Expression }.Concat (invocation.Arguments).ToList ());
                    return invocation.Update (operands [0], operands.Skip (1));
                case NewExpression construction:
                    return construction.Update (Operands (construction.Arguments));
                case NewArrayExpression array:
                    return array.Update (Operands (array.Expressions));
                case IndexExpression index:
                    operands = Operands (new [] { index.Object }.Concat (index.Arguments).ToList ());
                    return index.Update (operands [0], operands.Skip (1));
                case MemberExpression member:
                    return member.Update (Value (member.Expression));
                case TypeBinaryExpression typeBinary:
                    return typeBinary.Update (Value (typeBinary.Expression));
                case MemberInitExpression memberInit:
                    return MemberInit (memberInit);
                }
                throw Unsupported (node);
            }

            // The object and arguments of the target are evaluated before the value, and the
            // target stays a variable, field or element to assign to
            LinqExpression Assignment (BinaryExpression node)
            {
                IList<LinqExpression> operands;
                switch (node.Left) {
                case MemberExpression member when member.Expression != null:
                    operands = Operands (new [] { member.Expression, node.Right });
                    return node.Update (member.Update (operands [0]), node.Conversion, operands [1]);
                case IndexExpression index:
                    operands = Operands (new [] { index.Object }.Concat (index.Arguments)
                        .Concat (new [] { node.Right }).ToList ());
                    return node.Update (
                        index.Update (operands [0], operands.Skip (1).Take (index.Arguments.Count)),
                        node.Conversion, operands.Last ());
                }
                return node.Update (node.Left, node.Conversion, Value (node.Right));
            }

            LinqExpression MemberInit (MemberInitExpression node)
            {
                // The Expression API binds each field with an assignment
                var assignments = node.Bindings.Cast<MemberAssignment> ().ToList ();
                var operands = Operands (node.NewExpression.Arguments
                    .Concat (assignments.Select (x => x.Expression)).ToList ());
                var count = node.NewExpression.Arguments.Count;
                var construction = node.NewExpression.Update (operands.Take (count));
                return node.Update (construction, assignments.Select (
                    (x, i) => (MemberBinding)x.Update (operands [count + i])));
            }

            static NotSupportedException Unsupported (LinqExpression node)
            {
                return new NotSupportedException (
                    "A function cannot wait for an operation inside a " + node.NodeType + " node");
            }
        }

        /// <summary>
        /// Replaces a rethrow in a handler with a throw of the exception it caught, for a
        /// handler that runs after its try statement.
        /// </summary>
        sealed class RethrowReplacer : ExpressionVisitor
        {
            readonly ParameterExpression caught;

            public RethrowReplacer (ParameterExpression exception)
            {
                caught = exception;
            }

            protected override LinqExpression VisitUnary (UnaryExpression node)
            {
                if (node.NodeType != ExpressionType.Throw || node.Operand != null)
                    return base.VisitUnary (node);
                var rethrow = LinqExpression.Call (RethrowMethod, caught);
                return node.Type == typeof (void)
                    ? (LinqExpression)rethrow
                    : LinqExpression.Block (rethrow, LinqExpression.Default (node.Type));
            }

            // A rethrow in a nested handler rethrows that handler's exception
            protected override CatchBlock VisitCatchBlock (CatchBlock node)
            {
                return node;
            }

            protected override LinqExpression VisitLambda<T> (Expression<T> node)
            {
                return node;
            }
        }

        /// <summary>
        /// Finds the nodes that contain a wait, outside nested functions.
        /// </summary>
        sealed class WaitMarker : ExpressionVisitor
        {
            readonly HashSet<LinqExpression> marked = new HashSet<LinqExpression> ();
            int found;

            public HashSet<LinqExpression> Mark (LinqExpression body)
            {
                Visit (body);
                return marked;
            }

            public override LinqExpression Visit (LinqExpression node)
            {
                if (node == null || node is LambdaExpression)
                    return node;
                var before = found;
                base.Visit (node);
                if (node is WaitExpression || found > before) {
                    marked.Add (node);
                    found++;
                }
                return node;
            }
        }
    }
}
