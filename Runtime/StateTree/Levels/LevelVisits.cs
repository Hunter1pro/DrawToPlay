using System.Collections.Generic;

namespace PowerOfFire.DrawToPlay
{
    /// <summary>
    /// A Level node that may be a VISIT: several Level nodes of an episode may name the same level, each its own part
    /// of the story there. <see cref="visitManifest"/> is what this visit adds and hides
    /// (<see cref="LevelObjectRegistry.visitOf"/>); none, or the level's own manifest, is the plain level.
    /// </summary>
    public interface IStateTreeLevelVisit : IStateTreeLevel
    {
        LevelObjectRegistry visitManifest { get; set; }
    }

    /// <summary>A Level the story steps into from inside another visit (a photo she steps into) and comes back out of:
    /// not on the story's line. The order of visits passes it — it is no visit's Level before, and finishing it is no
    /// sign the story went past the visit it was stepped into from. Never begun it holds nothing back; begun and not
    /// over it holds every visit after it in tree order (<see cref="LevelVisits.SideTripsBefore"/>).</summary>
    public interface IStateTreeSideTrip : IStateTreeLevel
    {
        bool sideTrip { get; }
    }

    /// <summary>A side trip a step sends her into (the lift up to the roof): begun once that step is done, before she
    /// has stepped in — from then it holds the visits after it like one she is in. Which step, and what done means, is
    /// the game's.</summary>
    public interface IStateTreeSideTripEntry : IStateTreeSideTrip
    {
        /// <summary>The step that sends her into it is done, by <paramref name="episode"/>'s cursors. None named: false.</summary>
        bool SentIn(StateTreeContextHost episode);
    }

    /// <summary>The visits of an episode tree: which Level nodes name a level, which one holds a node, and what each
    /// stands in the level.</summary>
    public static class LevelVisits
    {
        /// <summary>The Level nodes naming <paramref name="level"/>, in tree order — its visits.</summary>
        public static List<string> NodesOf(StateTreeAsset episode, string level)
        {
            var into = new List<string>();
            if (episode != null && !string.IsNullOrEmpty(level))
                Collect(episode.root, level, into, 0);
            return into;
        }

        private static void Collect(StateTreeNodeAsset node, string level, List<string> into, int depth)
        {
            if (node == null || depth > 64)
                return;
            if (LevelNameOf(node) == level)
                into.Add(node.nodeId);
            for (int i = 0; i < node.children.Count; i++)
                Collect(node.children[i], level, into, depth + 1);
        }

        /// <summary>The level a node is, by its <see cref="IStateTreeLevel"/> context; null when it is no Level.</summary>
        public static string LevelNameOf(StateTreeNodeAsset node)
        {
            for (int i = 0; node != null && i < node.tasks.Count; i++)
            {
                if (node.tasks[i] is IStateTreeLevel context)
                    return context.levelName;
            }
            return null;
        }

        /// <summary>The visit's own manifest — what it adds and hides — or null for the plain level.</summary>
        public static LevelObjectRegistry ManifestOf(StateTreeNodeAsset node)
        {
            for (int i = 0; node != null && i < node.tasks.Count; i++)
            {
                if (node.tasks[i] is IStateTreeLevelVisit visit && visit.visitManifest != null && visit.visitManifest.isVisit)
                    return visit.visitManifest;
            }
            return null;
        }

        /// <summary>The own manifest of the visit <paramref name="visitNode"/> (a Level node's id), or null for the plain
        /// level.</summary>
        public static LevelObjectRegistry ManifestOf(StateTreeAsset episode, string visitNode)
        {
            return episode != null && !string.IsNullOrEmpty(visitNode) ? ManifestOf(Find(episode.root, visitNode, 0)) : null;
        }

        /// <summary>The node <paramref name="id"/> of <paramref name="episode"/>, or null.</summary>
        public static StateTreeNodeAsset Node(StateTreeAsset episode, string id)
        {
            return episode != null && !string.IsNullOrEmpty(id) ? Find(episode.root, id, 0) : null;
        }

        /// <summary>The Level node just before <paramref name="visitNode"/> in tree order — any level's, side trips
        /// passed — or empty for the first, and for a side trip.</summary>
        public static string LevelBefore(StateTreeAsset episode, string visitNode)
        {
            var levels = new List<string>();
            if (episode != null)
                Levels(episode.root, levels, 0);
            int at = levels.IndexOf(visitNode);
            return at > 0 ? levels[at - 1] : "";
        }

        /// <summary>The Level nodes after <paramref name="visitNode"/> in tree order — any level's, side trips passed;
        /// none for a side trip.</summary>
        public static List<string> LevelsAfter(StateTreeAsset episode, string visitNode)
        {
            var levels = new List<string>();
            if (episode != null)
                Levels(episode.root, levels, 0);
            int at = levels.IndexOf(visitNode);
            return at >= 0 ? levels.GetRange(at + 1, levels.Count - at - 1) : new List<string>();
        }

        /// <summary>The node is a Level marked a side trip (<see cref="IStateTreeSideTrip"/>).</summary>
        public static bool IsSideTrip(StateTreeNodeAsset node)
        {
            for (int i = 0; node != null && i < node.tasks.Count; i++)
            {
                if (node.tasks[i] is IStateTreeSideTrip trip)
                    return trip.sideTrip;
            }
            return false;
        }

        /// <summary>The side trip <paramref name="node"/> names a step that sends her into it, and that step is done
        /// (<see cref="IStateTreeSideTripEntry"/>).</summary>
        public static bool SentIn(StateTreeNodeAsset node, StateTreeContextHost episode)
        {
            for (int i = 0; node != null && i < node.tasks.Count; i++)
            {
                if (node.tasks[i] is IStateTreeSideTripEntry entry)
                    return entry.SentIn(episode);
            }
            return false;
        }

        /// <summary>The side trips standing before <paramref name="visitNode"/> in tree order, at any depth, in tree
        /// order — those holding it (it is inside them) passed. None when the node is not in the tree.</summary>
        public static List<string> SideTripsBefore(StateTreeAsset episode, string visitNode)
        {
            var trips = new List<string>();
            var path = new List<StateTreeNodeAsset>();
            if (episode == null || string.IsNullOrEmpty(visitNode) || !PathTo(episode.root, visitNode, path, 0))
                return trips;
            TripsBefore(episode.root, visitNode, trips, 0);
            foreach (StateTreeNodeAsset holding in path)
                trips.Remove(holding.nodeId);
            return trips;
        }

        private static bool TripsBefore(StateTreeNodeAsset node, string stop, List<string> into, int depth)
        {
            if (node == null || depth > 64)
                return false;
            if (node.nodeId == stop)
                return true;
            if (LevelNameOf(node) != null && IsSideTrip(node))
                into.Add(node.nodeId);
            for (int i = 0; i < node.children.Count; i++)
            {
                if (TripsBefore(node.children[i], stop, into, depth + 1))
                    return true;
            }
            return false;
        }

        // The story's line: side trips are off it.
        private static void Levels(StateTreeNodeAsset node, List<string> into, int depth)
        {
            if (node == null || depth > 64)
                return;
            if (LevelNameOf(node) != null && !IsSideTrip(node))
                into.Add(node.nodeId);
            for (int i = 0; i < node.children.Count; i++)
                Levels(node.children[i], into, depth + 1);
        }

        private static StateTreeNodeAsset Find(StateTreeNodeAsset node, string id, int depth)
        {
            if (node == null || depth > 64)
                return null;
            if (node.nodeId == id)
                return node;
            for (int i = 0; i < node.children.Count; i++)
            {
                StateTreeNodeAsset found = Find(node.children[i], id, depth + 1);
                if (found != null)
                    return found;
            }
            return null;
        }

        /// <summary>The Level node of <paramref name="episode"/> that holds <paramref name="nodeId"/> (or is it); empty
        /// when none does.</summary>
        public static string VisitHolding(StateTreeAsset episode, string nodeId)
        {
            return episode != null && !string.IsNullOrEmpty(nodeId) ? Holding(episode.root, nodeId, "", 0) : "";
        }

        private static string Holding(StateTreeNodeAsset node, string nodeId, string visit, int depth)
        {
            if (node == null || depth > 64)
                return "";
            if (LevelNameOf(node) != null)
                visit = node.nodeId;
            if (node.nodeId == nodeId)
                return visit;
            for (int i = 0; i < node.children.Count; i++)
            {
                string found = Holding(node.children[i], nodeId, visit, depth + 1);
                if (!string.IsNullOrEmpty(found))
                    return found;
            }
            return "";
        }

        /// <summary>
        /// Whether a visit's part is over at <paramref name="cursor"/>: done there, and the run, going on, would find
        /// nothing more to run inside the visit — no later sibling on the way up, no edge out of it, or a state that
        /// rests (a Level rests where its run ends). The completion flow the executor follows, read without running it.
        /// </summary>
        public static bool IsOver(StateTreeAsset episode, string visit, StateTreeEpisodeCursor cursor)
        {
            if (episode == null || cursor == null || !cursor.complete || string.IsNullOrEmpty(visit))
                return false;
            if (cursor.node == visit)
                return true;
            var path = new List<StateTreeNodeAsset>();
            if (!PathTo(episode.root, cursor.node, path, 0))
                return false;
            StateTreeNodeAsset node = path[path.Count - 1];
            if (HasEdge(node))
                return false;
            if (node.completionFlow == StateTreeCompletionFlow.Hold)
                return true;
            for (int i = path.Count - 2; i >= 0; i--)
            {
                StateTreeNodeAsset parent = path[i];
                if (node.completionFlow != StateTreeCompletionFlow.EndsParent && LaterSibling(parent, node))
                    return false;
                if (parent.nodeId == visit)
                    return true;
                if (node.completionFlow != StateTreeCompletionFlow.EndsParent && HasEdge(parent))
                    return false;
                if (parent.completionFlow == StateTreeCompletionFlow.Hold)
                    return true;
                node = parent;
            }
            return true;
        }

        /// <summary>Whether the visit <paramref name="visitNode"/> holds nothing switched on: no child, or every child
        /// switched off. Entered, its run would rest at once.</summary>
        public static bool RunsNothing(StateTreeAsset episode, string visitNode)
        {
            var path = new List<StateTreeNodeAsset>();
            if (episode == null || !PathTo(episode.root, visitNode, path, 0))
                return false;
            StateTreeNodeAsset visit = path[path.Count - 1];
            if (visit.disabled)
                return true;
            foreach (StateTreeNodeAsset child in visit.children)
            {
                if (child != null && !child.disabled)
                    return false;
            }
            return true;
        }

        private static bool HasEdge(StateTreeNodeAsset node)
        {
            foreach (StateTreeTransition transition in node.transitions)
            {
                if (transition != null && !transition.checkWhileRunning)
                    return true;
            }
            return false;
        }

        /// <summary>A sibling after <paramref name="node"/> the run would go into — one switched off is passed through.</summary>
        private static bool LaterSibling(StateTreeNodeAsset parent, StateTreeNodeAsset node)
        {
            int slot = parent.children.IndexOf(node);
            for (int i = slot + 1; slot >= 0 && i < parent.children.Count; i++)
            {
                if (parent.children[i] != null && !parent.children[i].disabled)
                    return true;
            }
            return false;
        }

        private static bool PathTo(StateTreeNodeAsset node, string id, List<StateTreeNodeAsset> path, int depth)
        {
            if (node == null || depth > 64)
                return false;
            path.Add(node);
            if (node.nodeId == id)
                return true;
            for (int i = 0; i < node.children.Count; i++)
            {
                if (PathTo(node.children[i], id, path, depth + 1))
                    return true;
            }
            path.RemoveAt(path.Count - 1);
            return false;
        }

        /// <summary>The level whose Level nodes build on <paramref name="manifest"/> — carry it, or a visit of it —
        /// or null. How a level's scene finds its name in the episode from the manifest it spawns.</summary>
        public static string LevelOfManifest(StateTreeAsset episode, LevelObjectRegistry manifest)
        {
            if (episode == null || manifest == null)
                return null;
            // A scene served by address carries its own copy of a manifest the built-in tree also names: the same asset
            // first, then one of the same name.
            return Carrying(episode.root, manifest, false, 0) ?? Carrying(episode.root, manifest, true, 0);
        }

        private static string Carrying(StateTreeNodeAsset node, LevelObjectRegistry manifest, bool byName, int depth)
        {
            if (node == null || depth > 64)
                return null;
            for (int i = 0; i < node.tasks.Count; i++)
            {
                if (node.tasks[i] is IStateTreeLevelVisit visit && visit.visitManifest != null
                    && (Same(visit.visitManifest, manifest, byName) || Same(visit.visitManifest.visitOf, manifest, byName)))
                    return visit.levelName;
            }
            for (int i = 0; i < node.children.Count; i++)
            {
                string found = Carrying(node.children[i], manifest, byName, depth + 1);
                if (found != null)
                    return found;
            }
            return null;
        }

        private static bool Same(LevelObjectRegistry a, LevelObjectRegistry b, bool byName) =>
            a != null && (a == b || byName && !string.IsNullOrEmpty(a.name) && a.name == b.name);

        /// <summary>What stands in a level on a visit: <paramref name="level"/>'s rows less what
        /// <paramref name="visit"/> hides, then the visit's own. No visit (or not one): the level's rows.</summary>
        public static void Rows(LevelObjectRegistry level, LevelObjectRegistry visit, List<LevelObjectDef> into)
        {
            if (into == null)
                return;
            if (visit != null && visit.isVisit)
            {
                visit.CollectRows(into);
                return;
            }
            if (level != null)
                level.CollectRows(into);
        }
    }
}
