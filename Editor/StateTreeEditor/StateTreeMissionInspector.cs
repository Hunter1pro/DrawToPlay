using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace PowerOfFire.DrawToPlay.Editor
{
    /// <summary>
    /// The HIGH-LEVEL inspector of a schema's mode: a step shows its template's parameters and
    /// nothing of the states inside; a group shows its context; both show the facts a designer needs
    /// and cannot change (where a quit resumes, whether it saves, where it leads). A parameter takes
    /// its picker from the template field it is bound to — a placement from the level's manifest, a
    /// row from its registry, a key from the declared keys, a tag from the vocabularies; a parameter the
    /// step does not pick (derived) is shown read-only with where it comes from. Never a text box,
    /// except for words a person reads.
    /// </summary>
    internal sealed class StateTreeMissionInspector
    {
        private const string k_Undo = "Edit Mission Node";

        private readonly VisualElement m_Root;
        private readonly Action m_Edited;
        private readonly Action m_Changed;
        private readonly Action<StateTreeNodeAsset> m_ShowRaw;
        private readonly Action<StateTreeNodeAsset> m_Palette;

        private StateTreeAsset m_Tree;
        private StateTreeSchema m_Schema;
        private StateTreeNodeAsset m_Node;
        private List<StateTreeSchemaProblem> m_Problems;

        /// <param name="edited">A value changed: save, refresh the rows and the gizmos.</param>
        /// <param name="changed">A step's shape changed: also re-validate and rebuild this inspector.</param>
        internal StateTreeMissionInspector(VisualElement root, Action edited, Action changed,
            Action<StateTreeNodeAsset> showRaw, Action<StateTreeNodeAsset> palette)
        {
            m_Root = root;
            m_Edited = edited;
            m_Changed = changed;
            m_ShowRaw = showRaw;
            m_Palette = palette;
        }

        internal void Rebuild(StateTreeAsset tree, StateTreeSchema schema, StateTreeNodeAsset node,
            List<StateTreeSchemaProblem> problems)
        {
            m_Tree = tree;
            m_Schema = schema;
            m_Node = node;
            m_Problems = problems ?? new List<StateTreeSchemaProblem>();
            m_Root.Clear();

            StateTreeSchemaKind kind = StateTreeSchemaRules.KindOf(schema, node);
            if (tree == null || schema == null)
                return;
            if (kind == null)
            {
                BuildOverview();
                return;
            }

            // A derived value follows its source on every look — a row renamed, a level re-picked.
            if (StateTreeSchemaRules.ApplyDerived(tree, schema, node) > 0)
                m_Edited?.Invoke();

            BuildHeader(kind);
            BuildOff();
            BuildActions();
            BuildReadouts();
            BuildProblems(node);
            if (kind.isTemplate)
                BuildParameters(kind);
            else
                BuildContext(kind);
            BuildFacts(kind);
            BuildChildren(kind);
        }

        // --- sections --------------------------------------------------------------------

        private void BuildOverview()
        {
            var title = new Label(m_Schema.modeName + " — " + StateTreeEditorOps.TreeDisplayName(m_Tree));
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.fontSize = 14;
            title.style.marginBottom = 6f;
            m_Root.Add(title);
            m_Root.Add(Note("Select a node to edit it. Add offers only the kinds the selected node may "
                + "hold; the dev states and every node's tasks, conditions and transitions "
                + "are in Dev mode."));

            var rules = new Label("Rules");
            rules.style.unityFontStyleAndWeight = FontStyle.Bold;
            rules.style.marginTop = 8f;
            m_Root.Add(rules);
            m_Root.Add(Note("Top: " + Names(m_Schema.AllowedUnder(""))));
            foreach (StateTreeSchemaKind kind in m_Schema.kinds)
            {
                if (kind == null)
                    continue;
                List<StateTreeSchemaKind> under = m_Schema.AllowedUnder(kind.kind);
                m_Root.Add(Note($"{kind.icon} {kind.Label} → " + (under.Count == 0 ? "(leaf)" : Names(under))
                    + (kind.childLimit > 0 ? $"  (at most {kind.childLimit})" : "")));
            }

            List<StateTreeNodeAsset> off = StateTreeSchemaRules.SwitchedOff(m_Tree.root);
            if (off.Count > 0)
            {
                var heading = new Label($"Switched off ({off.Count})");
                heading.style.unityFontStyleAndWeight = FontStyle.Bold;
                heading.style.marginTop = 8f;
                m_Root.Add(heading);
                foreach (StateTreeNodeAsset node in off)
                    m_Root.Add(new HelpBox((string.IsNullOrEmpty(node.displayName) ? node.nodeId : node.displayName)
                        + ": skipped when played.", HelpBoxMessageType.Warning));
            }

            if (m_Problems.Count > 0)
            {
                var heading = new Label($"Problems ({m_Problems.Count})");
                heading.style.unityFontStyleAndWeight = FontStyle.Bold;
                heading.style.marginTop = 8f;
                m_Root.Add(heading);
                foreach (StateTreeSchemaProblem problem in m_Problems)
                {
                    string where = problem.node != null
                        ? (string.IsNullOrEmpty(problem.node.displayName) ? problem.node.nodeId : problem.node.displayName)
                        : "?";
                    m_Root.Add(new HelpBox(where + ": " + problem.message, HelpBoxMessageType.Error));
                }
            }
        }

        private void BuildHeader(StateTreeSchemaKind kind)
        {
            VisualElement header = StateTreeInspectorLook.Header(kind.icon, kind.color, kind.Label, out _);

            var raw = new Button(() => m_ShowRaw?.Invoke(m_Node)) { text = "Dev view" };
            raw.tooltip = "Show this node's states, tasks and transitions in Dev mode.";
            header.Add(raw);
            m_Root.Add(header);

            var name = new TextField("Name") { value = m_Node.displayName, isDelayed = true };
            name.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(m_Node, k_Undo);
                m_Node.displayName = evt.newValue;
                EditorUtility.SetDirty(m_Node);
                m_Changed?.Invoke();
            });
            m_Root.Add(name);

            var id = new TextField("State") { value = m_Node.nodeId, isReadOnly = true };
            id.tooltip = "The state id transitions name — renamed in Dev mode, where every "
                + "transition that targets it is rewired with it.";
            id.SetEnabled(false);
            m_Root.Add(id);

            if (!string.IsNullOrEmpty(kind.help))
                m_Root.Add(Note(kind.help));
        }

        /// <summary>Switched off — this node, or one holding it: what a run does with it, and the way back on.</summary>
        private void BuildOff()
        {
            StateTreeNodeAsset off = null;
            int guard = 0;
            for (StateTreeNodeAsset at = m_Node; at != null && off == null && guard++ < StateTreeEditorOps.DepthGuard;
                 at = StateTreeEditorOps.FindParent(m_Tree, at))
            {
                if (at.disabled)
                    off = at;
            }
            if (off == null)
                return;
            string name = string.IsNullOrEmpty(off.displayName) ? off.nodeId : off.displayName;
            var box = new HelpBox(off == m_Node
                ? "Off — skipped when played: none of its tasks or children run, and the story goes on past it. "
                + "What it would have written is not written."
                : $"Off — {name}, which holds it, is switched off: it is skipped when played.", HelpBoxMessageType.Warning);
            box.AddToClassList("dtp-mission-off");
            if (off == m_Node && StateTreeSchemaRules.MayDisable(m_Schema, m_Node))
            {
                var enable = new Button(() =>
                {
                    StateTreeSchemaRules.SetDisabled(m_Node, false);
                    m_Changed?.Invoke();
                }) { text = "Enable" };
                box.Add(enable);
            }
            m_Root.Add(box);
        }

        /// <summary>The game's buttons on this node (open its level, play from it); none when no action offers one.</summary>
        private void BuildActions()
        {
            StateTreeMissionPath path = StateTreeMissionPath.Of(m_Tree, m_Schema, m_Node);
            List<(IStateTreeMissionAction action, StateTreeMissionOffer offer)> offered = StateTreeMissionActions.Offered(path);
            if (offered.Count == 0)
                return;
            var row = new VisualElement();
            row.AddToClassList("dtp-mission-actions");
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            row.style.marginBottom = 4f;
            foreach ((IStateTreeMissionAction action, StateTreeMissionOffer offer) in offered)
            {
                var button = new Button(() => action.Run(path)) { text = offer.label };
                button.tooltip = offer.blocked ?? offer.tooltip;
                button.SetEnabled(offer.blocked == null);
                row.Add(button);
            }
            m_Root.Add(row);
        }

        /// <summary>The game's read-only lines on this node; a heading over "(nothing)" when it has none.</summary>
        private void BuildReadouts()
        {
            foreach ((string heading, List<string> lines) in StateTreeMissionActions.Readouts(StateTreeMissionPath.Of(m_Tree, m_Schema, m_Node)))
            {
                var box = new VisualElement();
                box.AddToClassList("dtp-mission-readout");
                box.Add(Section(heading));
                if (lines.Count == 0)
                    box.Add(Note("(nothing)"));
                foreach (string line in lines)
                    box.Add(Note(line));
                m_Root.Add(box);
            }
        }

        private void BuildProblems(StateTreeNodeAsset node)
        {
            foreach (StateTreeSchemaProblem problem in m_Problems)
            {
                if (problem.node == node)
                    m_Root.Add(new HelpBox(problem.message, HelpBoxMessageType.Error));
            }
        }

        private void BuildParameters(StateTreeSchemaKind kind)
        {
            RunSubTreeTask run = StateTreeSchemaRules.TemplateTask(kind, m_Node);
            m_Root.Add(Section("Template"));
            var template = new ObjectField { objectType = typeof(StateTreeAsset), value = kind.template };
            template.SetEnabled(false);
            m_Root.Add(template);
            if (run == null)
                return;

            List<StateTreeStepParameter> parameters = StateTreeSchemaRules.Parameters(kind, m_Node);
            List<StateTreeStepParameter> picked = parameters.FindAll(p => !p.isDerived);
            List<StateTreeStepParameter> derived = parameters.FindAll(p => p.isDerived);
            m_Root.Add(Section($"Parameters ({picked.Count})"));
            foreach (StateTreeStepParameter parameter in picked)
                m_Root.Add(BuildParameter(kind, run, parameter));
            if (derived.Count == 0)
                return;
            m_Root.Add(Section("Follows from the step"));
            foreach (StateTreeStepParameter parameter in derived)
                m_Root.Add(BuildDerived(kind, parameter));
        }

        /// <summary>A parameter the step does not pick: its value, read-only, and where it comes from.</summary>
        internal VisualElement BuildDerived(StateTreeSchemaKind kind, StateTreeStepParameter parameter)
        {
            RunSubTreeTask run = StateTreeSchemaRules.TemplateTask(kind, m_Node);
            string value = Inputs(kind, run).Derivation(run, parameter, out string meaning);
            var box = new VisualElement();
            box.AddToClassList("dtp-derived");
            box.style.marginBottom = 2f;
            var line = new VisualElement();
            line.style.flexDirection = FlexDirection.Row;
            var name = new Label(StateTreeSchemaRules.Pretty(parameter.declaration.name));
            name.style.minWidth = 120f;
            name.style.opacity = 0.8f;
            line.Add(name);
            var shown = new Label(value == null ? "— cannot be derived" : string.IsNullOrEmpty(value) ? "(none)" : value);
            shown.style.unityFontStyleAndWeight = FontStyle.Italic;
            shown.style.flexGrow = 1f;
            shown.style.whiteSpace = WhiteSpace.Normal;
            if (value == null)
                shown.style.color = new Color(1f, 0.45f, 0.4f);
            line.Add(shown);
            box.Add(line);
            var note = Note(meaning);
            note.style.marginLeft = 120f;
            note.style.fontSize = 10;
            box.Add(note);
            box.tooltip = parameter.declaration.name + " is derived — the step does not pick it; "
                + "Dev view shows the raw override it writes.";
            return box;
        }

        internal VisualElement BuildParameter(StateTreeSchemaKind kind, RunSubTreeTask run,
            StateTreeStepParameter parameter)
        {
            GraphTaskParameter declaration = parameter.declaration;
            string label = StateTreeSchemaRules.Pretty(declaration.name);

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.minHeight = 22f;
            row.tooltip = declaration.name + (parameter.field != null
                ? " → " + parameter.field.DeclaringType?.Name + "." + parameter.field.Name
                : " (bound to nothing in the template — it only reaches the blackboard)");

            VisualElement input;
            switch (declaration.kind)
            {
                case GraphTaskParameterKind.Bool:
                {
                    var toggle = new Toggle(label) { value = parameter.floatValue != 0f };
                    toggle.RegisterValueChangedCallback(evt => Write(run, declaration, "", evt.newValue ? 1f : 0f, ""));
                    input = toggle;
                    break;
                }
                case GraphTaskParameterKind.Float:
                {
                    var number = new FloatField(label) { value = parameter.floatValue, isDelayed = true };
                    number.RegisterValueChangedCallback(evt => Write(run, declaration, "", evt.newValue, ""));
                    input = number;
                    break;
                }
                default:
                {
                    StateTreeStepParameterInputs inputs = Inputs(kind, run);
                    input = inputs.Picker(parameter, label)
                        ?? (parameter.stringKind == StateTreeStringKind.HumanText
                            || parameter.stringKind == StateTreeStringKind.Literal
                                ? inputs.Text(parameter, label)
                                : inputs.NoPicker(parameter, label));
                    break;
                }
            }
            input.style.flexGrow = 1f;
            input.style.opacity = parameter.overridden ? 1f : 0.6f;
            row.Add(input);

            if (parameter.overridden)
            {
                var reset = new Button(() =>
                {
                    StateTreeSchemaRules.ResetParameter(run, declaration, k_Undo);
                    Changed();
                }) { text = "✕" };
                reset.tooltip = "Back to the template's default.";
                reset.style.width = 24f;
                row.Add(reset);
            }
            VisualElement sections = declaration.kind == GraphTaskParameterKind.String
                ? Inputs(kind, run).Sections(parameter, Changed)
                : null;
            if (sections == null)
                return row;
            var column = new VisualElement();
            column.Add(row);
            column.Add(sections);
            return column;
        }

        /// <summary>The shared pickers, writing into this step's run of its template.</summary>
        private StateTreeStepParameterInputs Inputs(StateTreeSchemaKind kind, RunSubTreeTask run)
        {
            return new StateTreeStepParameterInputs(m_Tree, m_Schema, m_Node, kind.template,
                (declaration, text, number, entryId, keyId) => Write(run, declaration, text, number, entryId, keyId));
        }

        private void BuildContext(StateTreeSchemaKind kind)
        {
            StateTreeTaskAsset context = StateTreeSchemaRules.ContextTask(kind, m_Node);
            if (context == null)
                return;
            m_Root.Add(Section("Context"));
            var serialized = new SerializedObject(context);
            var fields = new VisualElement();
            SerializedProperty iterator = serialized.GetIterator();
            bool enter = true;
            while (iterator.NextVisible(enter))
            {
                enter = false;
                if (iterator.propertyPath == "m_Script" || iterator.propertyPath == "blocking"
                    || iterator.propertyPath == "returns")
                    continue;
                fields.Add(new PropertyField(iterator.Copy()));
            }
            fields.Bind(serialized);
            fields.RegisterCallback<SerializedPropertyChangeEvent>(_ => m_Edited?.Invoke());
            m_Root.Add(fields);
        }

        private void BuildFacts(StateTreeSchemaKind kind)
        {
            var facts = new List<string>();
            if (!string.IsNullOrEmpty(kind.resume))
                facts.Add("Resume: " + kind.resume);
            if (kind.isTemplate)
            {
                bool saves = kind.saves;
                RunSubTreeTask run = StateTreeSchemaRules.TemplateTask(kind, m_Node);
                foreach (StateTreeStepParameter parameter in StateTreeSchemaRules.Parameters(kind, m_Node))
                {
                    // A template that saves only when asked says so through a Bool 'save' parameter.
                    if (parameter.declaration.kind == GraphTaskParameterKind.Bool
                        && parameter.declaration.name.EndsWith("save", StringComparison.OrdinalIgnoreCase))
                        saves = parameter.floatValue != 0f;
                }
                facts.Add("Saves: " + (saves ? "yes" : "no"));
                if (run == null)
                    facts.Add("Runs: nothing (its template task is missing)");
            }
            var leads = new List<string>();
            foreach (StateTreeTransition transition in m_Node.transitions)
            {
                if (transition != null && !string.IsNullOrEmpty(transition.targetNodeId))
                    leads.Add((transition.checkWhileRunning ? "⚡" : "→ ") + transition.targetNodeId);
            }
            if (leads.Count > 0)
                facts.Add("Then: " + string.Join(", ", leads));
            else if (kind.isTemplate)
                facts.Add("Then: the next step");

            if (facts.Count == 0)
                return;
            m_Root.Add(Section("Facts"));
            foreach (string fact in facts)
                m_Root.Add(Note(fact));
        }

        private void BuildChildren(StateTreeSchemaKind kind)
        {
            List<StateTreeSchemaKind> allowed = m_Schema.AllowedUnder(kind.kind);
            if (allowed.Count == 0)
                return;
            m_Root.Add(Section("Holds"));
            m_Root.Add(Note(Names(allowed) + (kind.childLimit > 0 ? $"  — at most {kind.childLimit}" : "")));
            var add = new Button(() => m_Palette?.Invoke(m_Node)) { text = "Add ▾" };
            add.style.alignSelf = Align.FlexStart;
            m_Root.Add(add);
        }

        // --- plumbing --------------------------------------------------------------------

        private void Write(RunSubTreeTask run, GraphTaskParameter declaration, string text, float number, string entryId,
            string keyId = "")
        {
            StateTreeSchemaRules.SetParameter(run, declaration, text, number, entryId, k_Undo, keyId);
            StateTreeSchemaRules.ApplyDerived(m_Tree, m_Schema, m_Node);
            Changed();
        }

        private void Changed()
        {
            m_Changed?.Invoke();
        }

        private static Label Section(string text) => StateTreeInspectorLook.Section(text);

        private static Label Note(string text) => StateTreeInspectorLook.Note(text);

        private static string Names(List<StateTreeSchemaKind> kinds)
        {
            var names = new List<string>();
            foreach (StateTreeSchemaKind kind in kinds)
                names.Add(kind.Label);
            return string.Join(", ", names);
        }

    }
}
