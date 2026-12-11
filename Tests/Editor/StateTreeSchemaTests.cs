using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PowerOfFire.DrawToPlay.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace PowerOfFire.DrawToPlay.Tests
{
    /// <summary>What a template's task saw when it was entered: a key, a row and a placement, each
    /// written from a String parameter the calling state handed over.</summary>
    internal sealed class SchemaStubTask : StateTreeTaskAsset
    {
        internal static string seenKey;
        internal static string seenRow;
        internal static string seenPlacement;
        internal static StateTreeContextKind seenBoard;

        public StateTreeKeyField key = new StateTreeKeyField();

        public StateTreeEntryRef<LevelObjectDef> row = new StateTreeEntryRef<LevelObjectDef>();

        [PlacementId] public string near = "";

        [NoneMeans("nothing")] public StateTreeEntryRef<LevelObjectDef> spare = new StateTreeEntryRef<LevelObjectDef>();

        public StateTreeContextKind board = StateTreeContextKind.Level;

        public override void OnEnter(StateTreeContext context)
        {
            seenBoard = board;
            seenKey = key;
            seenRow = row.entry != null ? row.entry.name : "<none>";
            seenPlacement = near;
        }

        public override StateTreeStatus OnTick(StateTreeContext context, float deltaTime)
            => StateTreeStatus.Running;
    }

    /// <summary>A group's context with a place: a zone's manifest, centre and radius.</summary>
    internal sealed class SchemaStubArea : StateTreeTaskAsset, IStateTreeArea
    {
        public LevelObjectRegistry manifest;

        [PlacementId] public string centre = "";

        public float radius = 2f;

        public string areaCentre => centre;

        public float areaRadius => radius;
    }

    /// <summary>
    /// The schema mode: its rules, its factory, its validation, the binding a template needs, the
    /// keep a build script uses, the window and inspector hosts, and the gizmo marks.
    /// </summary>
    [TestFixture]
    public sealed class StateTreeSchemaTests
    {
        private const string k_Folder = "Assets/__SchemaTests";
        private readonly List<Object> m_Junk = new List<Object>();
        private StateTreeSchema m_Schema;
        private StateTreeAsset m_Template;
        private LevelObjectRegistry m_Manifest;

        [SetUp]
        public void SetUp()
        {
            if (!AssetDatabase.IsValidFolder(k_Folder))
                AssetDatabase.CreateFolder("Assets", "__SchemaTests");

            m_Manifest = Junk(ScriptableObject.CreateInstance<LevelObjectRegistry>());
            m_Manifest.entries.Add(new LevelObjectDef { id = "p.stand", name = "hall.stand", position = new Vector2(3f, 4f) });
            m_Manifest.entries.Add(new LevelObjectDef { id = "p.door", name = "hall.door", position = new Vector2(-1f, 2f) });

            m_Template = TemplateTree(k_Folder + "/Walk.asset");

            m_Schema = Junk(ScriptableObject.CreateInstance<StateTreeSchema>());
            m_Schema.treeKind = "schema-test";
            m_Schema.topKinds.Add("level");
            m_Schema.kinds.Add(new StateTreeSchemaKind { kind = "level", children = { "zone", StateTreeSchema.StepToken } });
            m_Schema.kinds.Add(new StateTreeSchemaKind
            {
                kind = "zone", children = { StateTreeSchema.StepToken, "talk" },
                contextTask = typeof(SchemaStubArea).FullName
            });
            m_Schema.kinds.Add(new StateTreeSchemaKind { kind = "talk", children = { "branch" }, childLimit = 2 });
            m_Schema.kinds.Add(new StateTreeSchemaKind { kind = "branch", children = { StateTreeSchema.StepToken, "talk" } });
            m_Schema.kinds.Add(new StateTreeSchemaKind { kind = "walk", step = true, template = m_Template });
            StateTreeSchemas.Register(m_Schema);
        }

        [TearDown]
        public void TearDown()
        {
            StateTreeSchemas.Unregister(m_Schema);
            foreach (Object junk in m_Junk)
            {
                if (junk != null && !AssetDatabase.Contains(junk))
                    Object.DestroyImmediate(junk);
            }
            m_Junk.Clear();
            foreach (StateTreeEditorWindow window in Resources.FindObjectsOfTypeAll<StateTreeEditorWindow>())
                window.Close();
            AssetDatabase.DeleteAsset(k_Folder);
        }

        // ---- rules ------------------------------------------------------------------------

        [Test]
        public void TheRules_OfferOnlyAllowedChildren_StepMeansEveryStep()
        {
            Assert.IsTrue(m_Schema.Allows("", "level"));
            Assert.IsFalse(m_Schema.Allows("", "zone"), "a zone is not a top kind");
            Assert.IsTrue(m_Schema.Allows("zone", "walk"), "'step' admits every step kind");
            Assert.IsFalse(m_Schema.Allows("talk", "walk"), "a talk holds branches only");
            Assert.IsFalse(m_Schema.Allows("walk", "walk"), "a step is a leaf");
            CollectionAssert.AreEqual(new[] { "branch" }, m_Schema.AllowedUnder("talk").Select(k => k.kind));
            CollectionAssert.AreEqual(new[] { "zone", "walk" }, m_Schema.AllowedUnder("level").Select(k => k.kind));
        }

        [Test]
        public void AddNode_MakesTheKindsState_RefusesWhatTheRulesDoNot_AndHonoursTheLimit()
        {
            StateTreeAsset tree = HostTree(k_Folder + "/Host.asset");
            StateTreeNodeAsset level = StateTreeSchemaRules.AddNode(tree, m_Schema, tree.root, "level");
            StateTreeNodeAsset zone = StateTreeSchemaRules.AddNode(tree, m_Schema, level, "zone");
            StateTreeNodeAsset walk = StateTreeSchemaRules.AddNode(tree, m_Schema, zone, "walk");

            Assert.AreEqual("level", level.roleKind);
            Assert.IsEmpty(level.tasks, "a group with no context holds nothing");
            Assert.IsInstanceOf<SchemaStubArea>(zone.tasks.Single(), "a zone holds its context");
            var run = (RunSubTreeTask)walk.tasks.Single();
            Assert.AreSame(m_Template, run.subTree, "a step is ONE sub-tree task of its template");

            Assert.IsNull(StateTreeSchemaRules.AddNode(tree, m_Schema, walk, "walk"), "a step is a leaf");
            Assert.IsNull(StateTreeSchemaRules.AddNode(tree, m_Schema, tree.root, "zone"), "not at the top");

            StateTreeNodeAsset talk = StateTreeSchemaRules.AddNode(tree, m_Schema, zone, "talk");
            Assert.IsNotNull(StateTreeSchemaRules.AddNode(tree, m_Schema, talk, "branch"));
            Assert.IsNotNull(StateTreeSchemaRules.AddNode(tree, m_Schema, talk, "branch"));
            Assert.IsNull(StateTreeSchemaRules.AddNode(tree, m_Schema, talk, "branch"), "one per answer");
        }

        [Test]
        public void Validate_SaysWhatIsMisplaced_WhatRunsNoTemplate_AndWhatIsNotSet()
        {
            StateTreeAsset tree = HostTree(k_Folder + "/Host.asset");
            StateTreeNodeAsset level = StateTreeSchemaRules.AddNode(tree, m_Schema, tree.root, "level");
            StateTreeNodeAsset walk = StateTreeSchemaRules.AddNode(tree, m_Schema, level, "walk");

            List<StateTreeSchemaProblem> problems = StateTreeSchemaRules.Validate(tree, m_Schema);
            Assert.AreEqual(1, problems.Count, string.Join("\n", problems.Select(p => p.message)));
            StringAssert.Contains("not set", problems[0].message, "the walk's target is empty");

            StateTreeSchemaRules.SetParameter((RunSubTreeTask)walk.tasks[0], m_Template.parameters[0], "p.stand", 0f, "p.stand", "t");
            Assert.IsEmpty(StateTreeSchemaRules.Validate(tree, m_Schema).Where(p => p.node == walk));

            // A zone dropped straight under the root, and a step whose template task is gone.
            StateTreeNodeAsset stray = StateTreeEditorOps.CreateNode(tree, tree.root, "stray", "Stray", "t");
            stray.roleKind = "zone";
            walk.tasks.Clear();
            problems = StateTreeSchemaRules.Validate(tree, m_Schema);
            Assert.IsTrue(problems.Any(p => p.node == stray && p.message.Contains("cannot sit at the top")));
            Assert.IsTrue(problems.Any(p => p.node == walk && p.message.Contains("template")));
        }

        [Test]
        public void Validate_LetsARowMarkedNoneMeans_StayEmpty()
        {
            m_Template.parameters.Add(new GraphTaskParameter { name = "walk.spare", id = "spare", kind = GraphTaskParameterKind.String });
            m_Template.root.bindings.Add(new StateTreeFieldBinding { fieldName = "spare", parameterId = "spare" });
            StateTreeAsset tree = HostTree(k_Folder + "/Host.asset");
            StateTreeNodeAsset level = StateTreeSchemaRules.AddNode(tree, m_Schema, tree.root, "level");
            StateTreeNodeAsset walk = StateTreeSchemaRules.AddNode(tree, m_Schema, level, "walk");

            List<StateTreeSchemaProblem> problems = StateTreeSchemaRules.Validate(tree, m_Schema);
            Assert.AreEqual(1, problems.Count, string.Join("\n", problems.Select(p => p.message)));
            StringAssert.Contains("'Near'", problems[0].message, "the target is still a step not finished");
        }

        // ---- the binding a template needs ------------------------------------------------

        [Test]
        public void AStringParameter_WritesAKey_ARow_AndAPlacement_IntoTheTemplatesTask()
        {
            StateTreeAsset template = Junk(ScriptableObject.CreateInstance<StateTreeAsset>());
            template.registries.Add(m_Manifest);
            template.parameters.Add(new GraphTaskParameter { name = "t.key", id = "k", kind = GraphTaskParameterKind.String });
            template.parameters.Add(new GraphTaskParameter { name = "t.row", id = "r", kind = GraphTaskParameterKind.String });
            template.parameters.Add(new GraphTaskParameter { name = "t.near", id = "n", kind = GraphTaskParameterKind.String });
            template.parameters.Add(new GraphTaskParameter { name = "t.board", id = "b", kind = GraphTaskParameterKind.String });
            var state = Junk(ScriptableObject.CreateInstance<StateTreeNodeAsset>());
            state.nodeId = "s";
            var stub = Junk(ScriptableObject.CreateInstance<SchemaStubTask>());
            stub.key = new StateTreeKeyField("authored") { keyId = "stale-wire" };
            stub.row.entryId = "p.stand";
            state.tasks.Add(stub);
            state.bindings.Add(new StateTreeFieldBinding { fieldName = "key", parameterId = "k" });
            state.bindings.Add(new StateTreeFieldBinding { fieldName = "row", parameterId = "r" });
            state.bindings.Add(new StateTreeFieldBinding { fieldName = "near", parameterId = "n" });
            state.bindings.Add(new StateTreeFieldBinding { fieldName = "board", parameterId = "b" });
            template.root = state;

            var caller = Junk(ScriptableObject.CreateInstance<StateTreeAsset>());
            var call = Junk(ScriptableObject.CreateInstance<StateTreeNodeAsset>());
            call.nodeId = "call";
            var run = Junk(ScriptableObject.CreateInstance<RunSubTreeTask>());
            run.subTree = template;
            run.overrides.Add(new GraphTaskParameterOverride { id = "k", name = "t.key", enabled = true, stringValue = "helped" });
            run.overrides.Add(new GraphTaskParameterOverride { id = "r", name = "t.row", enabled = true, stringValue = "hall.door", entryId = "p.door" });
            run.overrides.Add(new GraphTaskParameterOverride { id = "n", name = "t.near", enabled = true, stringValue = "p.stand" });
            run.overrides.Add(new GraphTaskParameterOverride { id = "b", name = "t.board", enabled = true, stringValue = "Root" });
            call.tasks.Add(run);
            caller.root = call;

            var owner = Junk(new GameObject("owner") { hideFlags = HideFlags.HideAndDontSave });
            var executor = new StateTreeExecutor { data = caller, owner = owner };
            executor.StartTree();
            executor.TickTree(0.1f);
            executor.StopTree();

            Assert.AreEqual("helped", SchemaStubTask.seenKey, "the key is the parameter, the stale wire dropped");
            Assert.AreEqual("hall.door", SchemaStubTask.seenRow, "the row resolves by name in the template's Data");
            Assert.AreEqual("p.stand", SchemaStubTask.seenPlacement);
            Assert.AreEqual(StateTreeContextKind.Root, SchemaStubTask.seenBoard, "an enum is written by its value's name");
        }

        [Test]
        public void ARoutedNode_ReadsItsAnswerOnTheBoardItsStepNames_AndTheBoardIsPickedAsAnEnum()
        {
            StateTreeAsset recall = TemplateTree(k_Folder + "/Recall.asset");
            recall.parameters.Add(new GraphTaskParameter { name = "recall.answer", id = "answer", kind = GraphTaskParameterKind.String });
            recall.parameters.Add(new GraphTaskParameter
            {
                name = "recall.board", id = "board", kind = GraphTaskParameterKind.String, stringValue = "Level"
            });
            recall.root.bindings.Add(new StateTreeFieldBinding { fieldName = "key", parameterId = "answer" });
            recall.root.bindings.Add(new StateTreeFieldBinding { fieldName = "board", parameterId = "board" });
            m_Schema.kinds.Add(new StateTreeSchemaKind
            {
                kind = "recall", template = recall, children = { "branch" }, childLimit = 2,
                routeBy = "recall.answer", routeScopeBy = "recall.board"
            });
            m_Schema.Kind("level").children.Add("recall");
            StateTreeAsset tree = HostTree(k_Folder + "/Host.asset");
            StateTreeNodeAsset level = StateTreeSchemaRules.AddNode(tree, m_Schema, tree.root, "level");
            StateTreeNodeAsset node = StateTreeSchemaRules.AddNode(tree, m_Schema, level, "recall");
            StateTreeSchemaRules.AddNode(tree, m_Schema, node, "branch");
            StateTreeSchemaRules.AddNode(tree, m_Schema, node, "branch");
            var run = (RunSubTreeTask)node.tasks[0];
            StateTreeSchemaRules.SetParameter(run, recall.parameters.Single(p => p.name == "recall.answer"), "stay", 0f, "", "t");
            StateTreeSchemaRules.ApplyDerived(tree, m_Schema);
            Assert.IsTrue(node.transitions.All(t => t.condition is ContextNumberCompareCondition c && c.scope == StateTreeContextKind.Level),
                "the template's default board: the level's");

            StateTreeSchemaRules.SetParameter(run, recall.parameters.Single(p => p.name == "recall.board"), "Root", 0f, "", "t");
            StateTreeSchemaRules.ApplyDerived(tree, m_Schema);
            Assert.AreEqual(2, node.transitions.Count);
            for (int i = 0; i < 2; i++)
            {
                var route = node.transitions[i].condition as ContextNumberCompareCondition;
                Assert.IsNotNull(route, "the answer is read on the root");
                Assert.AreEqual(StateTreeContextKind.Root, route.scope);
                Assert.AreEqual("stay", route.key.text);
                Assert.AreEqual((float)i, route.value);
            }
            Assert.AreEqual(0, StateTreeSchemaRules.ApplyDerived(tree, m_Schema), "written once");

            StateTreeStepParameter board = StateTreeSchemaRules.Parameters(m_Schema.Kind("recall"), node)
                .Single(p => p.declaration.name == "recall.board");
            Assert.IsTrue(board.isEnum);
            Assert.AreEqual(StateTreeStringKind.Picked, board.stringKind, "an enum is picked, never typed");
            var root = new ScrollView();
            var inspector = new StateTreeMissionInspector(root, null, null, null, null);
            inspector.Rebuild(tree, m_Schema, node, StateTreeSchemaRules.Validate(tree, m_Schema));
            Assert.AreEqual("Root", root.Query<UnityEngine.UIElements.EnumField>().ToList().Single().value.ToString());
        }

        // ---- the keep a build script uses ------------------------------------------------

        [Test]
        public void DomainKeep_KeepsTheDomainNodesAndWhatTheyOwn_NotTheBuildersStates()
        {
            StateTreeAsset tree = HostTree(k_Folder + "/Host.asset");
            StateTreeNodeAsset builder = StateTreeEditorOps.CreateNode(tree, tree.root, "chapter", "Chapter", "t");
            StateTreeNodeAsset level = StateTreeSchemaRules.AddNode(tree, m_Schema, tree.root, "level");
            StateTreeNodeAsset walk = StateTreeSchemaRules.AddNode(tree, m_Schema, level, "walk");
            var condition = ScriptableObject.CreateInstance<AllCondition>();
            AssetDatabase.AddObjectToAsset(condition, tree);
            var nested = ScriptableObject.CreateInstance<HasBlackboardKeyCondition>();
            AssetDatabase.AddObjectToAsset(nested, tree);
            condition.conditions.Add(nested);
            walk.transitions.Add(new StateTreeTransition { targetNodeId = "chapter", condition = condition });

            StateTreeDomainKeep keep = StateTreeDomainKeep.Detach(tree);

            CollectionAssert.AreEqual(new[] { level }, keep.roots);
            Assert.IsTrue(keep.Keeps(level) && keep.Keeps(walk) && keep.Keeps(walk.tasks[0]));
            Assert.IsTrue(keep.Keeps(condition) && keep.Keeps(nested), "a composed condition goes with its node");
            Assert.IsFalse(keep.Keeps(builder) || keep.Keeps(tree.root));

            var rebuilt = ScriptableObject.CreateInstance<StateTreeNodeAsset>();
            Junk(rebuilt);
            keep.Reattach(rebuilt);
            CollectionAssert.AreEqual(new[] { level }, rebuilt.children);
        }

        // ---- the window, the inspector, the gizmos --------------------------------------

        [Test]
        public void TheWindow_OpensATreeOfTheSchemasKind_InTheMode_ShowingOnlyDomainNodes()
        {
            StateTreeAsset tree = HostTree(k_Folder + "/Host.asset");
            StateTreeEditorOps.CreateNode(tree, tree.root, "chapter", "Chapter", "t");
            StateTreeNodeAsset level = StateTreeSchemaRules.AddNode(tree, m_Schema, tree.root, "level");
            StateTreeNodeAsset walk = StateTreeSchemaRules.AddNode(tree, m_Schema, level, "walk");

            StateTreeEditorWindow window = StateTreeEditorWindow.Open(tree);

            Assert.AreSame(m_Schema, window.schema);
            Assert.IsTrue(window.missionMode);
            CollectionAssert.AreEquivalent(new[] { level.nodeId, walk.nodeId }, window.visibleNodeIds,
                "the root and the builder's chapter are hidden");

            window.SetDevMode(true);
            Assert.IsFalse(window.missionMode);
            CollectionAssert.Contains(window.visibleNodeIds, "chapter", "Dev mode is today's window");
            window.SetDevMode(false);
        }

        [Test]
        public void TheMissionInspector_IsAToolkitHost_ShowingAStepsParameters_NotItsStates()
        {
            StateTreeAsset tree = HostTree(k_Folder + "/Host.asset");
            StateTreeNodeAsset level = StateTreeSchemaRules.AddNode(tree, m_Schema, tree.root, "level");
            StateTreeNodeAsset zone = StateTreeSchemaRules.AddNode(tree, m_Schema, level, "zone");
            ((SchemaStubArea)zone.tasks[0]).manifest = m_Manifest;
            StateTreeNodeAsset walk = StateTreeSchemaRules.AddNode(tree, m_Schema, zone, "walk");
            StateTreeSchemaRules.SetParameter((RunSubTreeTask)walk.tasks[0], m_Template.parameters[0], "p.stand", 0f, "p.stand", "t");

            var root = new ScrollView();
            var inspector = new StateTreeMissionInspector(root, null, null, null, null);
            inspector.Rebuild(tree, m_Schema, walk, StateTreeSchemaRules.Validate(tree, m_Schema));

            List<string> text = root.Query<Label>().ToList().Select(l => l.text).ToList();
            text.AddRange(root.Query<Button>().ToList().Select(b => b.text));
            Assert.IsTrue(text.Any(t => t.StartsWith("hall.stand")), "the placement shows by its row's name: " + string.Join(" | ", text));
            Assert.IsTrue(text.Contains("Near"), "the parameter is named for the designer, namespace dropped");
            Assert.IsFalse(text.Any(t => t.Contains("SchemaStubTask")), "the template's tasks stay hidden");
            Assert.AreEqual("hall.stand", StateTreeSchemaRules.Summary(tree, m_Schema, walk));
        }

        [Test]
        public void DisableInTheRowMenu_FlipsTheFlag_WithUndo_GreysWhatItHolds_AndIsListed()
        {
            StateTreeAsset tree = HostTree(k_Folder + "/Host.asset");
            StateTreeNodeAsset level = StateTreeSchemaRules.AddNode(tree, m_Schema, tree.root, "level");
            StateTreeNodeAsset zone = StateTreeSchemaRules.AddNode(tree, m_Schema, level, "zone");
            StateTreeNodeAsset walk = StateTreeSchemaRules.AddNode(tree, m_Schema, zone, "walk");
            StateTreeNodeAsset talk = StateTreeSchemaRules.AddNode(tree, m_Schema, zone, "talk");
            StateTreeNodeAsset branch = StateTreeSchemaRules.AddNode(tree, m_Schema, talk, "branch");

            Assert.IsFalse(StateTreeSchemaRules.MayDisable(m_Schema, level), "a level is not switched off");
            Assert.IsFalse(StateTreeSchemaRules.MayDisable(m_Schema, tree.root));
            Assert.IsTrue(StateTreeSchemaRules.MayDisable(m_Schema, zone));
            Assert.IsTrue(StateTreeSchemaRules.MayDisable(m_Schema, walk));
            Assert.IsTrue(StateTreeSchemaRules.MayDisable(m_Schema, branch));

            int problems = StateTreeSchemaRules.Validate(tree, m_Schema).Count;
            StateTreeEditorWindow window = StateTreeEditorWindow.Open(tree);
            Undo.IncrementCurrentGroup();
            window.ToggleDisabled(zone);
            Assert.IsTrue(zone.disabled);
            CollectionAssert.AreEqual(new[] { zone }, StateTreeSchemaRules.SwitchedOff(tree.root));

            var root = new ScrollView();
            var inspector = new StateTreeMissionInspector(root, null, null, null, null);
            inspector.Rebuild(tree, m_Schema, zone, StateTreeSchemaRules.Validate(tree, m_Schema));
            Assert.IsNotNull(root.Q(className: "dtp-mission-off"), "the inspector says it is off");
            inspector.Rebuild(tree, m_Schema, walk, StateTreeSchemaRules.Validate(tree, m_Schema));
            Assert.IsNotNull(root.Q(className: "dtp-mission-off"), "and so does a step it holds");
            Assert.AreEqual(problems, StateTreeSchemaRules.Validate(tree, m_Schema).Count, "off is no problem: Play is not blocked");

            Undo.PerformUndo();
            Assert.IsFalse(zone.disabled, "undo switches it back on");
            window.ToggleDisabled(branch);
            window.ToggleDisabled(branch);
            Assert.IsFalse(branch.disabled, "Enable is the same item");
            Assert.IsEmpty(StateTreeSchemaRules.SwitchedOff(tree.root));
        }

        [Test]
        public void TheGizmos_DrawTheZonesCircle_AndALineToTheRowAStepTargets()
        {
            StateTreeAsset tree = HostTree(k_Folder + "/Host.asset");
            StateTreeNodeAsset level = StateTreeSchemaRules.AddNode(tree, m_Schema, tree.root, "level");
            StateTreeNodeAsset zone = StateTreeSchemaRules.AddNode(tree, m_Schema, level, "zone");
            var area = (SchemaStubArea)zone.tasks[0];
            area.manifest = m_Manifest;
            area.centre = "p.door";
            area.radius = 3f;
            StateTreeNodeAsset walk = StateTreeSchemaRules.AddNode(tree, m_Schema, zone, "walk");
            StateTreeSchemaRules.SetParameter((RunSubTreeTask)walk.tasks[0], m_Template.parameters[0], "p.stand", 0f, "p.stand", "t");

            List<StateTreeSchemaGizmos.Mark> marks = StateTreeSchemaGizmos.Collect(tree, m_Schema);

            StateTreeSchemaGizmos.Mark circle = marks.Single(m => m.kind == StateTreeSchemaGizmos.MarkKind.Area);
            Assert.AreSame(zone, circle.node);
            Assert.AreEqual(m_Manifest.ToWorld(new Vector2(-1f, 2f)), circle.position);
            Assert.AreEqual(3f, circle.radius);
            StateTreeSchemaGizmos.Mark target = marks.Single(m => m.kind == StateTreeSchemaGizmos.MarkKind.Target);
            Assert.AreSame(walk, target.node);
            Assert.AreSame(zone, target.area, "selecting the zone lights its steps' lines");
            Assert.IsTrue(target.hasFrom);
            Assert.AreEqual(circle.position, target.from);
            Assert.AreEqual(m_Manifest.ToWorld(new Vector2(3f, 4f)), target.position);
        }

        // ---- the game's buttons -----------------------------------------------------------

        /// <summary>A button a game registers: offered on the kind it names, run with the way to the node.</summary>
        private sealed class StubAction : IStateTreeMissionAction
        {
            public string kind;
            public string blocked;
            public StateTreeMissionPath ran;

            public bool Offers(StateTreeMissionPath at, out StateTreeMissionOffer offer)
            {
                offer = new StateTreeMissionOffer("Go " + kind, "a test's", blocked);
                return at.node.roleKind == kind;
            }

            public void Run(StateTreeMissionPath at) => ran = at;
        }

        /// <summary>A level of two zones; the first asks "k" and walks one branch, the second asks "k" again.</summary>
        private StateTreeAsset Questions(out Dictionary<string, StateTreeNodeAsset> nodes)
        {
            StateTreeAsset ask = TemplateTree(k_Folder + "/Ask.asset");
            ask.parameters.Add(new GraphTaskParameter { name = "ask.answer", id = "answer", kind = GraphTaskParameterKind.String });
            m_Schema.kinds.Add(new StateTreeSchemaKind { kind = "ask", template = ask, children = { "branch" }, routeBy = "ask.answer" });
            m_Schema.Kind("zone").children.Add("ask");
            m_Schema.Kind("level").rests = true;
            StateTreeAsset tree = HostTree(k_Folder + "/Host.asset");
            var made = new Dictionary<string, StateTreeNodeAsset>();
            nodes = made;
            StateTreeNodeAsset Add(StateTreeNodeAsset parent, string kind, string id)
            {
                StateTreeNodeAsset node = StateTreeSchemaRules.AddNode(tree, m_Schema, parent, kind);
                if (kind == "ask")
                    StateTreeSchemaRules.SetParameter((RunSubTreeTask)node.tasks[0], ask.parameters.Single(p => p.name == "ask.answer"),
                        "k", 0f, "", "t");
                made[id] = node;
                return node;
            }
            StateTreeNodeAsset level = Add(tree.root, "level", "level");
            StateTreeNodeAsset one = Add(level, "zone", "one");
            Add(one, "walk", "a");
            StateTreeNodeAsset q1 = Add(one, "ask", "q1");
            Add(Add(q1, "branch", "yes"), "walk", "yes.walk");
            Add(Add(q1, "branch", "no"), "walk", "no.walk");
            Add(one, "walk", "c");
            StateTreeNodeAsset two = Add(level, "zone", "two");
            StateTreeNodeAsset q2 = Add(two, "ask", "q2");
            Add(q2, "branch", "again.yes");
            Add(Add(q2, "branch", "again.no"), "walk", "target");
            return tree;
        }

        [Test]
        public void ThePath_WalksTheRunToAStep_GoesTheWaysBranch_AndAnEarlierQuestionOfTheSameKeyGoesTheSameWay()
        {
            StateTreeAsset tree = Questions(out Dictionary<string, StateTreeNodeAsset> n);

            StateTreeMissionPath path = StateTreeMissionPath.Of(tree, m_Schema, n["target"]);
            CollectionAssert.AreEqual(new[] { tree.root, n["level"], n["two"], n["q2"], n["again.no"], n["target"] }, path.nodes);
            Assert.AreEqual(1, path.BranchTaken(n["q2"]));
            Assert.AreEqual(n["level"], path.Nearest("level"));
            List<StateTreeMissionStep> before = path.Before();
            CollectionAssert.AreEqual(new[] { n["a"], n["q1"], n["no.walk"], n["c"], n["q2"] }, before.Select(s => s.node));
            Assert.AreEqual(1, before[1].branch, "the answer the way gives is the one the question before it took");
            Assert.AreEqual(1, before[4].branch);
            Assert.IsTrue(before.All(s => s.restsIn == n["level"]));

            List<StateTreeMissionStep> toC = StateTreeMissionPath.Of(tree, m_Schema, n["c"]).Before();
            CollectionAssert.AreEqual(new[] { n["a"], n["q1"], n["yes.walk"] }, toC.Select(s => s.node), "no answer on the way: the first branch");
            Assert.AreEqual(0, toC[1].branch);
            CollectionAssert.IsEmpty(StateTreeMissionPath.Of(tree, m_Schema, n["a"]).Before());

            List<StateTreeMissionStep> assumed = StateTreeMissionPath.Of(tree, m_Schema, n["c"])
                .Before(new Dictionary<string, int> { ["k"] = 1 });
            CollectionAssert.AreEqual(new[] { n["a"], n["q1"], n["no.walk"] }, assumed.Select(s => s.node), "an assumed answer");
            Assert.AreEqual(1, path.Before(new Dictionary<string, int> { ["k"] = 0 })[1].branch, "the way's own answer wins");
        }

        [Test]
        public void TheMissionInspector_ShowsAGamesButton_OnlyWhereItIsOffered_AndRunsItWithTheWay()
        {
            StateTreeAsset tree = Questions(out Dictionary<string, StateTreeNodeAsset> n);
            var root = new ScrollView();
            var inspector = new StateTreeMissionInspector(root, null, null, null, null);
            inspector.Rebuild(tree, m_Schema, n["target"], null);
            Assert.IsFalse(root.Query<Button>().ToList().Any(b => b.text.StartsWith("Go ")), "none registered: no button");

            var walk = new StubAction { kind = "walk" };
            var level = new StubAction { kind = "level", blocked = "not now" };
            StateTreeMissionActions.Register(walk);
            StateTreeMissionActions.Register(level);
            try
            {
                inspector.Rebuild(tree, m_Schema, n["target"], null);
                Button go = root.Query<Button>().ToList().Single(b => b.text.StartsWith("Go "));
                Assert.AreEqual("Go walk", go.text);
                Assert.IsTrue(go.enabledSelf);
                // No panel in a test: the press is the click handler's own invoke.
                typeof(Clickable).GetMethod("Invoke", System.Reflection.BindingFlags.Instance
                        | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public, null,
                    new[] { typeof(EventBase) }, null)
                    .Invoke(go.clickable, new object[] { null });
                Assert.IsNotNull(walk.ran, "pressed, the action runs");
                Assert.AreEqual(n["target"], walk.ran.node);
                Assert.AreEqual(1, walk.ran.BranchTaken(n["q2"]));

                inspector.Rebuild(tree, m_Schema, n["level"], null);
                Button open = root.Query<Button>().ToList().Single(b => b.text.StartsWith("Go "));
                Assert.AreEqual("Go level", open.text);
                Assert.IsFalse(open.enabledSelf, "blocked: shown, greyed");
                Assert.AreEqual("not now", open.tooltip);
            }
            finally
            {
                StateTreeMissionActions.Unregister(walk);
                StateTreeMissionActions.Unregister(level);
            }
        }

        [Test]
        public void TheMissionInspector_ShowsAGamesReadout_OnlyWhereItReads()
        {
            StateTreeAsset tree = Questions(out Dictionary<string, StateTreeNodeAsset> n);
            var root = new ScrollView();
            var inspector = new StateTreeMissionInspector(root, null, null, null, null);
            var readout = new StubReadout { kind = "walk" };
            StateTreeMissionActions.Register(readout);
            try
            {
                inspector.Rebuild(tree, m_Schema, n["target"], null);
                VisualElement box = root.Query(className: "dtp-mission-readout").ToList().Single();
                CollectionAssert.AreEqual(new[] { "Leaves", "a=1", "b=2" }, box.Query<Label>().ToList().Select(l => l.text));

                inspector.Rebuild(tree, m_Schema, n["level"], null);
                Assert.IsEmpty(root.Query(className: "dtp-mission-readout").ToList(), "not offered here: nothing drawn");
            }
            finally
            {
                StateTreeMissionActions.Unregister(readout);
            }
        }

        private sealed class StubReadout : IStateTreeMissionReadout
        {
            public string kind;

            public bool Reads(StateTreeMissionPath at, out string heading, List<string> lines)
            {
                heading = "Leaves";
                if (at.node.roleKind != kind)
                    return false;
                lines.Add("a=1");
                lines.Add("b=2");
                return true;
            }
        }

        // ---- helpers ----------------------------------------------------------------------

        /// <summary>A reusable tree with one String parameter bound into a [PlacementId] field.</summary>
        private StateTreeAsset TemplateTree(string path)
        {
            var tree = ScriptableObject.CreateInstance<StateTreeAsset>();
            tree.treeKind = "task";
            tree.parameters.Add(new GraphTaskParameter { name = "walk.near", id = "near", kind = GraphTaskParameterKind.String });
            AssetDatabase.CreateAsset(tree, path);
            var state = ScriptableObject.CreateInstance<StateTreeNodeAsset>();
            state.nodeId = "walk";
            AssetDatabase.AddObjectToAsset(state, tree);
            var stub = ScriptableObject.CreateInstance<SchemaStubTask>();
            AssetDatabase.AddObjectToAsset(stub, tree);
            state.tasks.Add(stub);
            state.bindings.Add(new StateTreeFieldBinding { fieldName = "near", parameterId = "near" });
            tree.root = state;
            return tree;
        }

        private static StateTreeAsset HostTree(string path)
        {
            var tree = ScriptableObject.CreateInstance<StateTreeAsset>();
            tree.treeKind = "schema-test";
            AssetDatabase.CreateAsset(tree, path);
            var root = ScriptableObject.CreateInstance<StateTreeNodeAsset>();
            root.nodeId = "root";
            AssetDatabase.AddObjectToAsset(root, tree);
            tree.root = root;
            return tree;
        }

        private T Junk<T>(T thing) where T : Object
        {
            m_Junk.Add(thing);
            return thing;
        }
    }
}
