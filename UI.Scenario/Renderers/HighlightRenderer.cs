using System.Collections.Generic;
using Data.Space;
using Renderer.Scene.UI;
using Simulation;

namespace UI.Renderers
{
    public class HighlightRenderer
    {
        private readonly UnitHighlightRenderer highlightRenderer = new UnitHighlightRenderer();

        public SRGBA HighlightLineColour = new SRGBA { B = 1, G = 1, R = 1, A = 1 };

        public void RenderHighlight(Camera camera, IReadOnlyCollection<Unit> highlight, IDraw draw)
        {
            if (highlight.Count == 0) return;

            var brush = draw.GetSolidBrush(HighlightLineColour);

            foreach (var unit in highlight)
            {
                highlightRenderer.Render(unit, camera, brush, draw);
            }
        }
    }
}
