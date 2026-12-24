using System.Collections.Generic;
using Data.Space;
using Simulation;
using Renderer.Scene.UI;

namespace UI.Renderers
{
    public class SelectionRenderer
    {
        private readonly UnitHighlightRenderer highlightRenderer = new UnitHighlightRenderer();

        public SRGBA SelectionLineColour = new SRGBA { B = 1, G = 1, R = 1, A = 0.5f };

        public void RenderSelection(Camera camera, IReadOnlyCollection<Unit> selection, IDraw draw)
        {
            if (selection.Count == 0) return;

            var brush = draw.GetSolidBrush(SelectionLineColour);

            foreach (var unit in selection)
            {
                highlightRenderer.Render(unit, camera, brush, draw);
            }
        }
    }
}
