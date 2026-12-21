using Godot;
using SakugaEngine.Global;
using System.Collections.Generic;

namespace SakugaEngine.UI
{
	public partial class HitNotificationController : Control
	{
		//Same exported-node-array problem as RoundsCounter: the scene assigns Widgets as
		//node paths, but a plain C# array export of nodes arrives null from an exported
		//pack, so View threw on every rendered frame. The widgets are this node's own
		//children, resolved from the tree; the export is only an override.
		[Export] private HitNotificationWidget[] Widgets;
		[Export] private FrameTimer Timer;

		private List<HitNotificationWidget> widgets;

		private List<HitNotificationWidget> WidgetsResolved()
		{
			if (widgets != null) return widgets;
			widgets = new List<HitNotificationWidget>();
			if (Widgets != null)
			{
				foreach (HitNotificationWidget widget in Widgets)
					if (widget != null) widgets.Add(widget);
			}
			if (widgets.Count == 0)
			{
				foreach (Node child in GetChildren())
					if (child is HitNotificationWidget widget) widgets.Add(widget);
				widgets.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
			}
			return widgets;
		}

		public void View(HitNotificationPiece[] elements)
		{
			if (elements == null) return;
			List<HitNotificationWidget> resolved = WidgetsResolved();
			int count = Mathf.Min(resolved.Count, elements.Length);
			for (int i = 0; i < count; i++)
				resolved[i].View(elements[i]);
		}
	}
}
