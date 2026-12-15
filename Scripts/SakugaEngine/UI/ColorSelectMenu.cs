using Godot;
using SakugaEngine.Resources;
using System;

namespace SakugaEngine.UI
{
    public partial class ColorSelectMenu : Control
    {
        [Export] private PackedScene menuElement;
        [Export] private ScrollContainer scroll;
        [Export] private Control contents;
        private ColorSelectionElement[] elements;

        public void Activate(FighterElement fighter)
        {
            Visible = true;
            elements = new ColorSelectionElement[fighter.ColorPalettes.Length];
            for (int i = 0; i < fighter.ColorPalettes.Length; i++)
            {
                ColorSelectionElement element = menuElement.Instantiate() as ColorSelectionElement;
                element.Set($"{i + 1}: {fighter.ColorPalettes[i].PaletteName}");
                contents.AddChild(element);
                elements[i] = element;
            }
            SelectElement(0);
            scroll.GetVScrollBar().Scale = Vector2.Zero;
        }

        //Rows are sized from the list's own rect, not from the element scene's 300x45 default, so
        //the swatches fill the panel they sit in at any aspect instead of overflowing it.
        public void FitRows(Vector2 rowSize, int fontSize)
        {
            if (elements == null) return;
            foreach (ColorSelectionElement element in elements)
            {
                if (element == null) continue;
                if (element.CustomMinimumSize == rowSize) continue;
                element.CustomMinimumSize = rowSize;
                if (element.GetNodeOrNull<Label>("Label") is Label label)
                    label.AddThemeFontSizeOverride("font_size", fontSize);
            }
        }

        public bool HasRows => elements != null && elements.Length > 0;

        public void Deactivate()
        {
            foreach (Control child in contents.GetChildren())
            {
                child.QueueFree();
            }
            elements = [];
            Visible = false;
        }

        public void SelectElement(int index)
        {
            foreach (ColorSelectionElement element in elements)
            {
                element.Deselect();
            }
            elements[index].Select();
            scroll.EnsureControlVisible(elements[index]);
        }
    }
}
