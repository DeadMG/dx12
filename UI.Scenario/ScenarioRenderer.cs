using System.Linq;
using Renderer.Scene.UI;
using UI.Renderers;

namespace UI
{
    public class ScenarioRenderer : IUIDrawer
    {
        private readonly Scenario scenario;

        public ScenarioRenderer(Scenario scenario)
        {
            this.scenario = scenario;
        }

        public HighlightRenderer HighlightRenderer { get; } = new HighlightRenderer();
        public HoverRenderer HoverRenderer { get; } = new HoverRenderer();
        public OrderRenderer OrderRenderer { get; } = new OrderRenderer();
        public SelectionBoxRenderer SelectionBoxRenderer { get; } = new SelectionBoxRenderer();
        public SelectionRenderer SelectionRenderer { get; } = new SelectionRenderer();

        public void Render(IDraw draw)
        {
            var volume = scenario.CurrentVolume;
            var hover = scenario.Hover is { } hoverId ? volume.Find([hoverId]).FirstOrDefault() : null;

            HighlightRenderer.RenderHighlight(scenario.CurrentCamera, volume.Find(scenario.Highlight).ToArray(), draw);
            HoverRenderer.RenderHover(scenario.CurrentCamera, hover, draw);
            OrderRenderer.Render(scenario.CurrentCamera, volume, draw);
            if (scenario.SelectionBox != null) SelectionBoxRenderer.RenderSelectionBox(scenario.SelectionBox.Value, draw);
            SelectionRenderer.RenderSelection(scenario.CurrentCamera, volume.Find(scenario.Selection).ToArray(), draw);
        }
    }
}
