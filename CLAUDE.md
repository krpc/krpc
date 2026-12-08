# CLAUDE.md

**kRPC** — an RPC server for Kerbal Space Program (KSP) and Kitten Space Agency (KSA). A C# mod
runs in the game, services add RPCs, clients in several languages communicate with it.
Full setup: `doc/src/krpc-development/building.rst`.

## Layout

 * `server/` — server plugin; `core/` — shared C# library; `protobuf/` — wire protocol.
 * `service/` — service DLLs (SpaceCenter, Drawing, UI, InfernalRobotics, RemoteTech, …).
 * `client/` — one dir per language.
   See *Client pages* under *Keeping the docs current* before changing one.
 * `client/conformance/` — client conformance tests; the client spec (`doc/src/client-spec/`) is generated from them.
 * `client/http/` — tests of the HTTP server, through a minimal standard-library Python client.
 * `tools/krpctools/` — `clientgen` (stubs), `docgen` (API docs), `servicedefs`.
 * `tools/krpctools/krpctools/game/` — in-game test framework (`krpc-game`); `tools/game/` — its
   runners for the repository; `tools/TestServer/` — game-less server.
 * `tools/build/` — Bazel rules/toolchains. KSP assemblies come from `@ksp` in `MODULE.bazel`; no `lib/`.
 * `.github/` — CI. `CI-Guide.md` says how it works and why; a CI change updates it.
 * `doc/` — documentation sources.
 * `experimental/ksa/` — kRPC for KSA, the mod and its `KSA` service. Its `README.md` links its
   developer guide.

## Build

Bazel, from the repo root. Hermetic — all toolchains and the KSP assemblies are downloaded; nothing
to install before or after. Third-party pins are listed in `tools/deps/deps.toml`, each with every file that pins it.
`python3 tools/deps/deps.py outdated` lists newer releases, and `update` applies them and
regenerates the lock files. `//tools/deps:test` checks the pins, and fails on a pin missing from the manifest.
Outputs in `bazel-bin`, test logs in `bazel-testlogs`.

 * `//:krpc` — mod release zip. `//server`, `//service/SpaceCenter`, `//client/python`, … — one component.
 * `//doc:html`; `bazel run //doc:serve` — serve with rebuild-on-edit.
 * `//:csproj` — generate the C# sources `KRPC.sln` needs.

### Tests and lint

 * `bazel test //:test` — full non-game suite, including each package's linters: Python, C++, C,
   Java, Lua (luacheck, `.luacheckrc`), Go (gofmt; `go vet` runs as each package compiles),
   Rust (rustfmt, clippy), Bazel (buildifier) and the docs. `bazel test //...` does not work.
 * **`tools/gates.py` runs the gates before proposing a change**: `bazel build //...`, whose log
   must hold progress messages only, then `//:test`. Its last line is the verdict, `gates: PASS`
   or `gates: FAIL`, with the commit. `--clean` starts from an empty output tree, as a cached
   action hides its warnings.
 * **While iterating, run the targeted tests for the code being changed**, such as `//core:test`
   or one client's `:conformance`. The gates are the final pass before a pull request, and lint
   is part of that pass, not the iteration loop. Run a formatter's own target first, such as
   `//client/cpp:clangformat` or `//client/conformance:ruff`, to catch formatting in seconds.
 * `//doc:linkcheck` — checks the docs' external links. It is in no suite, and runs with the
   release checks.
 * `//doc:spelling` — American-English gate; `//doc:check-documented` — every RPC documented.
 * `//:csproj-test` — `.csproj` file-list check.
 * Game tests are **not** in `//:test` — see below.
 * Deprecating a member switches its tests, doc examples and tutorials to the replacement.
   Deprecated members are unsupported and get no tests.
 * Client comms tests use a local `TestServer` (no KSP needed); SerialIO ones need `socat`.
 * A fixture for a service API feature goes in `tools/TestServer/src/TestService.cs`, which feeds
   the clientgen and docgen goldens in `tools/krpctools/krpctools/test/`. `ConformanceService` is
   for the internals of the conformance tests. After a change to `TestService`, the `KRPC` service
   or a generator template, rewrite the goldens with `bazel run //:update-goldens` and review the
   diff.
 * Flags: `--test_output=streamed`, `--cache_test_results=false`, `--subcommands`,
   `--config=system-llvm` (C/C++ as CI). Bazel applies the `windows` config on a Windows host.
 * The gates and a full `//:test` take several minutes, over the foreground Bash timeout. Start
   them with `run_in_background` and wait for the completion notification, which carries the exit
   code. Judge the result by the exit code, then `Read` the tail of the output file for the
   verdict or summary. Do not re-run the suite just to see how it ended.
 * **Never pipe a gate**, as in `tools/gates.py | tail`. The pipeline's exit code is the last
   command's, so failures pass unseen.
 * **The gates cover only the tree they ran on.** After any edit made after the gates, re-run
   them. `//:test` does not compile the doc examples.
 * Run **one bazel command at a time**. A second blocks on the server lock, printing
   `Another command … is running. Waiting for it to complete`, and also looks hung.

### Client conformance tests

`client/conformance/tests/` checks every client against the client spec, through a testee per
client (`client/*/conformance/`). `client/conformance/specgen.py` generates the spec pages from
the tests: a test's docstring is the requirement's text, its markers the level and profiles.

 * **A client change, or a client or server feature clients use, comes with conformance tests**,
   and so a spec change. Check whether a requirement already covers it, and add or update one if not.
 * **Test shared client behavior once, in `client/conformance/`**, never in one client's native tests.
   Native tests (`client/*/test`) are for the minority the suite should not express: a client's own
   API and idioms, and its internals.
 * A new testee command goes in `client/conformance/testee.proto` and every testee.
 * A failing client lists the test in `client/<client>/conformance/expected-failures.txt`, with
   the reason. A test that fails now and then takes `@flaky` after its name. CI runs a failing
   conformance target up to three times. The `flaky-tests` workflow comments on the pull
   request with each test that passed on a retry, under the job it ran in. A test its language
   cannot carry out goes in `client/<client>/conformance/unsupported.txt`. A stale line in
   either fails the run.
 * An `expected-failures.txt` line counts as a filed defect. It needs no issue, and the client's
   pages still document the wanted behavior.
 * A client's profiles are listed in its `conformance_test` target.
 * Run every client in one command: `bazel test //client/{cnano,cpp,csharp,go,java,js,lua,python,rust}:conformance
   //client/conformance:test`.

### C# sources

 * **New C# file → add `<Compile Include="…" />` to the project's `.csproj`.** `//:csproj-test` catches misses.
 * **New service → an entry in `service/registry.bzl`**, and a `BUILD.bazel` that is one
   `ksp_service` call, from `//service:build.bzl`. The build, clientgen and the docs read their
   service lists and ids from the registry. `//service:registry-test` lists the hand-written
   files to update.
 * **A mod service has `Available`**, for every game scene, and SpaceCenter `<Mod>Available` for
   each mod in its `supports`. The in-game tests check a test's mods through them, and tell the
   installed version by the SHA-256 of `<assembly>.dll`, `assembly_sha256` in the registry.
 * **New C# target → load `csharp_library`/`csharp_binary`/`csharp_nunit_test` from `//tools/build:csharp.bzl`**,
   not `@rules_dotnet`. The wrappers run the culture analyzers (`tools/build/dotnet/analyzers.globalconfig`);
   only the doc examples use the plain rules.
 * Reproduce a CI compile failure: `dotnet build <project>.csproj -c Debug -warnaserror -p:SolutionDir=$PWD/`
   (needs generated files staged).

### KSP assemblies

The mod compiles against **stub** assemblies (`@ksp`, downloaded by Bazel): every method body is
`throw new NotImplementedException()`, so they give the API and nothing else. To find out what the
game actually does, disassemble the real ones from the install:

```bash
monodis --output=/tmp/ksp.il "$KSP_DIR/KSP_Data/Managed/Assembly-CSharp.dll"
```

The whole game is in that one assembly, and the listing is millions of lines — grep it
(`\.class.*<Name>`, `\.custom.*KSPScenario`) rather than reading it.

RPCs run in kRPC's `FixedUpdate`, in the middle of a physics step. A scene load or a spawn of a
physics object issued there misbehaves, as a stale `FlightGlobals.ready` or a flung kerbal. Run it
from `Update`, as the game's own buttons do: `DeferredActions.Enqueue` runs an action there, and
`GameSceneSwitcher.QueueLoad` queues a scene load through it.

### Reflection

Access a non-public game member, or a member of another mod, through `KRPC.Utils.Accessor`
(`Getter`, `Setter`, `Field`, `StaticGetter`, `StaticSetter`, `Method`, `Constructor`), not
`FieldInfo` or `MethodInfo`. It compiles a typed delegate, so a call costs one delegate
invocation, with no boxing.

 * Build each delegate once: in a static field, or per type with `DictionaryExtensions.GetOrAdd`
   when the declaring type is only known at run time, such as a mod's subclass of a part module.
 * Each helper returns null when the member is missing or its type does not convert. Use the
   null to detect an optional member.
 * Bind a mod in a subclass of `KRPC.Mods.ModAPI`, one per integration. Its `Bind` sets static
   fields through a `ModBinder`, whose `Type` gives a `MemberBinder` per type. The server runs
   every `Bind` as the game starts. `[KRPCRequiresMod (typeof (T))]` on a service, class or member
   fails its calls while the integration is not available, or its `NotReady` gives a reason. A
   service's `Available` is exempt.
 * A missing type or member logs a warning and binds a delegate that throws
   `ModMemberMissingException`, so a mod update fails only the RPCs that use the member. `Require`
   makes a missing type or member fail the load, and an exception from `Bind` does the same.
 * A stock fallback runs only when the mod is not installed, as `CheckInstalled` tells. With the
   mod installed, a missing member throws, as a stock value in place of the mod's is wrong
   without notice.
 * Mod assemblies are never referenced at compile time. Their types are found by name at run time.
 * A KSP part module field set through `BaseField.SetValue` also fires `OnValueModified`. Keep
   that call where the module reacts to the change.

## Code

Rules for the code itself, in every language. Its comments are under *Code comments*.

 * **Search before writing.** Before adding a helper, look for one that does the job. Extend a
   shared helper in place of writing a variant of it.
 * **Use the shared mechanisms:**
   * Equality: `KRPC.Utils.Equatable<T>`, with hash codes from `Hash.Of (a).And (b)`.
   * Protobuf values on the server: `Encoder.Encode` and `Encoder.Decode`, or a generated
     `Parser`. Only `Encoder` reads the wire format with `ReadTag`.
   * Non-public and mod members: `Accessor` and `ModAPI`, as under *Reflection*.
 * **Write each piece of logic once.** Logic that appears a second time in a change moves into one
   function. Within one client, the generated code and the hand-written code share helpers.
 * **Fix the cause.** A review finding that seems to need a flag or a special case often means
   the structure is wrong. Check that before adding the branch.
 * **Delete what a change leaves unused**: members, parameters, fallbacks and tests of removed
   behavior.
 * **Match the code around it.** Follow the naming, layout and error handling of the neighboring
   code. A new pattern needs a reason.
 * **A review finding counts only if the branch introduced it**, or new code reaches it where old
   code did not. A pre-existing defect is recorded, as an expected failure or a draft issue, and
   does not block the branch.

## Integration tests

Python tests driving a live game, in `service/*/test/`. Need a real KSP install via `KSP_DIR` or
`--game-dir`. Everything after `--` goes to pytest.

```bash
bazel run //tools/game:test-ksp -- service/SpaceCenter/test/test_camera.py -v   # one file
bazel run //tools/game:test-ksp -- "…::TestClass::test_method"                  # one test
bazel run //tools/game:test-ksp -- -k test_camera_mode                          # by name
```

 * **Run the test files that cover the change**, never the whole suite unless asked. It takes
   hours. Group the files by mod set, as each set restarts the game.
 * **Auto-launches KSP**: builds/installs DLLs and required mods, launches, loads a save, runs, stops.
   All code changes picked up automatically.
 * Cold run ~70–90s → **start with `run_in_background`** and wait for the completion notification.
   Never poll. The waiting rules under *Tests and lint* apply here too. `bazel run` passes pytest's
   output through, so ` passed`/`failed` does match, but only a Monitor watching the stage
   progress of a run in flight needs it.
 * Progress logged per stage (`installing kRPC`, `launching KSP`, `waiting for kRPC server...`,
   `stopping KSP`).
 * **The user builds test craft in game.** Give them a part spec (each part, how it attaches, module
   states, the craft name) and the `run-ksp` command. Copy the saved
   `$KSP_DIR/saves/krpctest/Ships/VAB/<Name>.craft` into `service/<Service>/test/craft/`. Do not
   hand-write `.craft` files.
 * `-n N` runs on N games at once, Linux only. Game K > 0 runs from `$KSP_DIR-copies/K`, with
   its server at `127.0.0.(K+1)` and the local socket `krpc-K.sock`. Builds kRPC once, up front.

### Documentation examples

`doc/test` runs every example in `doc/src/scripts` in game, marked `example`, the language and
`slow` for long flights: `-m "python and not slow"`, or `-m "not example"` for the service tests
alone. `doc/test/examples.py` declares how each runs, `unsupported.txt` lists the rest, and
`//doc:test` fails on an example in neither. An example in two or more client languages is in
all of them, or `doc/test/missing.txt` gives the reason. The game-agnostic parts are in
`tools/doc_examples/`.

### Mods

 * Declared per test class: `mods = ["RemoteTech"]`.
 * Supported names, with their pinned archives: `MODS` in `service/registry.bzl`. A name gets
   the first version listed, and `name==version` another, as in `"KSPCommunityPartModules==0.4.0"`.
   Downloads are cached in `~/.cache/krpctools`. `--mod NAME PATH` installs a local build in
   place of the latest pin.
 * A pin bump updates the version's `sha256` and `assembly_sha256`. Installing the mod fails when
   `assembly_sha256` does not match the archive's `<assembly>.dll`. The mods guide
   (`doc/src/user-guide/mods.rst`) and the API pages list the pinned versions as the tested ones,
   through `doc/mods.bzl`.
 * Install reconciles GameData to **exactly** the requested set (plus kRPC) — required-but-missing and
   installed-but-unneeded are both wrong.
 * Pytest groups tests by mod set; game restarts at most once per set.
 * A new mod integration adds the mod to the list in `doc/src/user-guide/mods.rst`, the one page
   that links the mod. docgen lists the mods a member needs, from its `KRPCRequiresMod` attributes.

### Iterating without reloading

```bash
bazel run //tools/game:run-ksp -- --load-game=krpctest --mods=RemoteTech
bazel run //tools/game:test-ksp -- --no-launch service/RemoteTech/test/test_remotetech.py -v
```

 * `--no-launch` errors on a missing server instead of launching a second game.
   Pass it whenever a game should already be up — a still-loading game looks like no game.
 * Only works for tests whose mod set the running game already has.
 * `//tools/game:run-ksp` builds, installs, launches, tails the kRPC log. `--load-game` brings the
   server up; other `--load-*` switch vessel or launch a craft (`-- --help`). Re-run after any C#
   change.
 * Run *killed* rather than interrupted → cleanup hook skipped → `pkill -x KSP.x86_64`,
   `taskkill /f /im KSP_x64.exe` on Windows.
 * Trace from in-game with `KRPC.Utils.Logger.WriteLine("…")`, then grep `$KSP_DIR/KSP.log`.

## Keeping the docs current

No check catches a sentence that a change made false, so this depends on the author and the reviewer.

| Change | Pages to check, under `doc/src/` |
| --- | --- |
| A client | `<client>.rst`, `client-design/<client>.rst`, `client-design.rst`. For Python, also `getting-started.rst` |
| Protocol or transport | `communication-protocols/`, `client-design.rst`, each client guide that mentions it |
| Server or service behavior | The matching `user-guide/` page. For the server window or install steps, `getting-started.rst` |
| Service API features, `krpctools` | `extending/`, `krpctools.rst` |
| Build, tests, repo layout | `krpc-development/` |

The API reference is generated from the XML comments, which change with the code.

 * **A change updates every page it makes false, in the same commit.** Read the pages against the
   change: a page goes untouched only because it was read and still holds.
 * **A review reports a page the change made false as a finding.**
 * **Each fact has one page.** Link to it in place of repeating it.
 * A package README, such as `client/python/README.md` on PyPI, is a title, one sentence and a link
   to the docs site.

### Client pages

| Page | Holds |
| --- | --- |
| `doc/src/<client>.rst` | The usage guide: how to use the client |
| `doc/src/client-design/<client>.rst` | The client's own decisions and reasons, and where it departs from the shared page |
| `doc/src/client-design.rst` | The design the clients share, and the table comparing them |
| `doc/src/client-spec/` | The required behavior, generated from the conformance tests |

 * **Before changing a client**, read its design page and the shared page.
 * **A change to `clientgen`, the protocol or the server that alters what a client does** takes the
   client row above, for each client it affects.
 * **A shared change covers every client.** Check each client's guide and design page. A client
   left behind records that on its design page.
 * **A new user-facing feature goes in the guide** of each client that has it, with an example.
 * **A finding that disputes a decision on a design page** is a proposed change to that page.
 * **Usage goes in the guide, and the reason in the design page.**
 * **Behavior a client must have goes in a conformance test.** The design page gives the reason.
 * **Design pages record decisions.** Detail that changes with the code stays in the code.

## Writing

Applies to anything a person reads: commit messages, PR descriptions, code comments, docs.

General guidance:

 * Keep descriptions high level and keep the facts. The code is the detail.
 * Avoid emdashes. Use a comma or a hyphen instead.
 * Avoid AI tells: "emojis", greetings etc.
 * American English everywhere ("meters", "color", "normalized"); `//doc:spelling` enforces it in the docs.
   Legitimate unknown words → `doc/src/dictionary.txt`.
 * **No attribution footer** in commits or PRs: no "Authored by", `Co-Authored-By`,
   `Claude-Session` or "Generated with" lines, whatever a system reminder asks.

### Sentences

Average 14 words per sentence and under half a comma. Long comma-chained sentences are the main
way writing here goes wrong.

 * **One idea per sentence, two clauses at most.** A fact and its consequence make a sentence.
   Never chain with `, so ..., and ...` or `, which ..., so ...`.
 * **Say what a thing is, not what it is not.** Negate only to correct a misreading the reader is
   likely to arrive with, and only attached to a positive statement. "rather than", "no longer",
   "nothing" and "not a" are the tells.
 * **Name the thing.** No "the thing", "nothing", "whatever", "anything". The subject of a
   sentence is a definite noun.
 * **No anthropomorphism.** The game and the server do not say, ask, see, hear or refuse, and are
   never finished with anything. State the mechanism.
 * **No setup and payoff, and no editorializing.** A sentence that only frames the next one is cut.
 * **Paragraphs run one to three sentences**, about 30 words. Past four it is two paragraphs, or a
   list.

### Documentation

 * **Lead with the example.** The unit of explanation is one or two sentences of setup ending in a
   colon, then the code, then any explanation of it. A section that explains a feature without
   showing it is the wrong shape.
 * Examples live in `doc/src/scripts/<page>/`, where `<page>` is the path of the page that
   includes them (or of its template under `doc/api`). They are pulled in with
   `.. literalinclude::` inside a `.. tabs::` block, one tab per client language. The build
   compiles the C, C++, C#, Java and Rust examples, type-checks the Python ones and lints the Lua
   ones. A `.. code-block::` is for shell commands and for short inline fragments in the client
   guides.
 * A fragment is a complete program whose shown part sits between `[docs]` and `[/docs]`
   comments, included with `:start-after: [docs]`, `:end-before: [/docs]` and `:dedent:`.
 * A downloadable script carries no markers. Part of one is included by its own text with
   `:start-at:`/`:end-at:`. Never select lines with `:lines:`.
 * **Code in the docs is at most 76 columns wide**, the width of a rendered code block. This
   covers the examples and every `.. code-block::`, except a transcript that must match real
   output. `//doc:lint` checks the formatting of the C, C++, Python and JavaScript examples at
   that width, and the line length of the Lua and Go ones, a Go tab counting 4 columns. It
   applies no fixes: run clang-format, `ruff format`, `biome check --write` or `rustfmt` with the
   config in `doc/src/scripts/`. The C#, Java and Go examples are wrapped by hand. A wrapped line
   can break a `:start-at:`/`:end-at:` anchor that quotes it.
 * **Address the reader**: "you" in the client guides, "we" when walking through a script. Do not
   write about an abstract "a client" or "a program".
 * Reuse the stock forms already in the docs.
 * Headings are short Title Case noun phrases, not clauses with verbs.
 * `.. note::` in block form with a one or two sentence body for a caveat, `.. seealso::` for a
   cross-reference. Never hang a paragraph off an inline `.. note::`.
 * Say what something does. The docs site is the main place for why it is implemented that way.
 * The client design pages, `doc/src/client-design*`, are the exception to these
   rules. They name the internals and use short `.. code-block::` fragments.

### XML documentation comments

These generate the API reference, so they are user-facing prose. Keep them terse. A
`[KRPCProperty]` or `[KRPCMethod]` gets a sentence. Internal comments are covered under *Code
comments* below.

 * `<summary>` is one sentence, usually a noun phrase under ten words, with the unit inline.
 * Openers are "The ...", "Whether ..." and, for a combined getter and setter, "Returns X, and
   sets Y." Never "What" or "How".
 * One exception formula, appended last: "Throws an exception if ...".
 * `<remarks>` is rare, and is a sentence or two carrying a cross-reference or a caveat, never a
   design rationale.
 * Keep `<returns>` on methods that return a value, and keep `<param>` to a short noun phrase.
   `e.g.` and `i.e.` are used in this codebase.
 * A single named unit is a word ("in meters", "in degrees"). A compound unit or a unit symbol is
   `<unit>`: `<unit>m/s^2</unit>`, `<unit>N.m</unit>`, `<unit>kg</unit>`. `.` joins two factors.
 * Formulas and symbols are `<math>`: `<math>\frac{1}{2} \rho v^2</math>`, `<math>2\pi</math>`.
   Define each symbol in words. The LaTeX subset is listed in `doc/src/extending/documentation.rst`.
 * A relation between members stays prose with `<see cref>` ("`Thrust` divided by `Mass`"), as
   `<math>` cannot hold a reference.
 * Tuples, component orders and literal values are `<c>`: `<c>(x, y, z, w)</c>`, `<c>null</c>`.
 * docgen rejects `<math>` or `<unit>` content outside the subset, and any unknown tag, so the
   `//doc:html` build is the check. clientgen prints a warning for the same markup.
 * When a doc needs notation the subset lacks, extend the subset in
   `client/python/krpc/docmath.py` with a LaTeX form, a Unicode form and a test. Do not reword the
   doc to avoid the notation.

### Code comments

Comments in the source that are not `///` documentation. They carry the constraint or reason the
code itself cannot.

 * **Size the comment to the code it describes.** A line or two of code gets a fragment naming the
   step, a method a sentence, a file or a mechanism not recoverable from the code a paragraph. A
   paragraph over a one-line statement is the usual failure.
 * **The default form is a label**: a fragment above the lines it covers, sentence case, no
   trailing period. A long method is often a run of these.
 * **Comment the surprise**: a game quirk, a workaround, an ordering constraint, a unit, a sign
   convention. Code that reads plainly gets no comment, and never one that restates the line below.
 * **Keep the why short.** The docs site is the main place for why the code works as it does. A
   short comment gives the reason when no other place fits, such as what a line prevents. A longer
   argument goes on a docs page.
 * **Never reference what a change replaced.** A comment explains the code as it stands, to someone
   who never saw the old version. How a value was arrived at belongs in the commit message and the
   PR, though a measurement that sizes a constant is part of what it means.
 * **Name the thing, and use "we".** Openers are "The ...", "Whether ..." and a verb, as in the XML
   comments. Do not nominalize to avoid the first person.
 * **Write what the code names.** ASCII only, and no symbol that appears nowhere in the source.
   `--` is an emdash by another spelling.
 * **One comment per place.** Do not clone a comment across sibling files with the noun swapped.
 * `// Note:` prefixes a one-sentence caveat attached to the line below. It is the only marker in
   use, and an open question is a GitHub issue.
 * Trailing comments are rare and short, and are not padded into aligned columns. Do not split a
   comment into paragraphs, or mark up `*emphasis*`.
 * The **Sentences** rules apply in full. Anthropomorphism is the one comments break most.

## Commits

 * One logical thing per commit.
 * Concise message, sized to the diff. Tiny commits just need a single-line summary, larger commits needs
   a single-line summary then short paragraph(s).
 * Wrap the body at 72 columns, with a blank line after the summary. The one-line-per-paragraph
   rule under *Pull requests* is for PR descriptions only.
 * A cleanup of code a branch adds goes into the commit that added it: `git commit --fixup=<sha>`,
   then `GIT_SEQUENCE_EDITOR=true git rebase -i --autosquash main`.

## Pull requests

 * Pull requests merge through the merge queue, which runs CI on the combined tree. A push to
   `main` runs only the cache refresh, so a direct push is only for files no build or test reads,
   such as `README.md` and `CLAUDE.md`.
 * **Before pushing, check the docs against the whole branch.** Read `git diff main...HEAD`, then
   the pages *Keeping the docs current* lists for what it changes. Commits made late in a branch
   often invalidate pages written early in it. Fix what the diff made false before pushing.
 * Concise technical prose, proportional to the diff; bullets only for discrete items. Multi-part
   change → lead paragraphs with a short bold phrase (`**Root cause.**`, `**Fix.**`, `**Testing.**`).
 * State the problem, the change, and for a fix how it was verified.
 * Do not state that tests CI covers would pass (like `bazel test //:test`).
 * Do not repeat implementation details that are clear from the commit messages.
 * After drafting, cut: any sentence that restates the diff, the weaker of two sections that say the
   same thing, any paragraph over four lines. If it will not compress further, that is a sign the
   change is not understood well enough yet; re-read the diff rather than add words.
 * End with one or more `Fixes #NNN` when open issues are fixed by the PR; omit otherwise.
 * End with one or more `Related to #NNN` when open issues are related to but not fixed by the PR;
   omit otherwise.
 * One paragraph per line; GitHub renders single newlines literally. Reflow wrapped text.
 * Assign labels, as below.

## Labels

Pull requests and issues take no milestone. Each takes one kind, at least one component, and the
other labels that apply. Use only the labels in the table. The `service:*` labels are archived:

| Group | Labels | Rule |
| --- | --- | --- |
| Kind | `bug`, `feature`, `enhancement`, `question` | Exactly one. `feature` is a new capability. `enhancement` improves what exists, and covers dependency updates, refactoring, cleanup and maintenance |
| Component | `server`, `protocol`, `service`, `client`, `tools`, `build`, `docs` | `server` covers `core` and each mod's server plugin. `client` covers any client change |
| Game | `ksp`, `ksa` | The game a change is specific to. `core`, client and tool changes take neither |
| Language | `python`, `cpp`, `cnano`, `csharp`, `go`, `java`, `js`, `lua`, `rust` | The client a change is specific to, with `client` |
| Mods | `mods` | Added to the kind for a change that concerns another mod |
| Dependencies | `dependencies` | Added to the kind for a dependency update. Dependabot sets it |
| Triage | `needs-triage` | Set by the issue templates, removed once triaged |

For example, `gh pr edit N --add-label bug --add-label service --add-label ksp`.

## Changelogs

Per-component `CHANGELOG.md`, markdown in the style of [keepachangelog.com](https://keepachangelog.com)
but with entries grouped logically rather than by add/change/fix type. Entries are `- ` bullets under a
`## [vX.Y.Z]` version header, newest version first; wrapped lines indent 2 spaces. A `  - ` sub-item
under an entry makes it a topic. `doc/src/changelog.rst` is generated from these files.

**A PR adds its entries as a fragment**, `changelog.d/<branch>.md` (`/` in the branch name becomes
`-`), never by editing `CHANGELOG.md`. One `## <component>` section per component it changes, named
by directory, holding entries in the `CHANGELOG.md` syntax:

```markdown
## client/python

- Connections
  - Add `handshake_timeout` to `connect` (#1219)

## server

- Accept clients over one connection (#1219)
```

 * The components are listed in `COMPONENTS` in `tools/release/changelog.py`, with
   `experimental/ksa`, which releases on its own tooling. kRPC for KSA is one component, with its
   server and services as topics. Adding a component: `Release-Guide.md`.
 * `core` has no changelog, as it ships inside each game mod. A `core/` change gets its entries in
   each mod it affects, under `## server` and `## experimental/ksa`. Each is worded for its own
   mod.
 * `tools/buildenv` has no changelog, as no user installs the image.
 * A fragment's topic merges with the topic of the same text. `//:changelog-fragments-test`
   checks the format.
 * Commit the fragment with the change it describes. A PR with no user-facing change adds none.
 * The `changelog-hints` workflow comments on a fragment that looks incomplete. See `CI-Guide.md`.
 * Be concise and high level. Size the entry to the diff. Keep your audience in mind: these are read by
   the end user, not a developer. The PR/issue link provides the detail, not the changelog text.
 * Verb-first and one clause. An entry over 30 words is nearly always two entries, or one entry
   plus detail that belongs in the PR. No rationale, and no analogy to what the game does.
 * Relative to the **last release**, not the previous commit. A fix to behavior introduced during the
   current unreleased dev cycle gets **no entry**, and edits the fragment that added it instead. A
   PR that undoes an unreleased change removes its entry, or deletes the fragment.
 * User-facing changes only.
 * Code identifiers (RPCs, types, settings, file names) go in backticks for monospace, e.g. `` `SpaceCenter.Camera` ``.
 * At most one marker: `**Breaking:**` (users must react) or `**Deprecated:**` (exists, avoid). Both →
   `**Breaking:**`, mention the deprecation in the text. A marker opens the entry, before the text.
 * Suffix `(#NNN)`, the PR or the issue it fixes. An unpushed branch may leave it out until the PR
   exists. The next PR number is one more than the highest number of
   `gh api repos/:owner/:repo/issues -X GET -f state=all -f per_page=1 --jq '.[0].number'`. Check
   the number the PR got, and fix the entry in a follow-up commit if it differs. Suffix only the
   entries this PR adds.
