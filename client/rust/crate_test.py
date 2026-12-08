"""Checks the assembled crate: its manifest, and that each module it declares has a file."""

import re
import sys
import tarfile
import unittest

import tomllib

CRATE = sys.argv.pop(1)
MOD = re.compile(r"^\s*(?:pub(?:\([^)]*\))?\s+)?mod (\w+);", re.MULTILINE)
GATED = re.compile(r"^#\[cfg\(feature = \"([\w-]+)\"\)\]\npub mod (\w+);", re.MULTILINE)


class TestCrate(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        with tarfile.open(CRATE) as tar:
            cls.files = {
                m.name: file.read().decode("utf-8")
                for m in tar.getmembers()
                if (file := tar.extractfile(m)) is not None
            }
        (cls.root,) = {name.split("/")[0] for name in cls.files}
        cls.manifest = tomllib.loads(cls.files[cls.root + "/Cargo.toml"])

    def test_directory_is_the_package_and_version(self):
        package = self.manifest["package"]
        self.assertEqual(self.root, "%s-%s" % (package["name"], package["version"]))

    def test_modules_have_files(self):
        # A module declared in lib.rs is a file beside it, and one declared in another file
        # is in the directory named as that file
        for path, content in self.files.items():
            if not path.endswith(".rs"):
                continue
            directory = path.removesuffix(".rs")
            if path.endswith("/lib.rs"):
                directory = path.rsplit("/", 1)[0]
            for module in MOD.findall(content):
                self.assertIn(
                    "%s/%s.rs" % (directory, module),
                    self.files,
                    "%s in %s" % (module, path),
                )

    def test_features_are_the_service_modules(self):
        # Each module behind a feature is named as it in kebab case, and the manifest's
        # [features] table declares each one, on by default
        gated = GATED.findall(self.files["%s/src/services.rs" % self.root])
        self.assertTrue(gated)
        for feature, module in gated:
            self.assertEqual(feature, module.replace("_", "-"))
        features = self.manifest["features"]
        names = {feature for feature, _ in gated}
        self.assertEqual(set(features["default"]), names)
        self.assertEqual(set(features) - {"default", "test-hooks"}, names)
        for feature, needs in features.items():
            self.assertTrue(set(needs) <= names, feature)

    def test_no_build_paths(self):
        for path, content in self.files.items():
            self.assertNotIn("bazel-out", content, path)


if __name__ == "__main__":
    unittest.main()
