using Data.Space;
using Renderer.Scene.UI;

namespace UI.Renderers
{
    public class SelectionBoxRenderer
    {
        public SRGBA SelectionBoxOutlineColour = new SRGBA { B = 1, G = 1, R = 1, A = 0.5f };
        public SRGBA SelectionBoxFillColour = new SRGBA { B = 1, G = 1, R = 1, A = 0.25f };

        public void RenderSelectionBox(ScreenRectangle box, IDraw draw)
        {
            var lineBrush = draw.GetSolidBrush(SelectionBoxOutlineColour);
            var boxBrush = draw.GetSolidBrush(SelectionBoxFillColour);

            var topRight = new ScreenPosition { X = box.End.X, Y = box.Start.Y };
            var bottomLeft = new ScreenPosition { X = box.Start.X, Y = box.End.Y };

            draw.DrawLine(new ScreenLine(box.Start, topRight), lineBrush, 3);
            draw.DrawLine(new ScreenLine(box.Start, bottomLeft), lineBrush, 3);
            draw.DrawLine(new ScreenLine(box.End, bottomLeft), lineBrush, 3);
            draw.DrawLine(new ScreenLine(box.End, topRight), lineBrush, 3);
            draw.FillRect(box, boxBrush);
        }
    }
}
