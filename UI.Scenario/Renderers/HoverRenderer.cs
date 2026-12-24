using System;
using System.Linq;
using Data.Space;
using Renderer.Scene.UI;
using Simulation;

namespace UI.Renderers
{
    public class HoverRenderer
    {
        private readonly UnitHighlightRenderer highlightRenderer = new UnitHighlightRenderer();

        public SRGBA HoverLineColour = new SRGBA { B = 1, G = 1, R = 1, A = 1 };

        public void RenderHover(Camera camera, Unit? hover, IDraw draw)
        {
            if (hover == null) return;

            var brush = draw.GetSolidBrush(HoverLineColour);

            var matrix = hover.WorldMatrix * camera.ViewProjection;
            var box = ScreenRectangle.FromPoints(hover.Blueprint.Mesh.Vertices.Select(v => Project.Screen(v.Position, matrix, camera.ScreenSize)));

            var width = Math.Abs(box.End.X - box.Start.X) / 10;
            var height = Math.Abs(box.End.Y - box.Start.Y) / 10;

            highlightRenderer.Render(hover, camera, brush, draw);
        }
    }
}
