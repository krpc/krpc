using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Service;
using KRPC.Service.Scanner;
using NUnit.Framework;

namespace KRPC.Test.Service
{
    [TestFixture]
    public class ServiceProblemsTest
    {
        static readonly string [] none = new string [0];
        static readonly ScanError [] noErrors = new ScanError [0];
        static readonly ProblemCategory [] noCategories = new ProblemCategory [0];

        [Test]
        public void None ()
        {
            var categories = ServiceProblems.GetCategories (null, noErrors, none, none, noCategories);
            CollectionAssert.IsEmpty (categories);
            Assert.IsNull (ServiceProblems.GetDigest (categories));
        }

        [Test]
        public void Grouped ()
        {
            var categories = ServiceProblems.GetCategories (
                null,
                new [] {
                    new ScanError ("B", null, "Procedure B.Foo has id 0"),
                    new ScanError (null, null, "Services C, c share a name, compared case-insensitively"),
                    new ScanError ("A", "Vessel", "Extension member clashes"),
                    new ScanError ("B", null, "Members B.X, B.x share the name X, compared case-insensitively")
                },
                new [] { "Ignoring the extension members of Foo, as the class is not public" },
                new [] { "Wind: not installed", "Kerbal Alarm Clock: type KACWrapper is not available" },
                new [] { new ProblemCategory ("Broken by KSP 1.11.2", new [] { "SpaceCenter.Vessel.Name" }), new ProblemCategory ("Empty", none) });
            Assert.AreEqual (new [] {
                "Disabled members of A", "Disabled members of B", "Other errors", "Warnings", "Disabled mod support", "Broken by KSP 1.11.2"
            }, categories.Select (x => x.Title).ToArray ());
            Assert.AreEqual (new [] { "class Vessel: Extension member clashes" }, categories [0].Lines.ToArray ());
            Assert.AreEqual (new [] {
                "Members B.X, B.x share the name X, compared case-insensitively", "Procedure B.Foo has id 0"
            }, categories [1].Lines.ToArray ());
            Assert.AreEqual (new [] {
                "Kerbal Alarm Clock: type KACWrapper is not available", "Wind: not installed"
            }, categories [4].Lines.ToArray ());
        }

        [Test]
        public void Failure ()
        {
            var categories = ServiceProblems.GetCategories (new InvalidOperationException ("KRPC service could not be found"), noErrors, none, none, noCategories);
            Assert.AreEqual (1, categories.Count);
            Assert.AreEqual ("kRPC is disabled, as its services failed to load", categories [0].Title);
            Assert.AreEqual (new [] { "KRPC service could not be found" }, categories [0].Lines.ToArray ());
        }

        [Test]
        public void DigestChangesWithTheProblems ()
        {
            var first = ServiceProblems.GetDigest (ServiceProblems.GetCategories (null, new [] { new ScanError ("A", null, "X") }, none, none, noCategories));
            var same = ServiceProblems.GetDigest (ServiceProblems.GetCategories (null, new [] { new ScanError ("A", null, "X") }, none, none, noCategories));
            var other = ServiceProblems.GetDigest (ServiceProblems.GetCategories (null, new [] { new ScanError ("A", null, "Y") }, none, none, noCategories));
            Assert.AreEqual (64, first.Length);
            Assert.AreEqual (first, same);
            Assert.AreNotEqual (first, other);
        }

        static readonly KeyValuePair<string, string> [] noneBroken = new KeyValuePair<string, string> [0];

        [Test]
        public void GameAsBuilt ()
        {
            Assert.IsNull (ServiceProblems.GetVersionCategory ("KSP", "1.12.5", "1.12.5"));
        }

        [Test]
        public void GameVersionNotKnown ()
        {
            Assert.IsNull (ServiceProblems.GetVersionCategory ("KSP", null, "1.12.5"));
            Assert.IsNull (ServiceProblems.GetVersionCategory ("KSP", "1.12.5", null));
        }

        [Test]
        public void GameVersionOtherThanBuilt ()
        {
            var category = ServiceProblems.GetVersionCategory ("KSA", "2026.11.16.5901", "2026.11.20.5949");
            Assert.AreEqual ("Untested game version", category.Title);
            Assert.AreEqual (new [] { "kRPC was built for KSA 2026.11.20.5949, and this is KSA 2026.11.16.5901" }, category.Lines.ToArray ());
        }

        [Test]
        public void NoBrokenRPCs ()
        {
            Assert.IsNull (ServiceProblems.GetBrokenCategory (noneBroken, noneBroken));
        }

        [Test]
        public void BrokenRPCs ()
        {
            var category = ServiceProblems.GetBrokenCategory (new [] {
                new KeyValuePair<string, string> ("KSA.Vehicle.Name", "missing member KSA.Vehicle.get_Id")
            }, new [] {
                new KeyValuePair<string, string> ("KRPC.GameStateLoads", "Universe.DeserializeSave"),
                new KeyValuePair<string, string> ("KSA.Vehicle.Name", "X")
            });
            Assert.AreEqual ("Broken RPCs", category.Title);
            Assert.AreEqual (new [] {
                "KRPC.GameStateLoads: needs the patch of Universe.DeserializeSave",
                "KSA.Vehicle.Name: missing member KSA.Vehicle.get_Id"
            }, category.Lines.ToArray ());
        }

        [Test]
        public void NoUnusableGameCode ()
        {
            Assert.IsNull (ServiceProblems.GetUnusableCodeCategory (noneBroken));
        }

        [Test]
        public void UnusableGameCode ()
        {
            var category = ServiceProblems.GetUnusableCodeCategory (new [] {
                new KeyValuePair<string, string> ("Universe.ExecuteNextVehicleSolvers", "the server updates after each frame instead")
            });
            Assert.AreEqual ("Game code kRPC cannot use", category.Title);
            Assert.AreEqual (new [] {
                "Universe.ExecuteNextVehicleSolvers: the server updates after each frame instead"
            }, category.Lines.ToArray ());
        }
    }
}
