using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PowerOfFire.DrawToPlay.Tests
{
    /// <summary>
    /// <see cref="StateTreeExecutor.Leaves"/>: what a run of a tree leaves, nothing run. The call's values reach the bound
    /// fields, a way the call's parameters decide is taken or not as it would be, a value read off the board on entry is
    /// what the sink assumes — unsaid, its reader says nothing — and a Run Sub Tree says what its tree leaves.
    /// </summary>
    [TestFixture]
    public sealed class StateTreeLeavesTests
    {
        private readonly List<Object> m_Made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in m_Made)
            {
                if (made != null)
                    Object.DestroyImmediate(made);
            }
            m_Made.Clear();
        }

        /// <summary>A film's shape: Saved? → the film → Seen (only when saved) → done; the answer kept beside it.</summary>
        private StateTreeAsset Film()
        {
            var tree = Make<StateTreeAsset>();
            tree.parameters.Add(new GraphTaskParameter { id = "p.save", name = "save", kind = GraphTaskParameterKind.Bool });
            tree.parameters.Add(new GraphTaskParameter { id = "p.seen", name = "seen", kind = GraphTaskParameterKind.String, stringValue = "film.seen" });
            tree.parameters.Add(new GraphTaskParameter { id = "p.video", name = "video", kind = GraphTaskParameterKind.String });

            StateTreeNodeAsset root = Node("root");
            StateTreeNodeAsset gate = Node("gate");
            StateTreeNodeAsset play = Node("play");
            var answer = Make<SetBlackboardTask>();
            answer.key = new StateTreeKeyField("answer");
            play.tasks.Add(answer);
            play.bindings.Add(new StateTreeFieldBinding
            {
                targetKind = StateTreeFieldBinding.TargetKind.Task, targetIndex = 0, fieldName = "floatValue",
                sourceKind = StateTreeFieldBinding.SourceKind.BlackboardKey, blackboardKey = "chose"
            });
            StateTreeNodeAsset seen = Node("seen");
            var mark = Make<SetContextValueTask>();
            mark.scope = StateTreeContextKind.Level;
            mark.kind = SetBlackboardTask.ValueKind.String;
            seen.tasks.Add(mark);
            seen.bindings.Add(new StateTreeFieldBinding
            {
                targetKind = StateTreeFieldBinding.TargetKind.Task, targetIndex = 0, fieldName = "key", parameterId = "p.seen"
            });
            seen.bindings.Add(new StateTreeFieldBinding
            {
                targetKind = StateTreeFieldBinding.TargetKind.Task, targetIndex = 0, fieldName = "stringValue", parameterId = "p.video"
            });
            StateTreeNodeAsset done = Node("done");
            var saved = Make<BlackboardCompareCondition>();
            saved.key = new StateTreeKeyField("save");
            saved.op = BlackboardCompareCondition.Operator.NotEqual;
            gate.transitions.Add(new StateTreeTransition { targetNodeId = "play" });
            play.transitions.Add(new StateTreeTransition { targetNodeId = "seen", condition = saved });
            play.transitions.Add(new StateTreeTransition { targetNodeId = "done" });
            seen.transitions.Add(new StateTreeTransition { targetNodeId = "done" });
            root.children.AddRange(new[] { gate, play, seen, done });
            tree.root = root;
            return tree;
        }

        [Test]
        public void TheCallsValues_ReachTheBoundFields_AndAWayTheParametersDecide_IsTakenAsItWouldBe()
        {
            StateTreeAsset film = Film();
            var overrides = new List<GraphTaskParameterOverride>
            {
                new GraphTaskParameterOverride { id = "p.save", name = "save", enabled = true, floatValue = 1f },
                new GraphTaskParameterOverride { id = "p.video", name = "video", enabled = true, stringValue = "k2" }
            };
            var left = new Left { answer = 1f };
            StateTreeExecutor.Leaves(film, overrides, left);
            CollectionAssert.AreEquivalent(new[] { "Level film.seen=k2", "Board answer=1" }, left.said);

            overrides[0].floatValue = 0f;
            left = new Left { answer = 1f };
            StateTreeExecutor.Leaves(film, overrides, left);
            CollectionAssert.AreEquivalent(new[] { "Board answer=1" }, left.said, "not saved: the way to Seen is not taken");
            Assert.AreEqual("", film.root.children[2].tasks[0] is SetContextValueTask authored ? authored.stringValue : null,
                "the authored tree is never written");
        }

        [Test]
        public void AValueReadOffTheBoard_IsTheSinksAssumption_AndUnsaid_ItsReaderSaysNothing()
        {
            StateTreeAsset film = Film();
            var left = new Left();
            StateTreeExecutor.Leaves(film, null, left);
            CollectionAssert.IsEmpty(left.said, "no answer assumed, not saved");
        }

        /// <summary>Nothing runs, so nothing is injected: a leaver that wants a scope at run time is asked quietly.</summary>
        [Test]
        public void ALeaverThatInjectsAScope_IsAskedWithNoError()
        {
            StateTreeAsset film = Film();
            film.root.children[2].tasks.Add(Make<LeavesNeedingALevel>());
            var left = new Left();
            StateTreeExecutor.Leaves(film, new List<GraphTaskParameterOverride>
            {
                new GraphTaskParameterOverride { id = "p.save", name = "save", enabled = true, floatValue = 1f }
            }, left);
            CollectionAssert.Contains(left.said, "Level needs=1");
        }

        [Test]
        public void ARunSubTree_SaysWhatItsTreeLeaves()
        {
            var call = Make<RunSubTreeTask>();
            call.subTree = Film();
            call.overrides.Add(new GraphTaskParameterOverride { id = "p.save", name = "save", enabled = true, floatValue = 1f });
            var left = new Left();
            call.Leaves(left);
            CollectionAssert.AreEqual(new[] { "Level film.seen=" }, left.said);
        }

        private StateTreeNodeAsset Node(string id)
        {
            StateTreeNodeAsset node = Make<StateTreeNodeAsset>();
            node.nodeId = id;
            return node;
        }

        private T Make<T>() where T : ScriptableObject
        {
            var made = ScriptableObject.CreateInstance<T>();
            m_Made.Add(made);
            return made;
        }

        private sealed class Left : IStateTreeLeft
        {
            public readonly List<string> said = new List<string>();

            public float? answer;

            public void Fact(StateTreeContextKind scope, string key, object value) => said.Add(scope + " " + key + "=" + value);

            public void Board(string key, object value) => said.Add("Board " + key + "=" + value);

            public bool Assumed(string key, out object value)
            {
                value = answer;
                return answer.HasValue && key == "chose";
            }
        }
    }

    /// <summary>A leaver that wants a level at run time.</summary>
    public sealed class LeavesNeedingALevel : StateTreeTaskAsset, IStateTreeLeaves
    {
        [InjectHost(StateTreeContextKind.Level)] private StateTreeContextHost m_Level;

        public void Leaves(IStateTreeLeft left) => left.Fact(StateTreeContextKind.Level, "needs", m_Level == null ? 1f : 0f);
    }
}
