using System.Collections.Generic;
using System.Linq;
using KRPC.Service;
using KRPC.UI;
using NUnit.Framework;

namespace KRPC.Test.UI
{
    [TestFixture]
    public class ProblemsModelTest
    {
        Configuration config;
        int saves;
        IList<ProblemCategory> problems;
        bool disabled;

        [SetUp]
        public void SetUp ()
        {
            config = new Configuration ();
            saves = 0;
            problems = new ProblemCategory [0];
            disabled = false;
        }

        ProblemsModel Model ()
        {
            return new ProblemsModel (config, () => saves++, "/logs/game.log", () => problems, () => disabled);
        }

        static ProblemCategory Category (string title, params string [] lines)
        {
            return new ProblemCategory (title, lines);
        }

        [Test]
        public void NoProblems ()
        {
            var model = Model ();
            Assert.IsFalse (model.Any);
            Assert.IsFalse (model.ShowAtStart);
            CollectionAssert.IsEmpty (model.Categories);
        }

        [Test]
        public void Categories ()
        {
            problems = new [] { Category ("Warnings", "A", "B"), Category ("Broken RPCs", "C") };
            var model = Model ();
            Assert.AreEqual ("More detail in /logs/game.log", model.LogText);
            Assert.AreEqual (new [] { "Warnings (2)", "Broken RPCs (1)" }, model.Categories.Select (x => x.Heading).ToArray ());
            var category = model.Categories [0];
            Assert.IsFalse (category.Expanded);
            Assert.AreEqual ("+ Warnings (2)", category.Label);
            category.Expanded = true;
            Assert.AreEqual ("- Warnings (2)", category.Label);
            Assert.AreEqual (new [] { "A", "B" }, category.Lines.ToArray ());
        }

        [Test]
        public void SingleCategoryStartsExpanded ()
        {
            problems = new [] { Category ("Warnings", "A") };
            Assert.IsTrue (Model ().Categories [0].Expanded);
        }

        [Test]
        public void CategoriesFollowTheProblems ()
        {
            problems = new [] { Category ("Warnings", "A") };
            var model = Model ();
            var first = model.Categories [0];
            Assert.AreSame (first, model.Categories [0]);
            problems = new [] { Category ("Warnings", "A"), Category ("Broken RPCs", "C") };
            Assert.AreEqual (2, model.Categories.Count);
        }

        [Test]
        public void HideUntilTheProblemsChange ()
        {
            problems = new [] { Category ("Warnings", "A") };
            var model = Model ();
            Assert.IsTrue (model.Any);
            Assert.IsTrue (model.CanHide);
            Assert.IsTrue (model.ShowAtStart);
            model.Hide ();
            Assert.AreEqual (1, saves);
            Assert.AreEqual (ServiceProblems.GetDigest (problems), config.HiddenProblems);
            Assert.IsFalse (Model ().ShowAtStart);
            problems = new [] { Category ("Warnings", "B") };
            Assert.IsTrue (Model ().ShowAtStart);
        }

        [Test]
        public void DisabledCannotBeHidden ()
        {
            problems = new [] { Category ("kRPC is disabled, as its services failed to load", "KRPC service could not be found") };
            disabled = true;
            config.HiddenProblems = ServiceProblems.GetDigest (problems);
            var model = Model ();
            Assert.IsFalse (model.CanHide);
            Assert.IsTrue (model.ShowAtStart);
            model.Hide ();
            Assert.AreEqual (0, saves);
        }

        [Test]
        public void DisabledWithNoSettings ()
        {
            problems = new [] { Category ("kRPC is disabled, as its services failed to load", "KRPC service could not be found") };
            disabled = true;
            var model = new ProblemsModel (null, null, "/logs/game.log", () => problems, () => disabled);
            Assert.IsFalse (model.CanHide);
            Assert.IsTrue (model.ShowAtStart);
            model.Hide ();
        }
    }
}
