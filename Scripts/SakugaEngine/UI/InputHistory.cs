using Godot;
using SakugaEngine.Global;
using System.Collections.Generic;

namespace SakugaEngine.UI
{
    public partial class InputHistory : VBoxContainer
    {
        //Same exported-node-array problem as RoundsCounter: the scene assigns elements as
        //node paths, but a plain C# array export of nodes arrives null from an exported
        //pack, so SetHistoryList threw on every rendered frame. The elements are this
        //node's own children, resolved from the tree; the export is only an override.
        [Export] private InputHistoryElement[] elements;

        private List<InputHistoryElement> resolved;

        private List<InputHistoryElement> Elements()
        {
            if (resolved != null) return resolved;
            resolved = new List<InputHistoryElement>();
            if (elements != null)
            {
                foreach (InputHistoryElement element in elements)
                    if (element != null) resolved.Add(element);
            }
            if (resolved.Count == 0)
            {
                foreach (Node child in GetChildren())
                    if (child is InputHistoryElement element) resolved.Add(element);
                //Authored InputHistory_Pref1..16: sort by the numeric suffix, because a
                //plain name sort puts Pref10 before Pref2.
                resolved.Sort((a, b) => Suffix(a.Name).CompareTo(Suffix(b.Name)));
            }
            return resolved;
        }

        private static int Suffix(string name)
        {
            int i = name.Length;
            while (i > 0 && char.IsDigit(name[i - 1])) i--;
            return int.TryParse(name.Substring(i), out int value) ? value : 0;
        }

        private int ElementsAmount => Elements().Count;

        public void SetHistoryList(InputManager manager)
        {
            if (ElementsAmount == 0 || manager == null) return;
            Elements()[0].SetHistory(manager.InputHistory[manager.CurrentHistory]);

            int el = 0;

            for (int e = ElementsAmount - 1; e >= 1; e--)
            {
                el++;
                int element = el + manager.CurrentHistory;
                Elements()[e].Visible = manager.InputHistory[element % GlobalVariables.InputHistorySize].duration != 0;

                Elements()[e].SetHistory(manager.InputHistory[element % GlobalVariables.InputHistorySize]);
            }
        }

        public void Clear()
        {
            for (int i = 0; i < ElementsAmount; i++)
            {
                Elements()[i].Visible = false;
            }
        }
    }
}
