using System;
using System.Collections.Generic;
using System.Linq;
using Data.Space;
using Platform.Contracts;
using Simulation;
using Simulation.Physics;
using System.Collections.Concurrent;
using System.Numerics;
using Util;

namespace Application
{
    public class StandardControlScheme : IControlScheme
    {
        private readonly ConcurrentQueue<MouseWheelEvent> mouseWheelEvents = new ConcurrentQueue<MouseWheelEvent>();
        private readonly ConcurrentDictionary<Key, bool> keyState = new ConcurrentDictionary<Key, bool>();
        private readonly LatestValue<ScreenRectangle> selectionEvent = new LatestValue<ScreenRectangle>();
        private readonly LatestValue<ScreenPosition> rightMouseDownEvent = new LatestValue<ScreenPosition>();
        private readonly LatestValue<ScreenPosition> leftMouseDownEvent = new LatestValue<ScreenPosition>();
        private readonly LatestValue<ScreenPosition> mouseMoveEvent = new LatestValue<ScreenPosition>();
        private readonly Watch inputWatch = new Watch();

        private readonly Simulation.Scenario scenario;
        private readonly UI.Scenario uiState;

        public StandardControlScheme(Simulation.Scenario scenario, UI.Scenario uiState)
        {
            this.scenario = scenario;
            this.uiState = uiState;
        }

        public float ZoomCameraSensitivity { get; set; } = 1 / (float)10;
        public float PanCameraSensitivity { get; set; } = 1;

        public void Apply()
        {
            var cameraData = ModifyTracker.Track(uiState.CurrentCamera.Data);
            var time = inputWatch.MarkTime();

            while (mouseWheelEvents.TryDequeue(out var wheelEvent))
            {
                var realLocation = Vector3.Transform(Vector3.Normalize(new Vector3(Project.Clip(wheelEvent.Position, uiState.ScreenSize), wheelEvent.Amount)), cameraData.Value.Orientation);

                // Scale the amount depending on the camera Y
                cameraData.Value = cameraData.Value with { Position = cameraData.Value.Position + (realLocation * cameraData.Value.Position.Y * ZoomCameraSensitivity) };
            }

            if (IsKeyDown(Key.W)) { cameraData.Value = Pan(cameraData.Value, time, new Vector3(0, 1, 0)); }
            if (IsKeyDown(Key.S)) { cameraData.Value = Pan(cameraData.Value, time, new Vector3(0, -1, 0)); }
            if (IsKeyDown(Key.A)) { cameraData.Value = Pan(cameraData.Value, time, new Vector3(-1, 0, 0)); }
            if (IsKeyDown(Key.D)) { cameraData.Value = Pan(cameraData.Value, time, new Vector3(1, 0, 0)); }

            Octree<Unit>? octree = null;
            var mousePos = mouseMoveEvent.Read();
            if (mousePos != null)
            {
                octree = octree ?? new Octree<Unit>(uiState.CurrentVolume.Units, uiState.CurrentVolume.Map.Dimensions);

                uiState.Hover = At(uiState.CurrentCamera, Ray.FromScreen(mousePos.Value, uiState.ScreenSize, uiState.CurrentCamera.InverseViewProjection), octree)?.Id;
            }

            var leftDown = leftMouseDownEvent.Read();
            if (leftDown != null)
            {
                uiState.Selection.Clear();
            }

            if (leftDown != null && mousePos != null && !leftDown.Equals(mousePos))
            {
                octree = octree ?? new Octree<Unit>(uiState.CurrentVolume.Units, uiState.CurrentVolume.Map.Dimensions);

                var frustum = Frustum.FromScreen(ScreenRectangle.FromPoints(mousePos.Value, leftDown.Value), uiState.ScreenSize, uiState.CurrentCamera.InverseViewProjection);
                uiState.Highlight.Clear();
                uiState.Highlight.UnionWith(Within(frustum, octree).Select(x => x.Id));
                uiState.SelectionBox = new ScreenRectangle { End = mousePos.Value, Start = leftDown.Value };
            }

            if (selectionEvent.TryConsume(out var selection))
            {
                octree = octree ?? new Octree<Unit>(uiState.CurrentVolume.Units, uiState.CurrentVolume.Map.Dimensions);

                uiState.Highlight.Clear();
                uiState.SelectionBox = null;

                var frustum = Frustum.FromScreen(selection.Value, uiState.ScreenSize, uiState.CurrentCamera.InverseViewProjection);
                var selected = Within(frustum, octree);
                uiState.Selection.Clear();

                if (selection.Value.End.Equals(selection.Value.Start) && selected.Count > 1)
                {
                    var closest = selected.MinBy(x => (x.Position - cameraData.Value.Position).Length())!;
                    uiState.Selection.Add(closest.Id);
                }
                else
                {
                    uiState.Selection.UnionWith(selected.Select(x => x.Id));
                }
            }

            if (rightMouseDownEvent.TryConsume(out var rightMouseDown))
            {
                var location = Ray.FromScreen(rightMouseDown.Value, uiState.ScreenSize, uiState.CurrentCamera.InverseViewProjection);

                var order = new MoveOrder { Destination = location.AtY0() };
                uiState.CurrentVolume = scenario.GiveOrder(uiState.CurrentVolume.Id, uiState.Selection, order, keepExisting: IsKeyDown(Key.Shift));
            }

            if (cameraData.Modified) uiState.CurrentCamera = new Camera(cameraData.Value);
        }

        private CameraData Pan(CameraData cameraData, TimeSpan time, Vector3 vec)
        {
            return cameraData with { Position = cameraData.Position + (Vector3.Transform(vec, cameraData.Orientation) * cameraData.Position.Y * PanCameraSensitivity * (float)time.TotalSeconds) };
        }

        public void OnKeyDown(Key key)
        {
            keyState[key] = true;
        }

        public void OnKeyUp(Key key)
        {
            keyState[key] = false;
        }

        public void OnMouseWheel(float amount, ScreenPosition pos)
        {
            mouseWheelEvents.Enqueue(new MouseWheelEvent { Amount = amount, Position = pos });
        }

        private bool IsKeyDown(Key key)
        {
            if (keyState.TryGetValue(key, out var state)) return state;
            return false;
        }

        public void OnMouseDown(MouseButton button, ScreenPosition pos)
        {
            if (button == MouseButton.Left)
            {
                leftMouseDownEvent.Set(pos);
            }
            if (button == MouseButton.Right)
            {
                rightMouseDownEvent.Set(pos);
            }
        }

        public void OnMouseUp(MouseButton key, ScreenPosition pos)
        {
            if (key == MouseButton.Left)
            {
                if (leftMouseDownEvent.TryConsume(out var down))
                {
                    selectionEvent.Set(new ScreenRectangle { Start = down.Value, End = pos });
                }
            }
        }

        public void OnMouseMove(ScreenPosition pos)
        {
            mouseMoveEvent.Set(pos);
        }

        private HashSet<Unit> Within(Frustum frustum, Octree<Unit> octree)
        {
            var units = new HashSet<Unit>();
            octree.Intersect(units, frustum);
            return units;
        }

        private Unit? At(Camera camera, Ray ray, Octree<Unit> octree)
        {
            var units = octree.Intersect(ray);

            if (units.Count == 0) return null;
            if (units.Count == 1) return units.First();

            return units.OrderBy(x => Vector3.Distance(x.Position, camera.Position)).First();
        }

        private class MouseWheelEvent
        {
            public required float Amount { get; init; }
            public required ScreenPosition Position { get; init; }
        }
    }
}
